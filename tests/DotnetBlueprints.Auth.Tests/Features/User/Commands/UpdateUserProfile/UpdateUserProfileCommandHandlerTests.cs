using DotnetBlueprints.Auth.Application.Interfaces;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.UpdateUserProfile;

public sealed record UpdateUserProfileCommandHandlerTests(Guid UserId, string Email, string? DisplayName) : IRequest;

public sealed class UpdateUserProfileCommandHandler : IRequestHandler<UpdateUserProfileCommandHandlerTests>
{
    private readonly IAuthDbContext _db;
    public UpdateUserProfileCommandHandler(IAuthDbContext db) => _db = db;

    public async Task Handle(UpdateUserProfileCommandHandlerTests req, CancellationToken ct)
    {
        var emailInUse = await _db.Users
            .AnyAsync(u => !u.IsDeleted && u.Email == req.Email && u.Id != req.UserId, ct);
        if (emailInUse)
            throw new InvalidOperationException("Email is already in use.");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == req.UserId, ct)
                   ?? throw new KeyNotFoundException("User not found.");

        if (!string.Equals(user.Email, req.Email, StringComparison.OrdinalIgnoreCase))
            user.ChangeEmail(req.Email);

        if (req.DisplayName is not null && !string.Equals(user.DisplayName, req.DisplayName, StringComparison.Ordinal))
            user.ChangeDisplayName(req.DisplayName);

        await _db.SaveChangesAsync(ct);
    }
}

