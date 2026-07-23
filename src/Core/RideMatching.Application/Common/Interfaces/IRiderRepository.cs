using RideMatching.Domain.Entities;

namespace RideMatching.Application.Common.Interfaces;

public interface IRiderRepository
{
    Task<Rider?> GetRiderByIdAsync(Guid riderId, CancellationToken cancellationToken = default);
    Task AddRiderAsync(Rider rider, CancellationToken cancellationToken = default);
    Task UpdateRiderAsync(Rider rider, CancellationToken cancellationToken = default);
}
