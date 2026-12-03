using AzubiGehaltsCheck.Api.Controllers;
using AzubiGehaltsCheck.Api.DTOs;
using AzubiGehaltsCheck.Domain.Entities;
using AzubiGehaltsCheck.Tests.Unit.Support;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AzubiGehaltsCheck.Tests.Unit.Controllers;

public class ResultControllerTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private ResultController CreateController(string? userId = TestDatabase.UserId)
    {
        var controller = new ResultController(_db.Context, TestHelpers.UserManager(userId).Object);
        TestHelpers.Attach(controller, TestHelpers.Principal(userId));
        return controller;
    }

    [Fact]
    public async Task GetOwnResults_Returns_Unauthorized_Without_User()
    {
        var result = await CreateController(null).GetOwnResults(CancellationToken.None);

        result.Result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task GetOwnResults_Returns_Only_Own_Results_Newest_First()
    {
        _db.SeedUser();
        _db.SeedUser(TestDatabase.OtherUserId, "other@example.com");
        _db.SeedResult(inputs: "{\"alt\":1}", createdAt: new DateTime(2026, 1, 1));
        _db.SeedResult(inputs: "{\"neu\":1}", createdAt: new DateTime(2026, 6, 1));
        _db.SeedResult(TestDatabase.OtherUserId, inputs: "{\"fremd\":1}", createdAt: new DateTime(2026, 7, 1));

        var result = await CreateController().GetOwnResults(CancellationToken.None);

        var value = result.Result.Should().BeOfType<OkObjectResult>().Subject
            .Value.Should().BeAssignableTo<IReadOnlyList<Result>>().Subject;
        value.Select(r => r.Inputs).Should().Equal("{\"neu\":1}", "{\"alt\":1}");
    }

    [Fact]
    public async Task SaveToResults_Returns_Unauthorized_Without_User()
    {
        var result = await CreateController(null)
            .SaveToResults(new PostResult { Inputs = "{}", SearchOutputs = "[]" }, CancellationToken.None);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task SaveToResults_Persists_The_Result_For_The_Current_User()
    {
        _db.SeedUser();

        var result = await CreateController().SaveToResults(
            new PostResult { Inputs = "{\"a\":1}", SearchOutputs = "[{\"id\":1}]" },
            CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().Be("Successfully created Result");

        await using var check = _db.CreateContext();
        var saved = await check.Results.SingleAsync();
        saved.UserId.Should().Be(TestDatabase.UserId);
        saved.Inputs.Should().Be("{\"a\":1}");
        saved.SearchOutputs.Should().Be("[{\"id\":1}]");
        saved.CreatedAt.Should().BeCloseTo(DateTime.Now, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task DeleteResultById_Removes_The_Own_Result()
    {
        _db.SeedUser();
        var resultRow = _db.SeedResult();

        var result = await CreateController().DeleteResultById(resultRow.Id, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().Be("Deleted Result successfully");

        await using var check = _db.CreateContext();
        (await check.Results.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task DeleteResultById_Does_Not_Delete_A_Foreign_Result()
    {
        _db.SeedUser();
        _db.SeedUser(TestDatabase.OtherUserId, "other@example.com");
        var foreign = _db.SeedResult(TestDatabase.OtherUserId);

        var result = await CreateController().DeleteResultById(foreign.Id, CancellationToken.None);

        result.Should().BeOfType<NotFoundResult>();

        await using var check = _db.CreateContext();
        (await check.Results.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task DeleteResultById_Returns_Unauthorized_Without_User()
    {
        var result = await CreateController(null).DeleteResultById(1, CancellationToken.None);

        result.Should().BeOfType<UnauthorizedResult>();
    }
}
