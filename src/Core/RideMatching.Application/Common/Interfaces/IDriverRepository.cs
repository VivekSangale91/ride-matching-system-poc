using RideMatching.Domain.Entities;

namespace RideMatching.Application.Common.Interfaces;

public interface IDriverRepository
{
    Task<Driver?> GetDriverByIdAsync(Guid driverId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Driver>> GetDriversByIdsAsync(IEnumerable<Guid> driverIds, CancellationToken cancellationToken = default);
    Task AddDriverAsync(Driver driver, CancellationToken cancellationToken = default);
    Task UpdateDriverAsync(Driver driver, CancellationToken cancellationToken = default);
}
