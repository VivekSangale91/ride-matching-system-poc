using FluentValidation;
using MediatR;
using RideMatching.Application.Common.Interfaces;
using RideMatching.Application.DTOs;
using RideMatching.Domain.Entities;
using RideMatching.Domain.Exceptions;
using RideMatching.Domain.ValueObjects;

namespace RideMatching.Application.Features.Rides;

#region Commands & Queries

public record CreateRideRequestCommand(
    Guid RiderId,
    double PickupLatitude,
    double PickupLongitude,
    double DropoffLatitude,
    double DropoffLongitude
) : IRequest<RideRequestDto>;

public record AcceptRideCommand(Guid RideId, Guid DriverId) : IRequest<RideRequestDto>;

public record CompleteRideCommand(Guid RideId, Guid DriverId, decimal? FinalFare = null) : IRequest<RideRequestDto>;

public record CancelRideCommand(Guid RideId, string Reason) : IRequest<RideRequestDto>;

public record GetRideByIdQuery(Guid RideId) : IRequest<RideRequestDto>;

#endregion

#region Validators

public class CreateRideRequestCommandValidator : AbstractValidator<CreateRideRequestCommand>
{
    public CreateRideRequestCommandValidator()
    {
        RuleFor(x => x.RiderId).NotEmpty();
        RuleFor(x => x.PickupLatitude).InclusiveBetween(-90.0, 90.0);
        RuleFor(x => x.PickupLongitude).InclusiveBetween(-180.0, 180.0);
        RuleFor(x => x.DropoffLatitude).InclusiveBetween(-90.0, 90.0);
        RuleFor(x => x.DropoffLongitude).InclusiveBetween(-180.0, 180.0);
    }
}

public class AcceptRideCommandValidator : AbstractValidator<AcceptRideCommand>
{
    public AcceptRideCommandValidator()
    {
        RuleFor(x => x.RideId).NotEmpty();
        RuleFor(x => x.DriverId).NotEmpty();
    }
}

public class CompleteRideCommandValidator : AbstractValidator<CompleteRideCommand>
{
    public CompleteRideCommandValidator()
    {
        RuleFor(x => x.RideId).NotEmpty();
        RuleFor(x => x.DriverId).NotEmpty();
        RuleFor(x => x.FinalFare).GreaterThanOrEqualTo(0m).When(x => x.FinalFare.HasValue);
    }
}

