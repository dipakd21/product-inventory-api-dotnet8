using Application.DTOs.Products;
using FluentValidation;

namespace Application.Validators.Products;

/// <summary>
/// Validation rules for <see cref="CreateProductDto"/>.
/// </summary>
public class CreateProductValidator : AbstractValidator<CreateProductDto>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.ProductName)
            .NotEmpty().WithMessage("Product name is required.")
            .MaximumLength(255).WithMessage("Product name must not exceed 255 characters.");

        RuleForEach(x => x.Items)
            .ChildRules(item =>
            {
                item.RuleFor(i => i.Quantity)
                    .GreaterThan(0).WithMessage("Item quantity must be greater than zero.");
            })
            .When(x => x.Items != null);
    }
}
