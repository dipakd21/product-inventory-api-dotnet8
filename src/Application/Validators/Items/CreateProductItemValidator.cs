using Application.DTOs.Items;
using FluentValidation;

namespace Application.Validators.Items;

/// <summary>
/// Validation rules for <see cref="CreateProductItemDto"/>.
/// </summary>
public class CreateProductItemValidator : AbstractValidator<CreateProductItemDto>
{
    public CreateProductItemValidator()
    {
        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than zero.");
    }
}
