using DotnetBlueprints.Auth.Application.Features.User.Commands.AddUserToCompany;
using FluentValidation;
using FluentValidation.TestHelper;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.AddUserToCompany;

public sealed class AddUserToCompanyCommandValidatorTests
{
    private readonly AddUserToCompanyCommandValidator _validator;

    public AddUserToCompanyCommandValidatorTests()
    {
        _validator = new AddUserToCompanyCommandValidator();
    }

    private static AddUserToCompanyCommand CreateValidCommand()
    {
        return new AddUserToCompanyCommand(
            CompanyId: Guid.NewGuid(),
            Email: "user@example.com",
            DisplayName: "Test User",
            Password: "Abc123!",
            RoleIds: new[] { Guid.NewGuid() }
        );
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
    public void Should_Not_Have_Error_When_CompanyId_Is_Valid()
    {
        var cmd = CreateValidCommand();

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.CompanyId);
    }

    [Fact]
    public void Should_Have_Error_When_Email_Is_Empty()
    {
        var cmd = CreateValidCommand() with { Email = string.Empty };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Email)
              .WithErrorMessage("Email must not be empty.");
    }

    [Fact]
    public void Should_Have_Error_When_Email_Is_Invalid_Format()
    {
        var cmd = CreateValidCommand() with { Email = "not-an-email" };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Email)
              .WithErrorMessage("Invalid email format.");
    }

    [Fact]
    public void Should_Have_Error_When_Email_Is_Too_Long()
    {
        var longEmail = new string('a', 260);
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
    public void Should_Have_Error_When_DisplayName_Is_Empty()
    {
        var cmd = CreateValidCommand() with { DisplayName = string.Empty };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.DisplayName);
    }

    [Fact]
    public void Should_Have_Error_When_DisplayName_Is_Too_Long()
    {
        var cmd = CreateValidCommand() with { DisplayName = new string('a', 101) };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.DisplayName);
    }

    [Fact]
    public void Should_Not_Have_Error_When_DisplayName_Is_Valid()
    {
        var cmd = CreateValidCommand() with { DisplayName = "Valid Display Name" };

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.DisplayName);
    }

    [Fact]
    public void Should_Have_Error_When_Password_Is_Empty()
    {
        var cmd = CreateValidCommand() with { Password = string.Empty };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Password)
              .WithErrorMessage("Password must not be empty.");
    }

    [Fact]
    public void Should_Have_Error_When_Password_Is_Too_Short()
    {
        var cmd = CreateValidCommand() with { Password = "A1a!" }; // < 6

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void Should_Have_Error_When_Password_Is_Too_Long()
    {
        var cmd = CreateValidCommand() with { Password = new string('A', 26) + "1!" };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void Should_Have_Error_When_Password_Missing_Uppercase()
    {
        var cmd = CreateValidCommand() with { Password = "abc123!" };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Password)
              .WithErrorMessage("Password must contain at least one uppercase letter.");
    }

    [Fact]
    public void Should_Have_Error_When_Password_Missing_Lowercase()
    {
        var cmd = CreateValidCommand() with { Password = "ABC123!" };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Password)
              .WithErrorMessage("Password must contain at least one lowercase letter.");
    }

    [Fact]
    public void Should_Have_Error_When_Password_Missing_Digit()
    {
        var cmd = CreateValidCommand() with { Password = "Abcdef!" };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Password)
              .WithErrorMessage("Password must contain at least one digit.");
    }

    [Fact]
    public void Should_Have_Error_When_Password_Missing_Special()
    {
        var cmd = CreateValidCommand() with { Password = "Abc1234" };

        var result = _validator.TestValidate(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Password)
              .WithErrorMessage("Password must contain at least one punctuation or special character.");
    }

    [Fact]
    public void Should_Not_Have_Error_When_Password_Is_Strong()
    {
        var cmd = CreateValidCommand() with { Password = "Abc123!" };

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void Should_Have_Error_When_RoleIds_Contains_Empty_Guid()
    {
        var cmd = CreateValidCommand() with
        {
            RoleIds = new[] { Guid.Empty, Guid.NewGuid() }
        };

        var result = _validator.TestValidate(cmd);

        // Koleksiyon elemanı için string path kullanmak en kolayı:
        result.ShouldHaveValidationErrorFor("RoleIds[0]");
    }

    [Fact]
    public void Should_Not_Have_Error_When_RoleIds_All_Valid()
    {
        var cmd = CreateValidCommand() with
        {
            RoleIds = new[] { Guid.NewGuid(), Guid.NewGuid() }
        };

        var result = _validator.TestValidate(cmd);

        result.ShouldNotHaveAnyValidationErrors();
    }
}