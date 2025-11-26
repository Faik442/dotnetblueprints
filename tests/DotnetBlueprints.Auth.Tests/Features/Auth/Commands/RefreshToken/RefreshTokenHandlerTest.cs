using DotnetBlueprints.Auth.Application.Features.Auth.Commands.RefreshToken;
using DotnetBlueprints.Auth.Application.Interfaces;
using FluentAssertions;
using Moq;
using Xunit;

namespace DotnetBlueprints.Auth.Tests.Features.Auth.Commands.RefreshToken;

public class RefreshTokenCommandHandlerTest
{
    private readonly Mock<ITokenService> _tokensMock;
    private readonly RefreshTokenCommandHandler _handler;

    public RefreshTokenCommandHandlerTest()
    {
        _tokensMock = new Mock<ITokenService>();
        _handler = new RefreshTokenCommandHandler(_tokensMock.Object);
    }

    [Fact]
    public async Task Handle_ShouldReturnTokenPair_WhenRefreshTokenIsValid()
    {
        // Arrange
        var command = new RefreshTokenCommand("valid_refresh_token");
        var tokenPair = new TokenPair("new_access_token", DateTime.Now.AddMinutes(30), "new_refresh_token");

        _tokensMock.Setup(x => x.RefreshAsync(command.RefreshToken, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(tokenPair);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.AccessToken.Should().Be(tokenPair.AccessToken);
        result.RefreshToken.Should().Be(tokenPair.RefreshToken);
        _tokensMock.Verify(x => x.RefreshAsync(command.RefreshToken, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldThrowException_WhenTokenServiceThrows()
    {
        // Arrange
        var command = new RefreshTokenCommand("invalid_refresh_token");
        var exception = new UnauthorizedAccessException("Invalid token");

        _tokensMock.Setup(x => x.RefreshAsync(command.RefreshToken, It.IsAny<CancellationToken>()))
                   .ThrowsAsync(exception);

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>().WithMessage("Invalid token");
    }
}
