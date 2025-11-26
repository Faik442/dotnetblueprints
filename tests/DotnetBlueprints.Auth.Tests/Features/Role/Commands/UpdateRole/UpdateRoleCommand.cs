using DotnetBlueprints.Auth.Application.Features.Role.Commands.UpdateRole;
using DotnetBlueprints.Auth.Application.Interfaces;
using DotnetBlueprints.Auth.Infrastructure.Persistence;
using DotnetBlueprints.SharedKernel.Exceptions;
using DotnetBlueprints.SharedKernel.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.UpdateRole;

public class UpdateCompanyRoleCommandHandlerTests
{
    private readonly AuthDbContext _realContext;
    private readonly Mock<IAuthDbContext> _contextMock;
    private readonly Mock<IRolePermissionCache> _cacheMock;
    private readonly UpdateCompanyRoleCommandHandler _handler;

    public UpdateCompanyRoleCommandHandlerTests()
    {
        // Gerçek DbContext (InMemory)
        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _realContext = new AuthDbContext(options);

        // IAuthDbContext mock → gerçek context'e delege
        _contextMock = new Mock<IAuthDbContext>();

        _contextMock.SetupGet(c => c.Roles)
            .Returns(_realContext.Roles);

        _contextMock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken ct) => _realContext.SaveChangesAsync(ct));

        _cacheMock = new Mock<IRolePermissionCache>();

        _handler = new UpdateCompanyRoleCommandHandler(_contextMock.Object, _cacheMock.Object);
    }

    [Fact]
    public async Task Handle_Should_Throw_NotFound_When_Role_Does_Not_Exist()
    {
        // Arrange
        var command = new UpdateRoleCommand
        {
            RoleId = Guid.NewGuid(),
            Name = "New Name"
        };

        // DB’ye role eklemiyoruz

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);

        _contextMock.Verify(
            c => c.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_Rename_Role_And_SaveChanges()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var oldName = "Old name";
        var newName = "Updated name";

        var role = CreateRole(roleId, oldName);

        _realContext.Roles.Add(role);
        await _realContext.SaveChangesAsync();

        var command = new UpdateRoleCommand
        {
            RoleId = roleId,
            Name = newName
        };

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert

        Assert.Equal(newName, role.Name);

        _contextMock.Verify(
            c => c.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // --- helper ---

    private static Domain.Entities.Role CreateRole(Guid id, string name)
    {
        var roleType = typeof(Domain.Entities.Role);

        var role = (Domain.Entities.Role)Activator.CreateInstance(roleType, nonPublic: true)!;

        var idProp = roleType.GetProperty("Id");
        idProp?.SetValue(role, id);

        var nameProp = roleType.GetProperty("Name");
        nameProp?.SetValue(role, name);

        return role;
    }
}