using DotnetBlueprints.Auth.Application.Features.User.Commands.UpdateUserProfile;
using FluentValidation;
using FluentValidation.TestHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.UpdateUserProfile;

public sealed class UpdateUserProfileCommandValidatorTests
{
    private readonly UpdateUserProfileCommandValidator _validator;

    public UpdateUserProfileCommandValidatorTests()
    {
        _validator = new UpdateUserProfileCommandValidator();
    }

    private static UpdateUserProfileCommand CreateValidCommand()
    {
        return new UpdateUserProfileCommand(
            UserId: Guid.NewGuid(),
            Email: "user@example.com",
            DisplayName: "Test User"
        );
    }

    [Fact]
    public void Should_Have_Error_When_UserId_Is_Empty()
    {
        var cmd = CreateValidCommand() with { UserId = Guid.Empty };

        var result = _validator.TestValidate(cmd);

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
    public void Should_Have_Error_When_Email_Is_Empty()
    {
        var cmd = CreateValidCommand() with { Email = string.Empty };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Email)
              .WithErrorMessage("Email is required.");
    }

    [Fact]
    public void Should_Have_Error_When_Email_Is_Invalid_Format()
    {
        var cmd = CreateValidCommand() with { Email = "not-an-email" };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Email)
              .WithErrorMessage("Email is not valid.");
    }

    [Fact]
    public void Should_Have_Error_When_Email_Is_Too_Long()
    {
        var longEmail = new string('a', 260) + "@example.com";

        var cmd = CreateValidCommand() with { Email = longEmail };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Should_Not_Have_Error_When_Email_Is_Valid()
    {
        var cmd = CreateValidCommand() with { Email = "valid.email+test@example.com" };

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Should_Not_Have_Error_When_DisplayName_Is_Null()
    {
        var cmd = CreateValidCommand() with { DisplayName = null };

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.DisplayName);
    }

    [Fact]
    public void Should_Have_Error_When_DisplayName_Is_Too_Long()
    {
        var longName = new string('a', 257);

        var cmd = CreateValidCommand() with { DisplayName = longName };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.DisplayName);
    }

    [Fact]
    public void Should_Not_Have_Error_When_DisplayName_Is_Valid()
    {
        var cmd = CreateValidCommand() with { DisplayName = "Some Normal Name" };

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.DisplayName);
    }
}