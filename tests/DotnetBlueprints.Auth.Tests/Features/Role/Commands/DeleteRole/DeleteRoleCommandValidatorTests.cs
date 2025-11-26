using DotnetBlueprints.Auth.Application.Features.Role.Commands.DeleteRole;
using FluentValidation;
using FluentValidation.TestHelper;
using System;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.CreateRole;

public class DeleteRoleCommandValidatorTests
{
    private readonly DeleteRoleCommandValidator _validator;

    public DeleteRoleCommandValidatorTests()
    {
        _validator = new DeleteRoleCommandValidator();
    }

    [Fact]
    public void Should_Have_Error_When_RoleId_Is_Empty()
    {
        // Arrange
        var command = new DeleteRoleCommand(Guid.Empty);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.RoleId)
              .WithErrorMessage("Role ID must be a valid GUID.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_RoleId_Is_Not_Empty()
    {
        // Arrange
        var command = new DeleteRoleCommand(Guid.NewGuid());

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.RoleId);
    }
}
