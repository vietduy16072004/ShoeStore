using BEShoe.Enums;
using BEShoe.Models;

namespace BEShoe.IntegrationTests.TestInfrastructure;

internal static class AfterSalesTestDataFactory
{
    public static async Task<AfterSalesTestData> CreateCompletedOrderAsync(
        SqliteTestDatabase database,
        User owner,
        int quantity = 2,
        DateTime? orderDate = null,
        DateTime? deliveredAt = null,
        int warrantyMonths = 6,
        int returnWindowDays = 5)
    {
        var catalog = await TestDataFactory.CreateCatalogAsync(database, stock: 10);
        var order = new Order
        {
            User_Id = owner.User_Id,
            OrderDate = orderDate ?? DateTime.Now.AddDays(-2),
            DeliveredAt = deliveredAt ?? DateTime.Now.AddDays(-1),
            Fullname = owner.Fullname,
            Email = owner.Email,
            PhoneNumber = "0900000000",
            Address = "1 Test Street",
            ProvinceId = 1,
            DistrictId = 1,
            WardCode = "001",
            Subtotal = catalog.Product.Price * quantity,
            ShippingFee = 30_000m,
            Totalprice = catalog.Product.Price * quantity + 30_000m,
            Status = Status.Success,
            ReturnWindowDays = returnWindowDays,
            WarrantyMonths = warrantyMonths
        };
        database.Context.Orders.Add(order);
        await database.Context.SaveChangesAsync();

        var orderDetail = new OrderDetail
        {
            Order_Id = order.Order_Id,
            ProductDetail_Id = catalog.ProductDetail.ProductDetail_Id,
            Quantity = quantity,
            Price = catalog.Product.Price
        };
        database.Context.OrderDetails.Add(orderDetail);
        await database.Context.SaveChangesAsync();

        return new AfterSalesTestData(order, orderDetail, catalog);
    }
}

internal sealed record AfterSalesTestData(
    Order Order,
    OrderDetail OrderDetail,
    CatalogTestData Catalog);
