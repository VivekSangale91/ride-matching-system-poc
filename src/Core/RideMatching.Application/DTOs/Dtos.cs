using RideMatching.Domain.Enums;

namespace RideMatching.Application.DTOs;

public record LocationDto(double Latitude, double Longitude);

public record DriverDto(
    Guid Id,
    string Name,
    string Phone,
    string VehicleDetails,
    DriverStatus Status,
    LocationDto? CurrentLocation,
    double Rating
);

public record RiderDto(
    Guid Id,
    string Name,
    string Phone,
    string Email,
    double Rating
);

public record RideRequestDto(
    Guid Id,
    Guid RiderId,
    Guid? DriverId,
    LocationDto PickupLocation,
    LocationDto DropoffLocation,
    RideStatus Status,
    decimal EstimatedFare,
    decimal? ActualFare,
    string? CancellationReason,
    DateTime RequestedAtUtc,
    DateTime? MatchedAtUtc,
    DateTime? AcceptedAtUtc,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc
);

public record AcceptRideRequestDto(Guid DriverId);

public record CompleteRideRequestDto(Guid DriverId, decimal? FinalFare = null);

public record CancelRideRequestDto(string Reason);
