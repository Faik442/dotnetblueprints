using DotnetBlueprints.Auth.Application.Features.Role.Commands.UpdateRole;
using DotnetBlueprints.Auth.Application.Interfaces;
using FluentValidation;
using FluentValidation.TestHelper;
using Microsoft.EntityFrameworkCore;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.UpdateRole;

public sealed class UpdateRoleCommandValidatorTests
{
    private readonly UpdateRoleCommandValidator _validator;

    public UpdateRoleCommandValidatorTests()
    {
        var contextMock = new Mock<IAuthDbContext>();
        _validator = new UpdateRoleCommandValidator(contextMock.Object);
    }

    [Fact]
    public void Should_Have_Error_When_RoleId_Is_Empty()
    {
        var command = new UpdateRoleCommand
        {
            RoleId = Guid.Empty,
            Name = "ValidName"
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.RoleId)
              .WithErrorMessage("Role ID must be a valid GUID.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_RoleId_Is_Valid()
    {
        var command = new UpdateRoleCommand
        {
            RoleId = Guid.NewGuid(),
            Name = "ValidName"
        };

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(x => x.RoleId);
    }

    [Fact]
    public void Should_Have_Error_When_Name_Is_Empty()
    {
        var command = new UpdateRoleCommand
        {
            RoleId = Guid.NewGuid(),
            Name = string.Empty
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Should_Have_Error_When_Name_Is_Too_Short()
    {
        var command = new UpdateRoleCommand
        {
            RoleId = Guid.NewGuid(),
            Name = "A" // 1 karakter
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Should_Have_Error_When_Name_Is_Too_Long()
    {
        var longName = new string('a', 65); // 64 üstü

        var command = new UpdateRoleCommand
        {
            RoleId = Guid.NewGuid(),
            Name = longName
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Should_Have_Error_When_Name_Has_Invalid_Characters()
    {
        var command = new UpdateRoleCommand
        {
            RoleId = Guid.NewGuid(),
            Name = "Invalid*Name!" // regex dışı karakterler
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Name)
              .WithErrorMessage("Name contains invalid characters.");
    }

    [Fact]
    public void Should_Have_Error_When_Name_Has_Leading_Or_Trailing_Whitespace()
    {
        var command = new UpdateRoleCommand
        {
            RoleId = Guid.NewGuid(),
            Name = " NameWithSpace " // başta/sonda boşluk
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Name)
              .WithErrorMessage("Name must not start or end with whitespace.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_Name_Is_Valid()
    {
        var command = new UpdateRoleCommand
        {
            RoleId = Guid.NewGuid(),
            Name = "Role_Admin 01-Test" // regex’e uygun: harf, rakam, boşluk, ., _, -
        };

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(x => x.Name);
    }
}