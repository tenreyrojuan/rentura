using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Domain.Payments;
using Rentura.Domain.Properties;
using Rentura.Domain.Tenants;
using Rentura.SharedKernel;

namespace Rentura.Domain.UnitTests.Common;

public sealed class StronglyTypedIdsTests
{
    [Fact]
    public void AllStronglyTypedIds_ShouldSupportNewFromImplicitGuidAndToString()
    {
        AssertIdContract(OrganizationId.New(), OrganizationId.From, id => id);
        AssertIdContract(UserId.New(), UserId.From, id => id);
        AssertIdContract(MembershipId.New(), MembershipId.From, id => id);
        AssertIdContract(RefreshTokenId.New(), RefreshTokenId.From, id => id);
        AssertIdContract(PropertyId.New(), PropertyId.From, id => id);
        AssertIdContract(UnitId.New(), UnitId.From, id => id);
        AssertIdContract(LeaseId.New(), LeaseId.From, id => id);
        AssertIdContract(TenantInvitationId.New(), TenantInvitationId.From, id => id);
        AssertIdContract(RentalPaymentId.New(), RentalPaymentId.From, id => id);
        AssertIdContract(MaintenanceTicketId.New(), MaintenanceTicketId.From, id => id);
        AssertIdContract(MaintenanceQuoteId.New(), MaintenanceQuoteId.From, id => id);
    }

    private static void AssertIdContract<TId>(
        TId generated,
        Func<Guid, TId> fromGuid,
        Func<TId, Guid> toGuid)
        where TId : struct, IStronglyTypedId<TId>
    {
        Assert.NotEqual(Guid.Empty, generated.Value);
        Assert.Equal(generated.Value, toGuid(generated));
        Assert.Equal(generated.Value.ToString(), generated.ToString());

        var raw = Guid.NewGuid();
        var recreated = fromGuid(raw);
        Assert.Equal(raw, recreated.Value);
        Assert.Equal(fromGuid(raw), recreated);
    }
}
