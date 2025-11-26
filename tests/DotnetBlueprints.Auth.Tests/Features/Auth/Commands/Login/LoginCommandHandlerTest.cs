using DotnetBlueprints.Auth.Application.Features.Auth.Commands.Login;
using DotnetBlueprints.Auth.Application.Interfaces;
using DotnetBlueprints.Auth.Domain.Entities;
using FluentAssertions;
using MockQueryable.Moq;
using Moq;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.Login
{
    public class LoginCommandHandlerTest
    {
        private readonly Mock<IAuthDbContext> _dbMock;
        private readonly Mock<IPasswordHasher> _hasherMock;
        private readonly Mock<ITokenService> _tokensMock;
        private readonly LoginCommandHandler _handler;

        public LoginCommandHandlerTest()
        {
            _dbMock = new Mock<IAuthDbContext>();
            _hasherMock = new Mock<IPasswordHasher>();
            _tokensMock = new Mock<ITokenService>();

            _handler = new LoginCommandHandler(
                _dbMock.Object,
                _hasherMock.Object,
                _tokensMock.Object);
        }

        [Fact]
        public async Task Handle_ShouldReturnTokenPair_WhenCredentialsAreValid()
        {
            // Arrange
            var command = new LoginCommand("test@example.com", "password123");

            var user = User.Create(
                companyId: Guid.NewGuid(),
                email: command.Email,
                displayName: "Test User",
                passwordHash: "hashed_password",
                roles: Enumerable.Empty<DotnetBlueprints.Auth.Domain.Entities.Role>() // rol gerekmiyorsa boş koleksiyon
            );

            var tokenPair = new TokenPair("access_token", DateTime.Now.AddMinutes(30), "refresh_token");

            var users = new List<User> { user }
                .AsQueryable()
                .BuildMockDbSet();

            _dbMock.Setup(x => x.Users).Returns(users.Object);

            _hasherMock
                .Setup(x => x.Verify(user.PasswordHash, command.Password))
                .Returns(true);

            _tokensMock
                .Setup(x => x.IssueAccessAsync(user.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(tokenPair);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.AccessToken.Should().Be(tokenPair.AccessToken);
            result.RefreshToken.Should().Be(tokenPair.RefreshToken);
        }

        [Fact]
        public async Task Handle_ShouldThrowUnauthorizedAccessException_WhenUserNotFound()
        {
            // Arrange
            var command = new LoginCommand("wrong@example.com", "password123");

            var users = new List<User>()
                .AsQueryable()
                .BuildMockDbSet();

            _dbMock.Setup(x => x.Users).Returns(users.Object);

            // Act
            var act = async () => await _handler.Handle(command, CancellationToken.None);

            // Assert
            await act.Should()
                .ThrowAsync<UnauthorizedAccessException>()
                .WithMessage("Invalid credentials.");
        }

        [Fact]
        public async Task Handle_ShouldThrowUnauthorizedAccessException_WhenPasswordIsInvalid()
        {
            // Arrange
            var command = new LoginCommand("test@example.com", "wrong_password");

            var user = User.Create(
                companyId: Guid.NewGuid(),
                email: command.Email,
                displayName: "Test User",
                passwordHash: "hashed_password",
                roles: Enumerable.Empty<DotnetBlueprints.Auth.Domain.Entities.Role>()
            );

            var users = new List<User> { user }
                .AsQueryable()
                .BuildMockDbSet();

            _dbMock.Setup(x => x.Users).Returns(users.Object);

            _hasherMock
                .Setup(x => x.Verify(user.PasswordHash, command.Password))
                .Returns(false);

            // Act
            var act = async () => await _handler.Handle(command, CancellationToken.None);

            // Assert
            await act.Should()
                .ThrowAsync<UnauthorizedAccessException>()
                .WithMessage("Invalid credentials.");
        }
    }
}
