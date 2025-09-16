using FluentValidation;
using TransactionService.Application.DTOs.Requests;

namespace TransactionService.Application.Validations;

public class CreateTransactionDtoValidator : AbstractValidator<CreateTransactionDto>
{
    public CreateTransactionDtoValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("Customer ID is required.");

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Invalid transaction type.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be positive.");
    }
}