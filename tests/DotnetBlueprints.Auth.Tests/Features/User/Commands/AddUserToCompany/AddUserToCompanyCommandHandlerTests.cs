using DotnetBlueprints.Auth.Application.Features.User.Commands.AddUserToCompany;
using DotnetBlueprints.Auth.Application.Interfaces;
using DotnetBlueprints.Auth.Infrastructure.Persistence;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.AddUserToCompany;

public class AddUserToCompanyCommandHandlerTests
{
    private readonly AuthDbContext _context;
    private readonly Mock<IPasswordHasher> _hasherMock;
    private readonly AddUserToCompanyCommandHandler _handler;

    public AddUserToCompanyCommandHandlerTests()
    {
        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new AuthDbContext(options);

        _hasherMock = new Mock<IPasswordHasher>();

        _handler = new AddUserToCompanyCommandHandler(_context, _hasherMock.Object);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_Company_Not_Found()
    {
        // Arrange
        var companyId = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        var command = new AddUserToCompanyCommand(
            CompanyId: companyId,
            Email: "test@example.com",
            DisplayName: "Test User",
            Password: "P@ssw0rd!",
            RoleIds: new[] { roleId }
        );

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(act);
    }

    [Fact]
    public async Task Handle_Should_Create_User_And_Return_Id_When_Company_And_Roles_Exist()
    {
        // Arrange
        var companyId = Guid.NewGuid();
        var roleId1 = Guid.NewGuid();
        var roleId2 = Guid.NewGuid();

        // Şirketi ekle
        var company = CreateCompany(companyId);
        _context.Companies.Add(company);

        // Roller ekle
        var role1 = CreateRole(roleId1);
        var role2 = CreateRole(roleId2);
        _context.Roles.AddRange(role1, role2);

        await _context.SaveChangesAsync();

        var email = "user@example.com";
        var displayName = "Test User";
        var password = "Secret123!";
        var hashed = "HASHED_" + password;

        _hasherMock
            .Setup(h => h.Hash(password))
            .Returns(hashed);

        var command = new AddUserToCompanyCommand(
            CompanyId: companyId,
            Email: email,
            DisplayName: displayName,
            Password: password,
            RoleIds: new[] { roleId1, roleId2 }
        );

        // Act
        var userId = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, userId);

        // User gerçekten DB'ye yazılmış mı?
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        Assert.NotNull(user);
        Assert.Equal(email, user!.Email);
        Assert.Equal(displayName, user.DisplayName);
        // Şifre property’si erişilebilir ise:
        // Assert.Equal(hashed, user.PasswordHash);

        _hasherMock.Verify(h => h.Hash(password), Times.Once);

        var userCount = await _context.Users.CountAsync();
        Assert.Equal(1, userCount);
    }

    // --- Helper'lar ---

    private static DotnetBlueprints.Auth.Domain.Entities.Company CreateCompany(Guid id)
    {
        var type = typeof(DotnetBlueprints.Auth.Domain.Entities.Company);
        var company = (DotnetBlueprints.Auth.Domain.Entities.Company)Activator.CreateInstance(type, nonPublic: true)!;

        var idProp = type.GetProperty("Id");
        idProp?.SetValue(company, id);

        return company;
    }

    private static DotnetBlueprints.Auth.Domain.Entities.Role CreateRole(Guid id)
    {
        var type = typeof(DotnetBlueprints.Auth.Domain.Entities.Role);
        var role = (DotnetBlueprints.Auth.Domain.Entities.Role)Activator.CreateInstance(type, nonPublic: true)!;

        var idProp = type.GetProperty("Id");
        idProp?.SetValue(role, id);

        return role;
    }
}