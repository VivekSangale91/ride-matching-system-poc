using FluentAssertions;
using Moq;
using RideMatching.Application.Common.Interfaces;
using RideMatching.Application.Features.Riders;
using RideMatching.Domain.Entities;
using Xunit;

namespace RideMatching.UnitTests.ApplicationTests;

public class RiderCommandHandlerTests
{
    private readonly Mock<IRiderRepository> _riderRepoMock = new();
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly RiderCommandHandler _handler;

    public RiderCommandHandlerTests()
    {
        _handler = new RiderCommandHandler(_riderRepoMock.Object, _uowMock.Object);
    }

    [Fact]
    public async Task RegisterRider_ValidCommand_ShouldAddRiderAndSave()
    {
        var command = new RegisterRiderCommand("Bob Rider", "+19998887777", "bob@example.com");

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.Name.Should().Be("Bob Rider");
        result.Email.Should().Be("bob@example.com");

        _riderRepoMock.Verify(r => r.AddRiderAsync(It.IsAny<Rider>(), It.IsAny<CancellationToken>()), Times.Once);
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetRiderById_NotFound_ShouldThrowKeyNotFoundException()
    {
        var riderId = Guid.NewGuid();
        _riderRepoMock.Setup(r => r.GetRiderByIdAsync(riderId, It.IsAny<CancellationToken>())).ReturnsAsync((Rider?)null);

        var query = new GetRiderByIdQuery(riderId);
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }
}
