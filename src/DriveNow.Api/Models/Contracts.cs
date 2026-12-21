using System.ComponentModel.DataAnnotations;

namespace DriveNow.Api.Models;

// What the API accepts and returns. Kept apart from the entities so clients can
// never set fields they shouldn't, and so password hashes can't leak out.
// Invalid requests are rejected with 400 before the controller runs.

public class CarRequest
{
    [Required(ErrorMessage = "Registration number is required.")]
    [StringLength(20, MinimumLength = 5, ErrorMessage = "Registration number must be between 5 and 20 characters.")]
    public string RegistrationNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Make is required.")]
    [StringLength(50, ErrorMessage = "Make cannot exceed 50 characters.")]
    public string Make { get; set; } = string.Empty;

    [Required(ErrorMessage = "Model is required.")]
    [StringLength(50, ErrorMessage = "Model cannot exceed 50 characters.")]
    public string Model { get; set; } = string.Empty;

    [Range(1990, 2035, ErrorMessage = "Year must be between 1990 and 2035.")]
    public int Year { get; set; }

    [Range(typeof(decimal), "1", "1000", ErrorMessage = "Daily rate must be between 1 and 1000.")]
    public decimal DailyRate { get; set; }

    [Required(ErrorMessage = "Fuel type is required.")]
    [StringLength(20, ErrorMessage = "Fuel type cannot exceed 20 characters.")]
    public string FuelType { get; set; } = string.Empty;

    public bool Available { get; set; } = true;
}

// IsBooked: the car has a booking in progress right now.
public record CarResponse(int Id, string RegistrationNumber, string Make, string Model, int Year,
    decimal DailyRate, string FuelType, bool Available, bool IsBooked);

public class BookingRequest : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Please select a car.")]
    public int CarId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a pickup location.")]
    public int LocationId { get; set; }

    [Required(ErrorMessage = "Customer name is required.")]
    [StringLength(100, ErrorMessage = "Customer name cannot exceed 100 characters.")]
    public string CustomerName { get; set; } = string.Empty;

    public DateTime PickupDate { get; set; }
    public DateTime ReturnDate { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (PickupDate < DateTime.Today)
            yield return new ValidationResult("Start date cannot be in the past.", [nameof(PickupDate)]);

        if (ReturnDate <= PickupDate)
            yield return new ValidationResult("End date must be after the start date.", [nameof(ReturnDate)]);
    }
}

public record BookingResponse(int Id, int CarId, int LocationId, string CustomerName,
    DateTime PickupDate, DateTime ReturnDate);

public class LoginRequest
{
    [Required, StringLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Password { get; set; } = string.Empty;
}

public record LoginResponse(string Token, string Username, string DisplayName, string Role);
