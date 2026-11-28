using backend.Data;
using backend.Models.Registration;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class RegistrationDataModelTests
{
    [Fact]
    public void RegistrationApplicationUsesIndependentLifecycleStates()
    {
        Assert.True(RegistrationApplicationStatuses.IsValid(
            RegistrationApplicationStatuses.Submitted));
        Assert.True(RegistrationApplicationStatuses.IsValid(
            RegistrationApplicationStatuses.MoreInformationRequired));
        Assert.True(RegistrationApplicationStatuses.IsValid(
            RegistrationApplicationStatuses.Approved));
        Assert.False(RegistrationApplicationStatuses.IsValid("Active"));
    }

    [Fact]
    public void RegistrationApplicationModelHasUniqueTrackingAndProvisioningIndexes()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        using var context = new ApplicationDbContext(options);
        var entity = context.Model.FindEntityType(typeof(RegistrationApplication));
        var indexes = entity!.GetIndexes().ToList();

        Assert.Contains(indexes, index =>
            index.IsUnique &&
            index.Properties.Single().Name ==
            nameof(RegistrationApplication.ApplicationReference));
        Assert.Contains(indexes, index =>
            index.IsUnique &&
            index.Properties.Single().Name ==
            nameof(RegistrationApplication.TrackingSecretHash));
        Assert.Contains(indexes, index =>
            index.IsUnique &&
            index.Properties.Single().Name ==
            nameof(RegistrationApplication.ApprovedIndustryId));
    }
}
