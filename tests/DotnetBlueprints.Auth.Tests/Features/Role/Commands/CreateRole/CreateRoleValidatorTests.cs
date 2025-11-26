using DotnetBlueprints.Auth.Application.Features.Role.Commands.CreateRole;
using System;
using System.Collections.Generic;
using FluentValidation.TestHelper;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.CreateRole;

public class CreateRoleToCompanyCommandValidatorTests
{
    private readonly CreateRoleToCompanyCommandValidator _validator;

    public CreateRoleToCompanyCommandValidatorTests()
    {
        _validator = new CreateRoleToCompanyCommandValidator();
    }

    [Fact]
    public void Should_Have_Error_When_RoleName_Is_Empty()
    {
        // Arrange  
        var command = new CreateRoleCommand("someRoles", new List<Guid> { Guid.NewGuid() });

        // Act  
        var result = _validator.TestValidate(command);

        // Assert  
        result.ShouldHaveValidationErrorFor(x => x.RoleName);
    }

    [Fact]
    public void Should_Have_Error_When_RoleName_Is_Null()
    {
        var command = new CreateRoleCommand(null, new List<Guid> { Guid.NewGuid() });

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.RoleName);
    }

    [Fact]
    public void Should_Have_Error_When_RoleName_Exceeds_Max_Length()
    {
        var command = new CreateRoleCommand(new string('a', 101), new List<Guid> { Guid.NewGuid() });

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.RoleName);
    }

    [Fact]
    public void Should_Not_Have_Error_When_RoleName_Is_Valid()
    {
        var command = new CreateRoleCommand("Valid role name", new List<Guid> { Guid.NewGuid() });

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(x => x.RoleName);
    }

    [Fact]
    public void Should_Have_Error_When_Permissions_Is_Null()
    {
        var command = new CreateRoleCommand("Some role", null);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Permissions);
    }

    [Fact]
    public void Should_Have_Error_When_Permissions_Is_Empty()
    {
        var command = new CreateRoleCommand("Some role", new List<Guid>());

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Permissions);
    }

    [Fact]
    public void Should_Not_Have_Error_When_Permissions_Has_At_Least_One_Item()
    {
        var command = new CreateRoleCommand("Some role", new List<Guid> { Guid.NewGuid() });

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(x => x.Permissions);
    }

    [Fact]
    public void Should_Not_Have_Any_Errors_When_Command_Is_Valid()
    {
        var command = new CreateRoleCommand("Valid role", new List<Guid> { Guid.NewGuid() });

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
