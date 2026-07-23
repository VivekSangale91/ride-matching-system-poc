using Microsoft.EntityFrameworkCore;
using RideMatching.Application.Common.Interfaces;
using RideMatching.Domain.Entities;

namespace RideMatching.Infrastructure.Persistence;

public class RiderRepository : IRiderRepository
{
    private readonly ApplicationDbContext _context;

    public RiderRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Rider?> GetRiderByIdAsync(Guid riderId, CancellationToken cancellationToken = default)
    {
        return await _context.Riders.FirstOrDefaultAsync(r => r.Id == riderId, cancellationToken);
    }

    public async Task AddRiderAsync(Rider rider, CancellationToken cancellationToken = default)
    {
        await _context.Riders.AddAsync(rider, cancellationToken);
    }

    public Task UpdateRiderAsync(Rider rider, CancellationToken cancellationToken = default)
    {
        if (_context.Entry(rider).State == EntityState.Detached)
        {
            _context.Riders.Update(rider);
        }
        return Task.CompletedTask;
    }
}
