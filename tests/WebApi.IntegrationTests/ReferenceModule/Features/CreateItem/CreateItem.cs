using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.WebApi.IntegrationTests.ReferenceModule.Domain;
using Origin.WebApi.IntegrationTests.ReferenceModule.Infrastructure;

namespace Origin.WebApi.IntegrationTests.ReferenceModule.Features.CreateItem;

internal sealed record CreateItemCommand(string Name, int Quantity) : ICommand<Result<Guid>>;

internal sealed class CreateItemValidator : AbstractValidator<CreateItemCommand>
{
    public CreateItemValidator()
    {
        RuleFor(command => command.Name).NotEmpty().WithErrorCode("name_required").WithMessage("Enter a name");
        RuleFor(command => command.Quantity).GreaterThanOrEqualTo(0)
            .WithErrorCode("quantity_negative").WithMessage("Enter zero or more");
    }
}

internal sealed class CreateItemHandler(ReferenceDbContext context) : ICommandHandler<CreateItemCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateItemCommand request, CancellationToken cancellationToken)
    {
        var item = new Item(request.Name, request.Quantity);
        context.Items.Add(item);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Error.Conflict("name_taken", "An item with this name already exists");
        }

        return item.Id;
    }
}
