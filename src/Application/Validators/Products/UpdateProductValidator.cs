using Application.DTOs.Products;
using FluentValidation;

namespace Application.Validators.Products;

/// <summary>
/// Validation rules for <see cref="UpdateProductDto"/>.
/// </summary>
public class UpdateProductValidator : AbstractValidator<UpdateProductDto>
{
    public UpdateProductValidator()
    {
        RuleFor(x => x.ProductName)
            .NotEmpty().WithMessage("Product name is required.")
            .MaximumLength(255).WithMessage("Product name must not exceed 255 characters.");
    }
}
