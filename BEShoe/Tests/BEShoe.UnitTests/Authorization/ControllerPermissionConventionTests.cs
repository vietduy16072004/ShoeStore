using System.Reflection;
using BEShoe.Attributes;
using BEShoe.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BEShoe.UnitTests.Authorization;

public class ControllerPermissionConventionTests
{
    public static TheoryData<Type, string> ProtectedControllers => new()
    {
        { typeof(ProductController), "MANAGE_PRODUCT" },
        { typeof(ProductDetailController), "MANAGE_PRODUCT" },
        { typeof(BrandController), "MANAGE_PRODUCT" },
        { typeof(CategoryController), "MANAGE_PRODUCT" },
        { typeof(VariantController), "MANAGE_PRODUCT" },
        { typeof(SizeController), "MANAGE_PRODUCT" },
        { typeof(ChatController), "MANAGE_CHAT" },
        { typeof(ProductCommentController), "MANAGE_CHAT" },
        { typeof(DiscountEventsController), "MANAGE_DISCOUNT" },
        { typeof(VoucherController), "MANAGE_DISCOUNT" },
        { typeof(OrderController), "MANAGE_ORDER" },
        { typeof(ShipmentController), "MANAGE_ORDER" },
        { typeof(ReturnController), "MANAGE_ORDER" },
        { typeof(WarrantyController), "MANAGE_ORDER" },
        { typeof(ReportController), "VIEW_REPORT" },
        { typeof(UserController), "MANAGE_USER" }
    };

    [Theory]
    [MemberData(nameof(ProtectedControllers))]
    public void ProtectedController_HasExpectedClassPermission(Type controllerType, string permissionId)
    {
        var attribute = controllerType.GetCustomAttribute<RequirePermissionAttribute>();

        attribute.Should().NotBeNull($"{controllerType.Name} is an internal management surface");
        attribute!.PermissionId.Should().Be(permissionId);
    }

    [Theory]
    [InlineData(typeof(ProductController))]
    [InlineData(typeof(ProductDetailController))]
    [InlineData(typeof(BrandController))]
    [InlineData(typeof(CategoryController))]
    [InlineData(typeof(VariantController))]
    [InlineData(typeof(SizeController))]
    [InlineData(typeof(DiscountEventsController))]
    public void PublicCatalogController_AllGetActionsExplicitlyAllowAnonymous(Type controllerType)
    {
        var getActions = controllerType.GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .Where(method => method.GetCustomAttribute<HttpGetAttribute>() != null)
            .ToList();

        getActions.Should().NotBeEmpty();
        getActions.Should().OnlyContain(method => method.GetCustomAttribute<AllowAnonymousAttribute>() != null);
    }

    [Theory]
    [InlineData(typeof(OrderController))]
    [InlineData(typeof(ShipmentController))]
    [InlineData(typeof(ReportController))]
    [InlineData(typeof(UserController))]
    public void SensitiveController_DoesNotExposeAnonymousActions(Type controllerType)
    {
        controllerType.GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .Where(method => method.DeclaringType == controllerType)
            .Should()
            .OnlyContain(method => method.GetCustomAttribute<AllowAnonymousAttribute>() == null);
    }
}
