using DotnetBlueprints.Auth.Application.Features.User.Commands.RemoveUserFromCompany;
using FluentValidation;
using FluentValidation.TestHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.RemoveUserFromCompany;

public sealed class RemoveUserFromCompanyCommandValidatorTests
{
    private readonly RemoveUserFromCompanyCommandValidator _validator;

    public RemoveUserFromCompanyCommandValidatorTests()
    {
        _validator = new RemoveUserFromCompanyCommandValidator();
    }

    private static RemoveUserFromCompanyCommand CreateValidCommand()
    {
        return new RemoveUserFromCompanyCommand(
            UserId: Guid.NewGuid(),
            CompanyId: Guid.NewGuid()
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
    public void Should_Have_Error_When_CompanyId_Is_Empty()
    {
        var cmd = CreateValidCommand() with { CompanyId = Guid.Empty };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.CompanyId)
              .WithErrorMessage("Company ID must be a valid GUID.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_UserId_And_CompanyId_Are_Valid()
    {
        var cmd = CreateValidCommand();

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.UserId);
        result.ShouldNotHaveValidationErrorFor(x => x.CompanyId);
    }
}