public class CancelRideCommandValidator : AbstractValidator<CancelRideCommand>
{
    public CancelRideCommandValidator()
    {
        RuleFor(x => x.RideId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(250);
    }
}

public class GetRideByIdQueryValidator : AbstractValidator<GetRideByIdQuery>
{
    public GetRideByIdQueryValidator()
    {
        RuleFor(x => x.RideId).NotEmpty();
    }
}

#endregion

#region Handlers

public class RideCommandHandler :
    IRequestHandler<CreateRideRequestCommand, RideRequestDto>,
    IRequestHandler<AcceptRideCommand, RideRequestDto>,
    IRequestHandler<CompleteRideCommand, RideRequestDto>,
    IRequestHandler<CancelRideCommand, RideRequestDto>,
    IRequestHandler<GetRideByIdQuery, RideRequestDto>
{
    private readonly IRideRequestRepository _rideRepository;
    private readonly IDriverRepository _driverRepository;
    private readonly IRiderRepository _riderRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMatchingChannel _matchingChannel;
    private readonly IRideMatchingEngine _matchingEngine;
    private readonly ISpatialIndexService _spatialIndex;

    public RideCommandHandler(
        IRideRequestRepository rideRepository,
        IDriverRepository driverRepository,
        IRiderRepository riderRepository,
        IUnitOfWork unitOfWork,
        IMatchingChannel matchingChannel,
        IRideMatchingEngine matchingEngine,
        ISpatialIndexService spatialIndex)
    {
        _rideRepository = rideRepository;
        _driverRepository = driverRepository;
        _riderRepository = riderRepository;
        _unitOfWork = unitOfWork;
        _matchingChannel = matchingChannel;
        _matchingEngine = matchingEngine;
        _spatialIndex = spatialIndex;
    }

    public async Task<RideRequestDto> Handle(CreateRideRequestCommand request, CancellationToken cancellationToken)
    {
        var rider = await _riderRepository.GetRiderByIdAsync(request.RiderId, cancellationToken)
            ?? throw new KeyNotFoundException($"Rider with ID '{request.RiderId}' was not found.");

        var pickup = new Location(request.PickupLatitude, request.PickupLongitude);
        var dropoff = new Location(request.DropoffLatitude, request.DropoffLongitude);

        var ride = new RideRequest(rider.Id, pickup, dropoff);
        await _rideRepository.AddRideAsync(ride, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Attempt immediate inline match; if unavailable, queue for background worker retry
        bool matched = false;
        try
        {
            matched = await _matchingEngine.TryMatchRideAsync(ride.Id, cancellationToken);
        }
        catch
        {
            matched = false;
        }

        if (!matched)
        {
            await _matchingChannel.QueueRideForMatchingAsync(ride.Id, 1, cancellationToken);
        }

        var updatedRide = await _rideRepository.GetRideByIdAsync(ride.Id, cancellationToken) ?? ride;
        return MapToDto(updatedRide);
    }

    public async Task<RideRequestDto> Handle(AcceptRideCommand request, CancellationToken cancellationToken)
    {
        var ride = await _rideRepository.GetRideByIdAsync(request.RideId, cancellationToken)
            ?? throw new KeyNotFoundException($"Ride with ID '{request.RideId}' was not found.");

        var driver = await _driverRepository.GetDriverByIdAsync(request.DriverId, cancellationToken)
            ?? throw new KeyNotFoundException($"Driver with ID '{request.DriverId}' was not found.");

        ride.AcceptByDriver(driver.Id);
        driver.SetStatus(Domain.Enums.DriverStatus.OnTrip);
        _spatialIndex.RemoveDriver(driver.Id);

        await _rideRepository.UpdateRideAsync(ride, cancellationToken);
        await _driverRepository.UpdateDriverAsync(driver, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(ride);
    }

    public async Task<RideRequestDto> Handle(CompleteRideCommand request, CancellationToken cancellationToken)
    {
        var ride = await _rideRepository.GetRideByIdAsync(request.RideId, cancellationToken)
            ?? throw new KeyNotFoundException($"Ride with ID '{request.RideId}' was not found.");

        var driver = await _driverRepository.GetDriverByIdAsync(request.DriverId, cancellationToken)
            ?? throw new KeyNotFoundException($"Driver with ID '{request.DriverId}' was not found.");

        if (ride.DriverId != driver.Id)
        {
            throw new DomainException($"Driver '{driver.Id}' is not authorized to complete ride '{ride.Id}' assigned to driver '{ride.DriverId}'.");
        }

        ride.CompleteRide(request.FinalFare);
        driver.SetStatus(Domain.Enums.DriverStatus.Online);
        if (driver.CurrentLocation != null)
        {
            _spatialIndex.UpdateDriverLocation(driver.Id, driver.CurrentLocation.Latitude, driver.CurrentLocation.Longitude);
        }

        await _rideRepository.UpdateRideAsync(ride, cancellationToken);
        await _driverRepository.UpdateDriverAsync(driver, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(ride);
    }

    public async Task<RideRequestDto> Handle(CancelRideCommand request, CancellationToken cancellationToken)
    {
        var ride = await _rideRepository.GetRideByIdAsync(request.RideId, cancellationToken)
            ?? throw new KeyNotFoundException($"Ride with ID '{request.RideId}' was not found.");

        ride.Cancel(request.Reason);
        if (ride.DriverId.HasValue)
        {
            var driver = await _driverRepository.GetDriverByIdAsync(ride.DriverId.Value, cancellationToken);
            if (driver != null)
            {
                driver.SetStatus(Domain.Enums.DriverStatus.Online);
                if (driver.CurrentLocation != null)
                {
                    _spatialIndex.UpdateDriverLocation(driver.Id, driver.CurrentLocation.Latitude, driver.CurrentLocation.Longitude);
                }
                await _driverRepository.UpdateDriverAsync(driver, cancellationToken);
            }
        }

        await _rideRepository.UpdateRideAsync(ride, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(ride);
    }

    public async Task<RideRequestDto> Handle(GetRideByIdQuery request, CancellationToken cancellationToken)
    {
        var ride = await _rideRepository.GetRideByIdAsync(request.RideId, cancellationToken)
            ?? throw new KeyNotFoundException($"Ride with ID '{request.RideId}' was not found.");
        return MapToDto(ride);
    }

    private static RideRequestDto MapToDto(RideRequest ride) => new(
        ride.Id,
        ride.RiderId,
        ride.DriverId,
        new LocationDto(ride.PickupLocation.Latitude, ride.PickupLocation.Longitude),
        new LocationDto(ride.DropoffLocation.Latitude, ride.DropoffLocation.Longitude),
        ride.Status,
        ride.EstimatedFare,
        ride.ActualFare,
        ride.CancellationReason,
        ride.RequestedAtUtc,
        ride.MatchedAtUtc,
        ride.AcceptedAtUtc,
        ride.StartedAtUtc,
        ride.CompletedAtUtc
    );
}

#endregion
