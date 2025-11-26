using DotnetBlueprints.Auth.Application.Features.Company.Commands.CreateCompany;
using FluentValidation.TestHelper;
using Xunit;

namespace DotnetBlueprints.Auth.Application.Tests.Features.Company.Commands.CreateCompany
{
    public class CreateCompanyCommandValidatorTests
    {
      private readonly CreateCompanyCommandValidator _validator;

      public CreateCompanyCommandValidatorTests()
      {
          _validator = new CreateCompanyCommandValidator();
      }

      [Fact]
      public void Validate_Should_Pass_When_Name_Is_Valid()
      {
          // Arrange
          var command = new CreateCompanyCommand("Valid Company Name");

          // Act
          var result = _validator.TestValidate(command);

          // Assert
          result.ShouldNotHaveAnyValidationErrors();
      }

      [Fact]
      public void Validate_Should_Have_Error_When_Name_Is_Empty()
      {
          // Arrange
          var command = new CreateCompanyCommand(string.Empty);

          // Act
          var result = _validator.TestValidate(command);

          // Assert
          result.ShouldHaveValidationErrorFor(x => x.Name)
                .WithErrorMessage("Company name is required.");
      }

      [Fact]
      public void Validate_Should_Have_Error_When_Name_Too_Long()
      {
          // Arrange
          var longName = new string('A', 201); // 201 karakter
          var command = new CreateCompanyCommand(longName);

          // Act
          var result = _validator.TestValidate(command);

          // Assert
          result.ShouldHaveValidationErrorFor(x => x.Name)
                .WithErrorMessage("Company name must be at most 200 characters.");
      }
    }
}
