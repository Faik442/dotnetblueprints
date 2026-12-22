using System;
using DotnetBlueprints.Auth.Domain.Entities;

namespace DotnetBlueprints.Auth.Tests;

/// <summary>
/// Builds valid domain entities through their public constructors so that
/// EF Core required-property checks pass in in-memory tests.
/// </summary>
internal static class TestData
{
    public static User User(Guid id, Guid? companyId = null, string? email = null, string displayName = "Test User")
    {
        var user = new User(
            companyId ?? Guid.NewGuid(),
            email ?? $"user-{id:N}@example.com",
            displayName,
            "hashed-password",
            Array.Empty<Role>());
        user.Id = id;
        return user;
    }

    public static Role Role(Guid id, string name = "Test Role")
    {
        var role = new Role(name, Array.Empty<Guid>());
        role.Id = id;
        return role;
    }

    public static Domain.Entities.Company Company(Guid id, string name = "Test Company")
    {
        var company = new Domain.Entities.Company(name);
        company.Id = id;
        return company;
    }
}
