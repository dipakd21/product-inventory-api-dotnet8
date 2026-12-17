using Application.DTOs.Auth;
using Application.DTOs.Items;
using Application.DTOs.Products;
using Application.Validators.Auth;
using Application.Validators.Items;
using Application.Validators.Products;
using FluentAssertions;
using Xunit;

namespace Application.Tests;

public class ValidatorTests
{
    [Fact]
    public void CreateProductValidator_WhenProductNameEmpty_ShouldFail()
    {
        var validator = new CreateProductValidator();
        var result = validator.Validate(new CreateProductDto { ProductName = "" });
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void CreateProductValidator_WhenProductNameExceeds255_ShouldFail()
    {
        var validator = new CreateProductValidator();
        var result = validator.Validate(new CreateProductDto { ProductName = new string('A', 256) });
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void CreateItemValidator_WhenQuantityZero_ShouldFail()
    {
        var validator = new CreateItemValidator();
        var result = validator.Validate(new CreateItemDto { ProductId = 1, Quantity = 0 });
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void RegisterRequestValidator_WhenWeakPassword_ShouldFail()
    {
        var validator = new RegisterRequestValidator();
        var result = validator.Validate(new RegisterRequestDto
        {
            Username = "validuser",
            Email = "user@example.com",
            Password = "weak"
        });
        result.IsValid.Should().BeFalse();
    }
}
