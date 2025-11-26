using DotnetBlueprints.Auth.Application.Features.User.Commands.AssignRoleToUserInCompany;
using FluentValidation;
using FluentValidation.TestHelper;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.AssignRoleToUserInCompany;

public class AssignRoleToUserCommandValidatorTests
{
    private readonly AssignRoleToUserCommandValidator _validator;

    public AssignRoleToUserCommandValidatorTests()
    {
        _validator = new AssignRoleToUserCommandValidator();
    }

    private static AssignRoleToUserCommand CreateValidCommand()
    {
        return new AssignRoleToUserCommand(
            UserId: Guid.NewGuid(),
            RoleIds: new List<Guid> { Guid.NewGuid(), Guid.NewGuid() }
        );
    }

    [Fact]
    public void Should_Have_Error_When_UserId_Is_Empty()
    {
        // Arrange
        var cmd = CreateValidCommand() with { UserId = Guid.Empty };

        // Act
        var result = _validator.TestValidate(cmd);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.UserId)
              .WithErrorMessage("User ID must be a valid GUID.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_UserId_Is_Valid()
    {
        var cmd = CreateValidCommand();

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.UserId);
    }

    [Fact]
    public void Should_Have_Error_When_Any_RoleId_Is_Empty()
    {
        var cmd = CreateValidCommand() with
        {
            RoleIds = new List<Guid> { Guid.Empty, Guid.NewGuid() }
        };

        var result = _validator.TestValidate(cmd);

        // Koleksiyon elemanına indeks ile bakmak en pratik yol:
        result.ShouldHaveValidationErrorFor("RoleIds[0]")
              .WithErrorMessage("Each role ID must be a non-empty GUID.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_All_RoleIds_Are_Valid()
    {
        var cmd = CreateValidCommand() with
        {
            RoleIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() }
        };

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_Not_Have_Error_When_RoleIds_Is_Empty_List()
    {
        // Şu anki kurala göre: boş liste → RuleForEach çalışmaz, hata yok.
        var cmd = CreateValidCommand() with
        {
            RoleIds = new List<Guid>()
        };

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.RoleIds);
    }
}