using System;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using DotnetBlueprints.Auth.Application.Features.Company.Queries.GetCompanyById;
using DotnetBlueprints.Auth.Application.Interfaces;
using DotnetBlueprints.Auth.Infrastructure.Persistence;
using DotnetBlueprints.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using CompanyEntity = DotnetBlueprints.Auth.Domain.Entities.Company;

namespace DotnetBlueprints.Auth.Tests.Features.Company.Queries.GetCompanyById
{
    public class GetCompanyByIdQueryHandlerTests
    {
        private readonly AuthDbContext _db;
        private readonly Mock<IMapper> _mapperMock = new();
        private readonly GetCompanyByIdQueryHandler _handler;

        public GetCompanyByIdQueryHandlerTests()
        {
            var options = new DbContextOptionsBuilder<AuthDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _db = new AuthDbContext(options);

            var contextMock = new Mock<IAuthDbContext>();
            contextMock.SetupGet(c => c.Companies).Returns(_db.Companies);

            _handler = new GetCompanyByIdQueryHandler(contextMock.Object, _mapperMock.Object);
        }

        [Fact]
        public async Task ReturnsCompanyWhenFound()
        {
            var alpha = new CompanyEntity("Alpha");
            var beta = new CompanyEntity("Beta");
            var gamma = new CompanyEntity("Gamma");
            _db.Companies.AddRange(alpha, beta, gamma);
            await _db.SaveChangesAsync();

            _mapperMock
                .Setup(m => m.Map<CompanyDto>(It.Is<CompanyEntity>(c => c.Id == beta.Id)))
                .Returns(new CompanyDto { Id = beta.Id, Name = "Beta" });

            var result = await _handler.Handle(new GetCompanyByIdQuery(beta.Id), CancellationToken.None);

            Assert.NotNull(result);
            Assert.Equal(beta.Id, result.Id);
            Assert.Equal("Beta", result.Name);
        }

        [Fact]
        public async Task ThrowsNotFoundWhenCompanyDoesNotExist()
        {
            _db.Companies.Add(new CompanyEntity("Alpha"));
            await _db.SaveChangesAsync();

            await Assert.ThrowsAsync<NotFoundException>(() =>
                _handler.Handle(new GetCompanyByIdQuery(Guid.NewGuid()), CancellationToken.None));

            _mapperMock.Verify(m => m.Map<CompanyDto>(It.IsAny<CompanyEntity>()), Times.Never);
        }
    }
}
