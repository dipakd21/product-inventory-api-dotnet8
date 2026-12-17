using Application.DTOs.Items;
using FluentValidation;

namespace Application.Validators.Items;

/// <summary>
/// Validation rules for <see cref="UpdateItemDto"/>.
/// </summary>
public class UpdateItemValidator : AbstractValidator<UpdateItemDto>
{
    public UpdateItemValidator()
    {
        RuleFor(x => x.ProductId)
            .GreaterThan(0).WithMessage("A valid ProductId greater than zero is required.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than zero.");
    }
}
