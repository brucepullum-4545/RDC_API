using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using RDC_API.Application.Health;

namespace RDC_API.Tests.Health;

[TestFixture]
public sealed class HealthServiceTests
{
    [Test]
    public async Task GetStatusAsync_RepositorySucceeds_ReturnsHealthyDto()
    {
        var repository = new Mock<IHealthRepository>(MockBehavior.Strict);
        repository
            .Setup(r => r.VerifyConnectivityAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = new HealthService(repository.Object, NullLogger<HealthService>.Instance);

        var result = await sut.GetStatusAsync(CancellationToken.None);

        result.IsHealthy.Should().BeTrue();
        result.ServiceName.Should().Be("RDC_API");
        result.CheckedAtUtc.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(2));
        repository.Verify(r => r.VerifyConnectivityAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
