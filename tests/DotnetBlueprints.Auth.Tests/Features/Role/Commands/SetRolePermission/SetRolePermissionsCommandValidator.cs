using DotnetBlueprints.Auth.Application.Features.Role.Commands.SetRolePermission;
using FluentValidation;
using FluentValidation.TestHelper;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.SetRolePermission;

public class SetRolePermissionsCommandValidatorTests
{
    private readonly SetRolePermissionsCommandValidator _validator;

    public SetRolePermissionsCommandValidatorTests()
    {
        _validator = new SetRolePermissionsCommandValidator();
    }

    [Fact]
    public void Should_Have_Error_When_RoleId_Is_Empty()
    {
        // Arrange
        var command = new SetRolePermissionsCommand(
            RoleId: Guid.Empty,
            PermissionIds: new List<Guid> { Guid.NewGuid() }
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.RoleId)
              .WithErrorMessage("Role ID must be a valid GUID.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_RoleId_Is_Valid()
    {
        var command = new SetRolePermissionsCommand(
            RoleId: Guid.NewGuid(),
            PermissionIds: new List<Guid> { Guid.NewGuid() }
        );

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(x => x.RoleId);
    }

    [Fact]
    public void Should_Have_Error_When_PermissionIds_Is_Null()
    {
        var command = new SetRolePermissionsCommand(
            RoleId: Guid.NewGuid(),
            PermissionIds: null
        );

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.PermissionIds)
              .WithErrorMessage("PermissionIds must be valid Guids");
    }

    [Fact]
    public void Should_Not_Have_Error_When_PermissionIds_Is_Not_Null()
    {
        // Boş liste bile valid, çünkü sadece NotNull kuralın var
        var command = new SetRolePermissionsCommand(
            RoleId: Guid.NewGuid(),
            PermissionIds: new List<Guid>() // empty ama null değil
        );

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(x => x.PermissionIds);
    }
}
