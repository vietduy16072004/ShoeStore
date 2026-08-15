using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.Interfaces;
using BEShoe.Models;
using BEShoe.Services;
using BEShoe.UnitTests.TestHelpers;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BEShoe.UnitTests.Services;

public class CartCheckoutServiceTests
{
    [Fact]
    public async Task GetCartAsync_ShouldMarkItemsByCurrentStock()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var data = await SeedCartAsync(database);
        var service = new CartService(database.Context, new PriceService(database.Context));

        var result = (await service.GetCartAsync(data.UserId)).ToList();

        result.Should().HaveCount(2);
        result.Single(item => item.ProductDetail_Id == data.AvailableDetailId)
            .IsAvailable.Should().BeTrue();

        var unavailableItem = result.Single(item => item.ProductDetail_Id == data.UnavailableDetailId);
        unavailableItem.IsAvailable.Should().BeFalse();
        unavailableItem.StockAvailable.Should().Be(0);
        unavailableItem.AvailabilityMessage.Should().Be("Sản phẩm đã hết hàng.");
    }

    [Fact]
    public async Task ProcessCheckoutAsync_ShouldCreateOrderOnlyFromAvailableItems()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var data = await SeedCartAsync(database);
        var serviceProvider = new ServiceCollection().BuildServiceProvider();
        var configuration = new ConfigurationBuilder().Build();
        var emailService = new CapturingEmailService();
        var service = new CheckoutService(database.Context, serviceProvider, configuration, null, emailService);

        var result = await service.ProcessCheckoutAsync(data.UserId, new CheckoutRequestDto
        {
            Fullname = "Khach hang",
            PhoneNumber = "0900000000",
            Email = "customer@example.com",
            Address = "1 Duong Test",
            ProvinceId = 1,
            DistrictId = 2,
            WardCode = "00001",
            ShippingFee = 30_000m,
            PaymentMethod = "COD"
        });

        result.Success.Should().BeTrue();

        var order = await database.Context.Orders
            .Include(item => item.OrderDetails)
            .SingleAsync(item => item.Order_Id == result.OrderId);

        order.OrderDetails.Should().ContainSingle();
        order.OrderDetails!.Single().ProductDetail_Id.Should().Be(data.AvailableDetailId);
        order.Totalprice.Should().Be(230_000m);

        var remainingCartItems = await database.Context.CartItems.AsNoTracking().ToListAsync();
        remainingCartItems.Should().ContainSingle();
        remainingCartItems.Single().ProductDetail_Id.Should().Be(data.UnavailableDetailId);

        var availableDetail = await database.Context.ProductDetails
            .AsNoTracking()
            .SingleAsync(item => item.ProductDetail_Id == data.AvailableDetailId);
        availableDetail.Quantity.Should().Be(3);
        emailService.OrderConfirmation.Should().NotBeNull();
        emailService.OrderConfirmation!.OrderId.Should().Be(order.Order_Id);
        emailService.OrderConfirmation.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task ProcessCheckoutAsync_WhenOnlyUnavailableItemsRemain_ShouldNotCreateOrder()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var data = await SeedCartAsync(database);
        var availableCartItem = await database.Context.CartItems
            .SingleAsync(item => item.ProductDetail_Id == data.AvailableDetailId);
        database.Context.CartItems.Remove(availableCartItem);
        await database.Context.SaveChangesAsync();

        var service = new CheckoutService(
            database.Context,
            new ServiceCollection().BuildServiceProvider(),
            new ConfigurationBuilder().Build());

        var result = await service.ProcessCheckoutAsync(data.UserId, new CheckoutRequestDto
        {
            Fullname = "Khach hang",
            PhoneNumber = "0900000000",
            Email = "customer@example.com",
            Address = "1 Duong Test",
            ProvinceId = 1,
            DistrictId = 2,
            WardCode = "00001",
            ShippingFee = 30_000m,
            PaymentMethod = "COD"
        });

        result.Success.Should().BeFalse();
        result.Message.Should().Be("Giỏ hàng không có sản phẩm còn đủ tồn kho để thanh toán.");
        database.Context.Orders.Should().BeEmpty();
        database.Context.CartItems.Should().ContainSingle();
    }

    [Fact]
    public async Task CreateDetailAsync_WhenQuantityIsNegative_ShouldRejectRequest()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var service = new ProductDetailService(database.Context);

        var result = await service.CreateDetailAsync(new ProductDetailRequestDto
        {
            Product_Id = 1,
            Size_Id = 1,
            Variants_Id = 1,
            Quantity = -1
        });

        result.Success.Should().BeFalse();
        result.Message.Should().Be("Số lượng không được là số âm.");
        database.Context.ProductDetails.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteDetailAsync_WhenDetailIsInCustomerCart_ShouldReturnBusinessMessage()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var data = await SeedCartAsync(database);
        var service = new ProductDetailService(database.Context);

        var result = await service.DeleteDetailAsync(data.AvailableDetailId);

        result.Success.Should().BeFalse();
        result.Message.Should().Be(
            "Không thể xóa chi tiết sản phẩm vì đang nằm trong giỏ hàng của 1 khách hàng. " +
            "Bạn có thể đặt số lượng tồn kho về 0 để ngừng bán cấu hình này.");
        (await database.Context.ProductDetails
            .AnyAsync(item => item.ProductDetail_Id == data.AvailableDetailId))
            .Should().BeTrue();
        (await database.Context.CartItems
            .AnyAsync(item => item.ProductDetail_Id == data.AvailableDetailId))
            .Should().BeTrue();
    }

    private static async Task<(Guid UserId, int AvailableDetailId, int UnavailableDetailId)> SeedCartAsync(
        SqliteUnitTestDatabase database)
    {
        var user = new User
        {
            User_Id = Guid.NewGuid(),
            Username = "customer",
            Password = "hashed-password",
            Fullname = "Khach hang",
            Email = "customer@example.com"
        };
        var brand = new Brand { Brand_Name = "Test Brand" };
        var category = new Category { Category_Name = "Test Category" };
        var sizeAvailable = new Size { Size_Name = "40" };
        var sizeUnavailable = new Size { Size_Name = "41" };
        var variant = new Variant { Variants_Name = "Trang" };

        database.Context.AddRange(user, brand, category, sizeAvailable, sizeUnavailable, variant);
        await database.Context.SaveChangesAsync();

        var product = new Product
        {
            Product_Name = "Test Shoe",
            Price = 100_000m,
            Discount = 0,
            Description = "San pham kiem thu",
            Status = StatusProduct.Selling,
            Brand_Id = brand.Brand_Id,
            Category_Id = category.Category_Id
        };
        database.Context.Products.Add(product);
        await database.Context.SaveChangesAsync();

        var availableDetail = new ProductDetail
        {
            Product_Id = product.Product_Id,
            Size_Id = sizeAvailable.Size_Id,
            Variants_Id = variant.Variants_Id,
            Quantity = 5
        };
        var unavailableDetail = new ProductDetail
        {
            Product_Id = product.Product_Id,
            Size_Id = sizeUnavailable.Size_Id,
            Variants_Id = variant.Variants_Id,
            Quantity = 0
        };
        database.Context.ProductDetails.AddRange(availableDetail, unavailableDetail);
        await database.Context.SaveChangesAsync();

        database.Context.CartItems.AddRange(
            new CartItem
            {
                User_Id = user.User_Id,
                ProductDetail_Id = availableDetail.ProductDetail_Id,
                Quantity = 2,
                Price = 200_000m,
                DateCreated = DateTime.Now
            },
            new CartItem
            {
                User_Id = user.User_Id,
                ProductDetail_Id = unavailableDetail.ProductDetail_Id,
                Quantity = 1,
                Price = 100_000m,
                DateCreated = DateTime.Now
            });
        await database.Context.SaveChangesAsync();

        return (user.User_Id, availableDetail.ProductDetail_Id, unavailableDetail.ProductDetail_Id);
    }

    private sealed class CapturingEmailService : IEmailService
    {
        public OrderConfirmationEmailDto? OrderConfirmation { get; private set; }

        public Task SendOrderConfirmationAsync(
            OrderConfirmationEmailDto dto,
            CancellationToken cancellationToken = default)
        {
            OrderConfirmation = dto;
            return Task.CompletedTask;
        }

        public Task SendTemporaryPasswordAsync(
            TemporaryPasswordEmailDto dto,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendVoucherAssignmentAsync(
            VoucherAssignmentEmailDto dto,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
