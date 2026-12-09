using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Domain.Common;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Properties.CreateProperty;

internal sealed class CreatePropertyCommandHandler
    : ICommandHandler<CreatePropertyCommand, PropertyListItemResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public CreatePropertyCommandHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<PropertyListItemResponse>> Handle(
        CreatePropertyCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);

        var addressResult = Address.Create(command.Address, command.City);
        if (addressResult.IsFailure)
        {
            return PropertyErrors.InvalidCreateDetails;
        }

        var propertyResult = Property.Create(organizationId, command.Name, addressResult.Value);
        if (propertyResult.IsFailure)
        {
            return propertyResult.Error == PropertyErrors.InvalidName
                ? PropertyErrors.InvalidCreateDetails
                : propertyResult.Error;
        }

        var property = propertyResult.Value;
        _dbContext.Properties.Add(property);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return PropertyMapper.ToResponse(property);
    }
}
