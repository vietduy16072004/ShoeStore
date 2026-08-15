using System.ComponentModel.DataAnnotations;
using BEShoe.DTO;
using FluentAssertions;

namespace BEShoe.UnitTests.DTO;

public class CheckoutRequestDtoValidationTests
{
    [Theory]
    [InlineData("090123456", "customer@gmail.com", "Số điện thoại phải gồm đúng 10 chữ số")]
    [InlineData("09012345678", "customer@gmail.com", "Số điện thoại phải gồm đúng 10 chữ số")]
    [InlineData("09012A4567", "customer@gmail.com", "Số điện thoại phải gồm đúng 10 chữ số")]
    [InlineData("0901234567", "customer@example.com", "Email phải sử dụng địa chỉ @gmail.com")]
    public void Validate_WhenContactInformationIsInvalid_ShouldReturnExpectedError(
        string phoneNumber,
        string email,
        string expectedError)
    {
        var dto = CreateValidRequest();
        dto.PhoneNumber = phoneNumber;
        dto.Email = email;

        var results = Validate(dto);

        results.Should().Contain(result => result.ErrorMessage == expectedError);
    }

    [Fact]
    public void Validate_WhenPhoneAndGmailAreValid_ShouldNotReturnContactErrors()
    {
        var dto = CreateValidRequest();

        var results = Validate(dto);

        results.Should().NotContain(result =>
            result.MemberNames.Contains(nameof(CheckoutRequestDto.PhoneNumber)) ||
            result.MemberNames.Contains(nameof(CheckoutRequestDto.Email)));
    }

    private static CheckoutRequestDto CreateValidRequest()
    {
        return new CheckoutRequestDto
        {
            Fullname = "Khach hang kiem thu",
            PhoneNumber = "0901234567",
            Email = "customer@gmail.com",
            Address = "1 Test Street",
            ProvinceId = 1,
            DistrictId = 2,
            WardCode = "00001",
            ShippingFee = 20_000m,
            PaymentMethod = "COD"
        };
    }

    private static List<ValidationResult> Validate(CheckoutRequestDto dto)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
        return results;
    }
}
