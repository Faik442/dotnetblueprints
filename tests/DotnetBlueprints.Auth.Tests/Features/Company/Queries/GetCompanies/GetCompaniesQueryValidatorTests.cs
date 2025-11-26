using DotnetBlueprints.Auth.Application.Features.Company.Queries.GetCompanies;
using FluentValidation.TestHelper;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Company.Queries.GetCompanies
{
    public class GetCompaniesQueryValidatorTests
    {
        private readonly GetCompaniesQueryValidator _validator = new();

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Should_Have_Error_When_Page_Is_Less_Than_1(int page)
        {
            var query = new GetCompaniesQuery(null, page, 20);
            var result = _validator.TestValidate(query);
            result.ShouldHaveValidationErrorFor(q => q.page);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void Should_Have_Error_When_PageSize_Is_Less_Than_1(int pageSize)
        {
            var query = new GetCompaniesQuery(null, 1, pageSize);
            var result = _validator.TestValidate(query);
            result.ShouldHaveValidationErrorFor(q => q.pageSize);
        }

        [Fact]
        public void Should_Not_Have_Error_For_Valid_Query()
        {
            var query = new GetCompaniesQuery("Test", 1, 20);
            var result = _validator.TestValidate(query);
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Should_Have_Error_When_PageSize_Exceeds_Max()
        {
            var query = new GetCompaniesQuery(null, 1, 101); // Assuming max is 100
            var result = _validator.TestValidate(query);
            result.ShouldHaveValidationErrorFor(q => q.pageSize);
        }
    }
}
