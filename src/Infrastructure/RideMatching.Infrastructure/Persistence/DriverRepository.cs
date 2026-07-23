using Microsoft.EntityFrameworkCore;
using RideMatching.Application.Common.Interfaces;
using RideMatching.Domain.Entities;

namespace RideMatching.Infrastructure.Persistence;

public class DriverRepository : IDriverRepository
{
    private readonly ApplicationDbContext _context;

    public DriverRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Driver?> GetDriverByIdAsync(Guid driverId, CancellationToken cancellationToken = default)
    {
        return await _context.Drivers.FirstOrDefaultAsync(d => d.Id == driverId, cancellationToken);
    }

    public async Task<IReadOnlyList<Driver>> GetDriversByIdsAsync(IEnumerable<Guid> driverIds, CancellationToken cancellationToken = default)
    {
        var idSet = driverIds.ToHashSet();
        if (idSet.Count == 0)
        {
            return Array.Empty<Driver>();
        }

        var drivers = await _context.Drivers
            .Where(d => idSet.Contains(d.Id))
            .ToListAsync(cancellationToken);

        return drivers.AsReadOnly();
    }

    public async Task AddDriverAsync(Driver driver, CancellationToken cancellationToken = default)
    {
        await _context.Drivers.AddAsync(driver, cancellationToken);
    }

    public Task UpdateDriverAsync(Driver driver, CancellationToken cancellationToken = default)
    {
        // EF Core Change Tracker automatically tracks entity mutations
        if (_context.Entry(driver).State == EntityState.Detached)
        {
            _context.Drivers.Update(driver);
        }
        return Task.CompletedTask;
    }
}
