using InventoryManagement.Api.Persistence;
using InventoryManagement.Api.DTOs;
using InventoryManagement.Api.Persistence.Entities;
using InventoryManagement.Domain;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddDbContext<InventoryManagementDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapGet("/", () => "Hello brrroooo");

app.MapGet("/stock-items", async (string? status, InventoryManagementDbContext db) =>
{
    var query = db.StockItems
        .Include(x => x.Warehouse)
        .AsNoTracking()
        .AsQueryable();

    if (!string.IsNullOrWhiteSpace(status))
    {
        if (!Enum.TryParse<StockStatus>(status, true, out var parsedStatus) ||
            !Enum.IsDefined(typeof(StockStatus), parsedStatus))
        {
            return Results.BadRequest("Invalid stock status");
        }

        query = query.Where(x => x.Status == parsedStatus);
    }

    var items = await query.ToListAsync();

    return Results.Ok(items);
});

app.MapGet("/stock-items/{id:guid}", async (Guid id, InventoryManagementDbContext db) =>
{
    var item = await db.StockItems
        .Include(x => x.Warehouse)
        .AsNoTracking()
        .FirstOrDefaultAsync(x => x.Id == id);

    if (item == null)
        return Results.NotFound("Item not found");

    return Results.Ok(item);
});

app.MapPost("/stock-items", async (CreateStockItemRequest request, InventoryManagementDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(request.Name) ||
        string.IsNullOrWhiteSpace(request.SKU))
    {
        return Results.BadRequest("Name and SKU are required");
    }

    if (request.Quantity < 0 || request.Price < 0)
    {
        return Results.BadRequest("Quantity and price can't be negative");
    }

    WarehouseRow? warehouse = null;

    if (request.WarehouseId.HasValue)
    {
        warehouse = await db.Warehouses
            .FirstOrDefaultAsync(x => x.Id == request.WarehouseId.Value);

        if (warehouse == null)
            return Results.NotFound("Warehouse not found");
    }
    else if (!string.IsNullOrWhiteSpace(request.WarehouseName))
    {
        warehouse = new WarehouseRow
        {
            Id = Guid.NewGuid(),
            Name = request.WarehouseName
        };

        db.Warehouses.Add(warehouse);
    }

    Product product;

    if (string.IsNullOrWhiteSpace(request.Description))
    {
        product = new Product()
        {
            Name = request.Name,
            SKU = request.SKU
        };
    }
    else
    {
        product = new Product(request.Name, request.SKU, request.Description)
        {
            Name = request.Name,
            SKU = request.SKU
        };
    }

    var domainItem = new StockItem(product, request.Quantity, request.Price);

    var stockItem = new StockItemRow
    {
        Id = Guid.NewGuid(),
        Name = request.Name,
        SKU = request.SKU,
        Description = request.Description,
        Quantity = request.Quantity,
        Price = request.Price,
        Status = domainItem.Status,
        WarehouseId = warehouse?.Id,
        Warehouse = warehouse
    };

    db.StockItems.Add(stockItem);

    await db.SaveChangesAsync();

    return Results.Created(
        $"/stock-items/{stockItem.Id}",
        stockItem);
});

app.MapPost("/stock-items/{id:guid}/issue", async (Guid id, IssueStockItemRequest request, InventoryManagementDbContext db) =>
{
    if (request.Quantity <= 0)
        return Results.BadRequest("Quantity must be greater than zero");

    var item = await db.StockItems
        .FirstOrDefaultAsync(x => x.Id == id);

    if (item == null)
        return Results.NotFound("Item not found");

    try
    {
        var domainItem = CreateDomainItem(item);

        domainItem.DecreaseQuantity(request.Quantity);

        item.Quantity = domainItem.Quantity;
        item.Status = domainItem.Status;

        await db.SaveChangesAsync();

        return Results.Ok(item);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(ex.Message);
    }
});

app.MapPost("/stock-items/{id:guid}/receive", async (Guid id, ReceiveStockItemRequest request, InventoryManagementDbContext db) =>
{
    if (request.Quantity <= 0)
        return Results.BadRequest("Quantity must be greater than zero");

    var item = await db.StockItems
        .FirstOrDefaultAsync(x => x.Id == id);

    if (item == null)
        return Results.NotFound("Item not found");

    try
    {
        var domainItem = CreateDomainItem(item);

        domainItem.IncreaseQuantity(request.Quantity);

        item.Quantity = domainItem.Quantity;
        item.Status = domainItem.Status;

        await db.SaveChangesAsync();

        return Results.Ok(item);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(ex.Message);
    }
});

app.MapPatch("/stock-items/{id:guid}", async (Guid id, UpdateStockItemRequest request, InventoryManagementDbContext db) =>
{
    var item = await db.StockItems
        .FirstOrDefaultAsync(x => x.Id == id);

    if (item == null)
        return Results.NotFound("Item not found");

    if ((request.Quantity.HasValue && request.Quantity.Value < 0) ||
        (request.Price.HasValue && request.Price.Value < 0))
    {
        return Results.BadRequest("Invalid quantity or price");
    }

    try
    {
        var domainItem = CreateDomainItem(item);

        if (request.Quantity.HasValue)
        {
            int difference = request.Quantity.Value - item.Quantity;

            if (difference > 0)
                domainItem.IncreaseQuantity(difference);

            else if (difference < 0)
                domainItem.DecreaseQuantity(-difference);
        }

        if (request.Price.HasValue)
        {
            domainItem.UpdatePrice(request.Price.Value);
            item.Price = request.Price.Value;
        }

        if (request.Description != null)
        {
            domainItem.Product.UpdateDescription(request.Description);
            item.Description = request.Description;
        }

        item.Quantity = domainItem.Quantity;
        item.Status = domainItem.Status;

        await db.SaveChangesAsync();

        return Results.Ok(item);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(ex.Message);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(ex.Message);
    }
});

app.MapDelete("/stock-items/{id:guid}", async (Guid id, InventoryManagementDbContext db) =>
{
    var item = await db.StockItems
        .FirstOrDefaultAsync(x => x.Id == id);

    if (item == null)
        return Results.NotFound("Item not found");

    db.StockItems.Remove(item);

    await db.SaveChangesAsync();

    return Results.NoContent();
});

app.Run();

static StockItem CreateDomainItem(StockItemRow item)
{
    Product product;

    if (string.IsNullOrWhiteSpace(item.Description))
    {
        product = new Product()
        {
            Name = item.Name,
            SKU = item.SKU
        };
    }
    else
    {
        product = new Product(item.Name, item.SKU, item.Description)
        {
            Name = item.Name,
            SKU = item.SKU
        };
    }

    return new StockItem(product, item.Quantity, item.Price);
}