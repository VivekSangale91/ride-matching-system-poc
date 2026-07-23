using FluentValidation;
using MediatR;
using RideMatching.Application.Common.Interfaces;
using RideMatching.Application.DTOs;
using RideMatching.Domain.Entities;
using RideMatching.Domain.Enums;
using RideMatching.Domain.Exceptions;
using RideMatching.Domain.ValueObjects;

namespace RideMatching.Application.Features.Drivers;

#region Commands & Queries

public record RegisterDriverCommand(string Name, string Phone, string VehicleDetails) : IRequest<DriverDto>;

public record UpdateDriverStatusCommand(Guid DriverId, DriverStatus Status) : IRequest<DriverDto>;

public record UpdateDriverLocationCommand(Guid DriverId, double Latitude, double Longitude) : IRequest<DriverDto>;

public record GetNearbyDriversQuery(double Latitude, double Longitude, double RadiusKm = 5.0) : IRequest<IReadOnlyList<DriverDto>>;

public record GetDriverByIdQuery(Guid DriverId) : IRequest<DriverDto>;

#endregion

#region Validators

public class RegisterDriverCommandValidator : AbstractValidator<RegisterDriverCommand>
{
    public RegisterDriverCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Phone)
            .NotEmpty()
            .MaximumLength(20)
            .Matches(@"^\+?[1-9]\d{1,14}$|^[0-9\-\+\s\(\)]{7,20}$")
            .WithMessage("Phone number must be valid format.");
        RuleFor(x => x.VehicleDetails).NotEmpty().MaximumLength(200);
    }
}

public class UpdateDriverStatusCommandValidator : AbstractValidator<UpdateDriverStatusCommand>
{
    public UpdateDriverStatusCommandValidator()
    {
        RuleFor(x => x.DriverId).NotEmpty();
        RuleFor(x => x.Status).IsInEnum();
    }
}

public class UpdateDriverLocationCommandValidator : AbstractValidator<UpdateDriverLocationCommand>
{
    public UpdateDriverLocationCommandValidator()
    {
        RuleFor(x => x.DriverId).NotEmpty();
        RuleFor(x => x.Latitude).InclusiveBetween(-90.0, 90.0);
        RuleFor(x => x.Longitude).InclusiveBetween(-180.0, 180.0);
    }
}

public class GetNearbyDriversQueryValidator : AbstractValidator<GetNearbyDriversQuery>
{
    public GetNearbyDriversQueryValidator()
    {
        RuleFor(x => x.Latitude).InclusiveBetween(-90.0, 90.0);
        RuleFor(x => x.Longitude).InclusiveBetween(-180.0, 180.0);
        RuleFor(x => x.RadiusKm).GreaterThan(0.0).LessThanOrEqualTo(100.0);
    }
}

public class GetDriverByIdQueryValidator : AbstractValidator<GetDriverByIdQuery>
{
    public GetDriverByIdQueryValidator()
    {
        RuleFor(x => x.DriverId).NotEmpty();
    }
}

#endregion

#region Handlers

public class DriverCommandHandler :
    IRequestHandler<RegisterDriverCommand, DriverDto>,
    IRequestHandler<UpdateDriverStatusCommand, DriverDto>,
    IRequestHandler<UpdateDriverLocationCommand, DriverDto>,
    IRequestHandler<GetNearbyDriversQuery, IReadOnlyList<DriverDto>>,
    IRequestHandler<GetDriverByIdQuery, DriverDto>
{
    private readonly IDriverRepository _driverRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISpatialIndexService _spatialIndex;

    public DriverCommandHandler(IDriverRepository driverRepository, IUnitOfWork unitOfWork, ISpatialIndexService spatialIndex)
    {
        _driverRepository = driverRepository;
        _unitOfWork = unitOfWork;
        _spatialIndex = spatialIndex;
    }

    public async Task<DriverDto> Handle(RegisterDriverCommand request, CancellationToken cancellationToken)
    {
        var driver = new Driver(Guid.NewGuid(), request.Name, request.Phone, request.VehicleDetails);
        await _driverRepository.AddDriverAsync(driver, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(driver);
    }

    public async Task<DriverDto> Handle(UpdateDriverStatusCommand request, CancellationToken cancellationToken)
    {
        var driver = await _driverRepository.GetDriverByIdAsync(request.DriverId, cancellationToken)
            ?? throw new KeyNotFoundException($"Driver with ID '{request.DriverId}' was not found.");

        driver.SetStatus(request.Status);
        await _driverRepository.UpdateDriverAsync(driver, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (request.Status == DriverStatus.Offline)
        {
            _spatialIndex.RemoveDriver(driver.Id);
        }
        else if (driver.CurrentLocation != null && request.Status == DriverStatus.Online)
        {
            _spatialIndex.UpdateDriverLocation(driver.Id, driver.CurrentLocation.Latitude, driver.CurrentLocation.Longitude);
        }

        return MapToDto(driver);
    }

    public async Task<DriverDto> Handle(UpdateDriverLocationCommand request, CancellationToken cancellationToken)
    {
        var driver = await _driverRepository.GetDriverByIdAsync(request.DriverId, cancellationToken)
            ?? throw new KeyNotFoundException($"Driver with ID '{request.DriverId}' was not found.");

        var location = new Location(request.Latitude, request.Longitude);
        driver.UpdateLocation(location);

        await _driverRepository.UpdateDriverAsync(driver, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (driver.Status == DriverStatus.Online)
        {
            _spatialIndex.UpdateDriverLocation(driver.Id, location.Latitude, location.Longitude);
        }

        return MapToDto(driver);
    }

    public async Task<IReadOnlyList<DriverDto>> Handle(GetNearbyDriversQuery request, CancellationToken cancellationToken)
    {
        var nearby = _spatialIndex.FindNearbyDrivers(request.Latitude, request.Longitude, request.RadiusKm);
        if (nearby.Count == 0)
        {
            return Array.Empty<DriverDto>();
        }

        var driverIds = nearby.Select(n => n.DriverId).ToList();
        var drivers = await _driverRepository.GetDriversByIdsAsync(driverIds, cancellationToken);
        var driverMap = drivers.ToDictionary(d => d.Id);

        var result = nearby
            .Where(n => driverMap.ContainsKey(n.DriverId))
            .Select(n => MapToDto(driverMap[n.DriverId]))
            .ToList();

        return result.AsReadOnly();
    }

    public async Task<DriverDto> Handle(GetDriverByIdQuery request, CancellationToken cancellationToken)
    {
        var driver = await _driverRepository.GetDriverByIdAsync(request.DriverId, cancellationToken)
            ?? throw new KeyNotFoundException($"Driver with ID '{request.DriverId}' was not found.");
        return MapToDto(driver);
    }

    private static DriverDto MapToDto(Driver driver) => new(
        driver.Id,
        driver.Name,
        driver.Phone,
        driver.VehicleDetails,
        driver.Status,
        driver.CurrentLocation == null ? null : new LocationDto(driver.CurrentLocation.Latitude, driver.CurrentLocation.Longitude),
        driver.Rating
    );
}

#endregion
