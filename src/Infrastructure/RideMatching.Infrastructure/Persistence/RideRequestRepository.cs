using Microsoft.EntityFrameworkCore;
using RideMatching.Application.Common.Interfaces;
using RideMatching.Domain.Entities;
using RideMatching.Domain.Enums;

namespace RideMatching.Infrastructure.Persistence;

public class RideRequestRepository : IRideRequestRepository
{
    private readonly ApplicationDbContext _context;

    public RideRequestRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<RideRequest?> GetRideByIdAsync(Guid rideId, CancellationToken cancellationToken = default)
    {
        return await _context.RideRequests.FirstOrDefaultAsync(r => r.Id == rideId, cancellationToken);
    }

    public async Task AddRideAsync(RideRequest ride, CancellationToken cancellationToken = default)
    {
        await _context.RideRequests.AddAsync(ride, cancellationToken);
    }

    public Task UpdateRideAsync(RideRequest ride, CancellationToken cancellationToken = default)
    {
        if (_context.Entry(ride).State == EntityState.Detached)
        {
            _context.RideRequests.Update(ride);
        }
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<RideRequest>> GetPendingRidesAsync(int page = 1, int pageSize = 50, CancellationToken cancellationToken = default)
    {
        int validPage = Math.Max(1, page);
        int validPageSize = Math.Clamp(pageSize, 1, 100);

        var rides = await _context.RideRequests
            .AsNoTracking()
            .Where(r => r.Status == RideStatus.Requested)
            .OrderBy(r => r.RequestedAtUtc)
            .Skip((validPage - 1) * validPageSize)
            .Take(validPageSize)
            .ToListAsync(cancellationToken);

        return rides.AsReadOnly();
    }
}
