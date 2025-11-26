using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using DotnetBlueprints.Auth.Application.Features.Company.Queries.GetCompanyById;
using DotnetBlueprints.Auth.Application.Interfaces;
using DotnetBlueprints.Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Company.Queries.GetCompanyById
{
    public class GetCompanyByIdQueryHandlerTests
    {
        private readonly Mock<IAuthDbContext> _contextMock;
        private readonly Mock<IMapper> _mapperMock;
        private readonly GetCompanyByIdQueryHandler _handler;

        public GetCompanyByIdQueryHandlerTests()
        {
            _contextMock = new Mock<IAuthDbContext>();
            _mapperMock = new Mock<IMapper>();

            _handler = new GetCompanyByIdQueryHandler(
                _contextMock.Object,
                _mapperMock.Object);
        }

        // DbSet<Company> mock
        private static DbSet<DotnetBlueprints.Auth.Domain.Entities.Company> CreateMockDbSet(List<DotnetBlueprints.Auth.Domain.Entities.Company> companies)
        {
            var queryable = companies.AsQueryable();

            var mockSet = new Mock<DbSet<DotnetBlueprints.Auth.Domain.Entities.Company>>();

            mockSet.As<IQueryable<DotnetBlueprints.Auth.Domain.Entities.Company>>()
                   .Setup(m => m.Provider)
                   .Returns(queryable.Provider);

            mockSet.As<IQueryable<DotnetBlueprints.Auth.Domain.Entities.Company>>()
                   .Setup(m => m.Expression)
                   .Returns(queryable.Expression);

            mockSet.As<IQueryable<DotnetBlueprints.Auth.Domain.Entities.Company>>()
                   .Setup(m => m.ElementType)
                   .Returns(queryable.ElementType);

            mockSet.As<IQueryable<DotnetBlueprints.Auth.Domain.Entities.Company>>()
                   .Setup(m => m.GetEnumerator())
                   .Returns(() => queryable.GetEnumerator());

            return mockSet.Object;
        }

        [Fact]
        public async Task ReturnsCompanyWhenFound()
        {
            // Arrange
            var alpha = new DotnetBlueprints.Auth.Domain.Entities.Company("Alpha");
            var beta = new DotnetBlueprints.Auth.Domain.Entities.Company("Beta");
            var gamma = new DotnetBlueprints.Auth.Domain.Entities.Company("Gamma");

            var companyId = beta.Id; // test edeceğimiz Id

            var companies = new List<DotnetBlueprints.Auth.Domain.Entities.Company> { alpha, beta, gamma };

            _contextMock
                .Setup(c => c.Companies)
                .Returns(CreateMockDbSet(companies));

            _mapperMock
                .Setup(m => m.Map<CompanyDto>(
                    It.Is<DotnetBlueprints.Auth.Domain.Entities.Company>(c => c.Id == companyId)))
                .Returns(new CompanyDto
                {
                    Id = companyId,
                    Name = "Beta",
                    Members = beta.Members.ToList(),
                    Roles = beta.Members
                        .SelectMany(m => m.UserRoles.Select(ur => ur.Role))
                        .ToList()
                });

            // Act
            var result = await _handler.Handle(
                new GetCompanyByIdQuery(companyId),
                CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Beta", result.Name);
        }

        [Fact]
        public async Task ReturnsNullWhenNotFound()
        {
            // Arrange
            var companies = new List<DotnetBlueprints.Auth.Domain.Entities.Company>
            {
                new DotnetBlueprints.Auth.Domain.Entities.Company("Alpha"),
                new DotnetBlueprints.Auth.Domain.Entities.Company("Beta"),
                new DotnetBlueprints.Auth.Domain.Entities.Company("Gamma")
            };

            _contextMock
                .Setup(c => c.Companies)
                .Returns(CreateMockDbSet(companies));

            var nonExistingId = Guid.NewGuid();

            // Eğer handler null entity için Map çağırıyorsa diye (çağırmıyorsa bile zararı yok)
            _mapperMock
                .Setup(m => m.Map<CompanyDto>(It.IsAny<DotnetBlueprints.Auth.Domain.Entities.Company?>()))
                .Returns((CompanyDto?)null);

            // Act
            var result = await _handler.Handle(
                new GetCompanyByIdQuery(nonExistingId),
                CancellationToken.None);

            // Assert
            Assert.Null(result);
        }
    }
}
