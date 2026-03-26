using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using ServerManager.Application.DTOs;
using ServerManager.Application.Services;
using ServerManager.Domain.Entities;
using ServerManager.Domain.Enums;
using ServerManager.Infrastructure.Repositories;
using Xunit;

namespace ServerPool.Tests.Unit.Services;

public class ServerServiceTests
{
    private readonly Mock<IServerRepository> _repositoryMock;
    private readonly Mock<ILogger<ServerService>> _loggerMock;
    private readonly ServerService _service;

    public ServerServiceTests()
    {
        _repositoryMock = new Mock<IServerRepository>();
        _loggerMock = new Mock<ILogger<ServerService>>();
        _service = new ServerService(_repositoryMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task AddServerAsync_ShouldAddServerAndReturnResponse()
    {
        // Arrange
        var request = new CreateServerRequest
        {
            Name = "Test Server",
            OS = "Ubuntu 22.04",
            MemoryGb = 16,
            DiskGb = 500,
            CpuCores = 8
        };

        // Act
        var result = await _service.AddServerAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be(request.Name);
        result.OS.Should().Be(request.OS);
        result.MemoryGb.Should().Be(request.MemoryGb);
        result.Status.Should().Be(ServerStatus.Available);

        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Server>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SearchAvailableServersAsync_WithFilters_ShouldReturnFilteredServers()
    {
        // Arrange
        var expectedServers = new List<Server>
        {
            new Server
            {
                Id = Guid.NewGuid(),
                Name = "Server1",
                OS = "Ubuntu",
                MemoryGb = 16,
                DiskGb = 500,
                CpuCores = 8,
                Status = ServerStatus.Available
            }
        };

        var request = new SearchServersRequest
        {
            OS = "Ubuntu",
            MinMemoryGb = 8,
            MinDiskGb = 100,
            MinCpuCores = 4
        };

        _repositoryMock.Setup(r => r.FindAvailableAsync(
                request.OS,
                request.MinMemoryGb,
                request.MinDiskGb,
                request.MinCpuCores,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedServers);

        // Act
        var result = await _service.SearchAvailableServersAsync(request);

        // Assert
        result.Should().HaveCount(1);
        result[0].OS.Should().Be("Ubuntu");
    }

    [Fact]
    public async Task RentServerAsync_WhenServerAvailable_ShouldRentSuccessfully()
    {
        // Arrange
        var serverId = Guid.NewGuid();
        var server = new Server
        {
            Id = serverId,
            Name = "Test Server",
            OS = "Ubuntu",
            MemoryGb = 16,
            Status = ServerStatus.Available,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _repositoryMock.Setup(r => r.GetByIdWithLockAsync(serverId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(server);

        _repositoryMock.Setup(r => r.UpdateAsync(It.IsAny<Server>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.RentServerAsync(serverId);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be(ServerStatus.Rented);
        result.RentedUntil.Should().NotBeNull();
        result.RentedUntil.Value.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(20), TimeSpan.FromSeconds(1));

        _repositoryMock.Verify(r => r.UpdateAsync(It.Is<Server>(s => s.Status == ServerStatus.Rented),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RentServerAsync_WhenServerAlreadyRented_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var serverId = Guid.NewGuid();
        var server = new Server
        {
            Id = serverId,
            Status = ServerStatus.Rented,
            RentedUntil = DateTime.UtcNow.AddMinutes(10)
        };

        _repositoryMock.Setup(r => r.GetByIdWithLockAsync(serverId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(server);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.RentServerAsync(serverId));

        _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Server>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RentServerAsync_WhenServerStarting_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var serverId = Guid.NewGuid();
        var server = new Server
        {
            Id = serverId,
            Status = ServerStatus.Starting,
            StartedAt = DateTime.UtcNow.AddMinutes(-2) // Started 2 minutes ago
        };

        _repositoryMock.Setup(r => r.GetByIdWithLockAsync(serverId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(server);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.RentServerAsync(serverId));
        exception.Message.Should().Contain("starting");

        _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Server>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RentServerAsync_WhenServerNotFound_ShouldReturnNull()
    {
        // Arrange
        var serverId = Guid.NewGuid();

        _repositoryMock.Setup(r => r.GetByIdWithLockAsync(serverId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Server?)null);

        // Act
        var result = await _service.RentServerAsync(serverId);

        // Assert
        result.Should().BeNull();
        _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Server>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReleaseServerAsync_WhenServerRented_ShouldReleaseSuccessfully()
    {
        // Arrange
        var serverId = Guid.NewGuid();
        var server = new Server
        {
            Id = serverId,
            Status = ServerStatus.Rented,
            RentedUntil = DateTime.UtcNow.AddMinutes(5),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _repositoryMock.Setup(r => r.GetByIdAsync(serverId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(server);

        _repositoryMock.Setup(r => r.UpdateAsync(It.IsAny<Server>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _service.ReleaseServerAsync(serverId);

        // Assert
        _repositoryMock.Verify(r => r.UpdateAsync(It.Is<Server>(s =>
            s.Status == ServerStatus.Available && s.RentedUntil == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReleaseServerAsync_WhenServerNotRented_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var serverId = Guid.NewGuid();
        var server = new Server
        {
            Id = serverId,
            Status = ServerStatus.Available
        };

        _repositoryMock.Setup(r => r.GetByIdAsync(serverId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(server);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.ReleaseServerAsync(serverId));

        _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Server>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetServerStatusAsync_WhenServerStarting_ShouldReturnNotReadyWithReadyAt()
    {
        // Arrange
        var serverId = Guid.NewGuid();
        var startedAt = DateTime.UtcNow.AddMinutes(-2); // Started 2 minutes ago
        var server = new Server
        {
            Id = serverId,
            Status = ServerStatus.Starting,
            StartedAt = startedAt
        };

        _repositoryMock.Setup(r => r.GetByIdAsync(serverId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(server);

        // Act
        var result = await _service.GetServerStatusAsync(serverId);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be(ServerStatus.Starting);
        result.IsReady.Should().BeFalse();
        result.ReadyAt.Should().NotBeNull();
        result.Message.Should().Contain("starting");
    }

    [Fact]
    public async Task GetServerStatusAsync_WhenServerAvailable_ShouldReturnReady()
    {
        // Arrange
        var serverId = Guid.NewGuid();
        var server = new Server
        {
            Id = serverId,
            Status = ServerStatus.Available
        };

        _repositoryMock.Setup(r => r.GetByIdAsync(serverId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(server);

        // Act
        var result = await _service.GetServerStatusAsync(serverId);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be(ServerStatus.Available);
        result.IsReady.Should().BeTrue();
        result.Message.Should().Contain("available");
    }

    [Fact]
    public async Task GetServerStatusAsync_WhenServerRented_ShouldReturnRentedStatus()
    {
        // Arrange
        var serverId = Guid.NewGuid();
        var rentedUntil = DateTime.UtcNow.AddMinutes(15);
        var server = new Server
        {
            Id = serverId,
            Status = ServerStatus.Rented,
            RentedUntil = rentedUntil
        };

        _repositoryMock.Setup(r => r.GetByIdAsync(serverId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(server);

        // Act
        var result = await _service.GetServerStatusAsync(serverId);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be(ServerStatus.Rented);
        result.IsReady.Should().BeTrue(); // Rented servers are considered "ready" (already given to user)
        result.Message.Should().Contain("rented");
    }

    [Fact]
    public async Task GetServerStatusAsync_WhenServerNotFound_ShouldReturnNull()
    {
        // Arrange
        var serverId = Guid.NewGuid();

        _repositoryMock.Setup(r => r.GetByIdAsync(serverId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Server?)null);

        // Act
        var result = await _service.GetServerStatusAsync(serverId);

        // Assert
        result.Should().BeNull();
    }
}