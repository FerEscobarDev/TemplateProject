using FluentValidation;
using FluentValidation.Results;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Abstractions.Behaviors
{
    internal static class ValidationDecorator
    {
        internal sealed class CommandBaseHandler<TCommand>(
            ICommandHandler<TCommand> inner,
            IEnumerable<IValidator<TCommand>> validators)
            : ICommandHandler<TCommand> where TCommand : ICommand
        {
            public async Task<Result> Handle(TCommand command, CancellationToken cancellationToken)
            {
                var context = new ValidationContext<TCommand>(command);
                ValidationResult[] validationResults = await Task.WhenAll(
                    validators.Select(validator => validator.ValidateAsync(context, cancellationToken)));

                ValidationFailure[] failures = validationResults
                    .SelectMany(result => result.Errors)
                    .Where(failure => failure is not null)
                    .ToArray();

                if (failures.Length != 0)
                {
                    return Result.Failure(CreateValidationError(failures));
                }

                return await inner.Handle(command, cancellationToken);
            }
        }

        internal sealed class CommandHandler<TCommand, TResponse>(
                ICommandHandler<TCommand, TResponse> inner,
                IEnumerable<IValidator<TCommand>> validators)
                : ICommandHandler<TCommand, TResponse> where TCommand : ICommand<TResponse>
        {
            public async Task<Result<TResponse>> Handle(TCommand regenerateRecoveriCodesCommand, CancellationToken cancellationToken)
            {
                var context = new ValidationContext<TCommand>(regenerateRecoveriCodesCommand);
                ValidationResult[] validationResults = await Task.WhenAll(
                    validators.Select(validator => validator.ValidateAsync(context, cancellationToken)));

                ValidationFailure[] failures = validationResults
                    .SelectMany(result => result.Errors)
                    .Where(failure => failure is not null)
                    .ToArray();

                if (failures.Length != 0)
                {
                    return Result.Failure<TResponse>(CreateValidationError(failures));
                }

                return await inner.Handle(regenerateRecoveriCodesCommand, cancellationToken);
            }
        }

        private static ValidationError CreateValidationError(ValidationFailure[] validationFailures) =>
            new(validationFailures.Select(failure => Error.Problem(failure.ErrorCode, failure.ErrorMessage)).ToArray());
    }
}
