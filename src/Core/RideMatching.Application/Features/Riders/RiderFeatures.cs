using FluentValidation;
using MediatR;
using RideMatching.Application.Common.Interfaces;
using RideMatching.Application.DTOs;
using RideMatching.Domain.Entities;

namespace RideMatching.Application.Features.Riders;

#region Commands & Queries

public record RegisterRiderCommand(string Name, string Phone, string Email) : IRequest<RiderDto>;

public record GetRiderByIdQuery(Guid RiderId) : IRequest<RiderDto>;

#endregion

#region Validators

public class RegisterRiderCommandValidator : AbstractValidator<RegisterRiderCommand>
{
    public RegisterRiderCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Phone)
            .NotEmpty()
            .MaximumLength(20)
            .Matches(@"^\+?[1-9]\d{1,14}$|^[0-9\-\+\s\(\)]{7,20}$")
            .WithMessage("Phone number must be valid format.");
        RuleFor(x => x.Email)
            .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email))
            .MaximumLength(100);
    }
}

public class GetRiderByIdQueryValidator : AbstractValidator<GetRiderByIdQuery>
{
    public GetRiderByIdQueryValidator()
    {
        RuleFor(x => x.RiderId).NotEmpty();
    }
}

#endregion

#region Handlers

public class RiderCommandHandler :
    IRequestHandler<RegisterRiderCommand, RiderDto>,
    IRequestHandler<GetRiderByIdQuery, RiderDto>
{
    private readonly IRiderRepository _riderRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RiderCommandHandler(IRiderRepository riderRepository, IUnitOfWork unitOfWork)
    {
        _riderRepository = riderRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<RiderDto> Handle(RegisterRiderCommand request, CancellationToken cancellationToken)
    {
        var rider = new Rider(Guid.NewGuid(), request.Name, request.Phone, request.Email);
        await _riderRepository.AddRiderAsync(rider, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(rider);
    }

    public async Task<RiderDto> Handle(GetRiderByIdQuery request, CancellationToken cancellationToken)
    {
        var rider = await _riderRepository.GetRiderByIdAsync(request.RiderId, cancellationToken)
            ?? throw new KeyNotFoundException($"Rider with ID '{request.RiderId}' was not found.");
        return MapToDto(rider);
    }

    private static RiderDto MapToDto(Rider rider) => new(
        rider.Id,
        rider.Name,
        rider.Phone,
        rider.Email,
        rider.Rating
    );
}

#endregion
