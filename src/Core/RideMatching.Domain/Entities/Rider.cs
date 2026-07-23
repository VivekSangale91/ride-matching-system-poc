using RideMatching.Domain.Exceptions;

namespace RideMatching.Domain.Entities;

public class Rider
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public double Rating { get; private set; } = 5.0;
    public uint Version { get; private set; }

    private Rider() { } // EF Core

    public Rider(Guid id, string name, string phone, string email)
    {
        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Rider name is required.", nameof(name)) : name.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? throw new ArgumentException("Rider phone is required.", nameof(phone)) : phone.Trim();
        Email = ValidateEmail(email);
        Rating = 5.0;
    }

    public void UpdateProfile(string name, string phone, string email)
    {
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Rider name is required.", nameof(name)) : name.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? throw new ArgumentException("Rider phone is required.", nameof(phone)) : phone.Trim();
        Email = ValidateEmail(email);
    }

    public void UpdateRating(double newRating)
    {
        if (newRating < 1.0 || newRating > 5.0)
        {
            throw new ArgumentOutOfRangeException(nameof(newRating), "Rating must be between 1.0 and 5.0.");
        }

        Rating = Math.Round(newRating, 2);
    }

    private static string ValidateEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return string.Empty;
        }

        string trimmed = email.Trim();
        if (!trimmed.Contains('@') || !trimmed.Contains('.'))
        {
            throw new DomainException("Invalid email format.");
        }

        return trimmed;
    }
}
