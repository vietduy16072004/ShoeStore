using BEShoe.Enums;
using BEShoe.Models;

namespace BEShoe.IntegrationTests.TestInfrastructure;

internal static class TestDataFactory
{
    public static async Task<User> CreateUserAsync(SqliteTestDatabase database)
    {
        var user = new User
        {
            User_Id = Guid.NewGuid(),
            Username = $"user-{Guid.NewGuid():N}",
            Password = "test-password",
            Fullname = "Integration Test User",
            Email = $"{Guid.NewGuid():N}@example.test",
            Role_Id = 1
        };

        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        return user;
    }

    public static async Task<CatalogTestData> CreateCatalogAsync(
        SqliteTestDatabase database,
        decimal price = 1_000_000m,
        int stock = 5,
        int directDiscount = 0)
    {
        var brand = new Brand { Brand_Name = $"Brand-{Guid.NewGuid():N}" };
        var category = new Category { Category_Name = $"Category-{Guid.NewGuid():N}" };
        var size = new Size { Size_Name = "42" };
        var variant = new Variant { Variants_Name = "Black" };

        database.Context.AddRange(brand, category, size, variant);
        await database.Context.SaveChangesAsync();

        var product = new Product
        {
            Product_Name = $"Product-{Guid.NewGuid():N}",
            Price = price,
            Discount = directDiscount,
            Description = "San pham dung cho integration test",
            Status = StatusProduct.Selling,
            Brand_Id = brand.Brand_Id,
            Category_Id = category.Category_Id
        };

        database.Context.Products.Add(product);
        await database.Context.SaveChangesAsync();

        var detail = new ProductDetail
        {
            Product_Id = product.Product_Id,
            Size_Id = size.Size_Id,
            Variants_Id = variant.Variants_Id,
            Quantity = stock
        };

        database.Context.ProductDetails.Add(detail);
        await database.Context.SaveChangesAsync();

        return new CatalogTestData(product, detail, size, variant);
    }
}

internal sealed record CatalogTestData(
    Product Product,
    ProductDetail ProductDetail,
    Size Size,
    Variant Variant);
