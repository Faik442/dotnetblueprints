using DotnetBlueprints.Auth.Application.Features.User.Commands.RemoveRoleFromUserInCompany;
using FluentValidation;
using FluentValidation.TestHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.RemoveRoleFromUserInCompany;

public sealed class RemoveRoleFromUserCommandValidatorTests
{
    private readonly RemoveRoleFromUserCommandValidator _validator;

    public RemoveRoleFromUserCommandValidatorTests()
    {
        _validator = new RemoveRoleFromUserCommandValidator();
    }

    private static RemoveRoleFromUserCommand CreateValidCommand()
    {
        return new RemoveRoleFromUserCommand(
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
    public void Should_Have_Error_When_RoleIds_Is_Null()
    {
        var cmd = CreateValidCommand() with { RoleIds = null! };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.RoleIds)
              .WithErrorMessage("RoleIds must be valid GUIDs");
    }

    [Fact]
    public void Should_Not_Have_Error_When_RoleIds_Is_Not_Null()
    {
        // Boş liste bile şu anki kurala göre geçerli (sadece NotNull var)
        var cmd = CreateValidCommand() with
        {
            RoleIds = new List<Guid>()
        };

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.RoleIds);
    }
}
