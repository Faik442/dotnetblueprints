using System;
using System.Threading;
using System.Threading.Tasks;
using DotnetBlueprints.Auth.Application.Features.Company.Commands.CreateCompany;
using DotnetBlueprints.Auth.Application.Interfaces;
using DotnetBlueprints.Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace DotnetBlueprints.Auth.Application.Tests.Features.Company.Commands
{
    public class CreateCompanyCommandHandlerTests
    {
        [Fact]
        public async Task Handle_ValidRequest_AddsCompanyAndReturnsId()
        {
            // Arrange  
            const string companyName = "Test Company";

            var companiesDbSetMock = new Mock<DbSet<DotnetBlueprints.Auth.Domain.Entities.Company>>();
            DotnetBlueprints.Auth.Domain.Entities.Company? addedCompany = null;

            // DbSet.Add yakaladığımız yer  
            companiesDbSetMock
                .Setup(s => s.Add(It.IsAny<DotnetBlueprints.Auth.Domain.Entities.Company>()))
                .Callback<DotnetBlueprints.Auth.Domain.Entities.Company>(c => addedCompany = c);

            var dbContextMock = new Mock<IAuthDbContext>();

            dbContextMock
                .SetupGet(c => c.Companies)
                .Returns(companiesDbSetMock.Object);

            dbContextMock
                .Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var handler = new CreateCompanyCommandHandler(dbContextMock.Object);
            var command = new CreateCompanyCommand(companyName);

            // Act  
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert  
            // DbSet.Add çağrılmış mı?  
            dbContextMock.Verify(
                c => c.Companies.Add(It.IsAny<DotnetBlueprints.Auth.Domain.Entities.Company>()),
                Times.Once);

            // SaveChangesAsync çağrılmış mı?  
            dbContextMock.Verify(
                c => c.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Once);

            // Dönüş Id boş olmamalı  
            Assert.NotEqual(Guid.Empty, result);

            // Eklenen entity doğru mu?  
            Assert.NotNull(addedCompany);
            Assert.Equal(companyName, addedCompany!.Name);
            Assert.Equal(result, addedCompany.Id);
        }
    }
}
