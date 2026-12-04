using AzubiGehaltsCheck.Api.Controllers;
using AzubiGehaltsCheck.Api.DTOs;
using AzubiGehaltsCheck.Domain.Check;
using AzubiGehaltsCheck.Tests.Unit.Support;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AzubiGehaltsCheck.Tests.Unit.Controllers;

public class ProfileControllerTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private ProfileController CreateController(string? userId = TestDatabase.UserId)
    {
        var controller = new ProfileController(_db.Context, TestHelpers.UserManager(userId).Object);
        TestHelpers.Attach(controller, TestHelpers.Principal(userId));
        return controller;
    }

    private static UpdateProfileRequest EmptyRequest => new();

    private static UpdateProfileRequest SampleRequest => new()
    {
        YearBorn = 2005,
        TrainingType = TrainingType.InCompany,
        GrossSalary = 900m,
        LivesWithParents = false,
        CommuteKm = 12.5m,
        PreviousQualification = false,
        IsMarried = true,
        ChildrenInHousehold = true,
    };

    [Fact]
    public async Task GetAccountDetails_Returns_Unauthorized_Without_User()
    {
        var result = await CreateController(null).GetAccountDetails(CancellationToken.None);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task GetAccountDetails_Returns_NotFound_When_No_Profile_Exists()
    {
        _db.SeedUser();

        var result = await CreateController().GetAccountDetails(CancellationToken.None);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetAccountDetails_Returns_Stored_Values()
    {
        _db.SeedUser();
        _db.SeedProfile(configure: p =>
        {
            p.YearBorn = 2005;
            p.TrainingType = TrainingType.SchoolBased;
            p.GrossSalary = 850.50m;
            p.LivesWithParents = true;
            p.CommuteKm = 20m;
            p.PreviousQualification = false;
            p.IsMarried = false;
            p.ChildrenInHousehold = false;
        });

        var result = await CreateController().GetAccountDetails(CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().BeEquivalentTo(new UpdateProfileRequest
            {
                YearBorn = 2005,
                TrainingType = TrainingType.SchoolBased,
                GrossSalary = 850.50m,
                LivesWithParents = true,
                CommuteKm = 20m,
                PreviousQualification = false,
                IsMarried = false,
                ChildrenInHousehold = false,
            });
    }

    [Fact]
    public async Task DeleteProfile_Removes_Only_The_Own_Profile()
    {
        _db.SeedUser();
        _db.SeedUser(TestDatabase.OtherUserId, "other@example.com");
        _db.SeedProfile();
        _db.SeedProfile(TestDatabase.OtherUserId);

        var result = await CreateController().DeleteProfile(CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
        await using var check = _db.CreateContext();
        (await check.Profiles.Select(p => p.UserId).ToListAsync())
            .Should().BeEquivalentTo([TestDatabase.OtherUserId]);
    }

    [Fact]
    public async Task UpdateProfile_Deletes_The_Profile_When_All_Fields_Are_Empty()
    {
        _db.SeedUser();
        _db.SeedProfile(configure: p => p.YearBorn = 2000);

        var result = await CreateController().UpdateProfile(EmptyRequest, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
        await using var check = _db.CreateContext();
        (await check.Profiles.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task UpdateProfile_Creates_A_Profile_When_None_Exists()
    {
        _db.SeedUser();

        var result = await CreateController().UpdateProfile(SampleRequest, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
        await using var check = _db.CreateContext();
        var profile = await check.Profiles.SingleAsync();
        profile.UserId.Should().Be(TestDatabase.UserId);
        profile.YearBorn.Should().Be(2005);
        profile.TrainingType.Should().Be(TrainingType.InCompany);
        profile.GrossSalary.Should().Be(900m);
        profile.LivesWithParents.Should().BeFalse();
        profile.CommuteKm.Should().Be(12.5m);
        profile.IsMarried.Should().BeTrue();
        profile.ChildrenInHousehold.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateProfile_Overwrites_Existing_Values()
    {
        _db.SeedUser();
        _db.SeedProfile(configure: p =>
        {
            p.YearBorn = 1990;
            p.GrossSalary = 100m;
            p.IsMarried = false;
        });

        var result = await CreateController().UpdateProfile(SampleRequest, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
        await using var check = _db.CreateContext();
        var profile = await check.Profiles.SingleAsync();
        profile.YearBorn.Should().Be(2005);
        profile.GrossSalary.Should().Be(900m);
        profile.IsMarried.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateProfile_Does_Not_Touch_Another_Users_Profile()
    {
        _db.SeedUser();
        _db.SeedUser(TestDatabase.OtherUserId, "other@example.com");
        _db.SeedProfile(TestDatabase.OtherUserId, p => p.YearBorn = 1999);

        var result = await CreateController().UpdateProfile(SampleRequest, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
        await using var check = _db.CreateContext();
        (await check.Profiles.SingleAsync(p => p.UserId == TestDatabase.OtherUserId))
            .YearBorn.Should().Be(1999);
        (await check.Profiles.SingleAsync(p => p.UserId == TestDatabase.UserId))
            .YearBorn.Should().Be(2005);
    }
}
