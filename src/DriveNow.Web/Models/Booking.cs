using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DriveNow.Models;

public class Booking : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a car.")]
    public int CarId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a pickup location.")]
    public int LocationId { get; set; }

    [Required(ErrorMessage = "Customer name is required.")]
    [StringLength(100, ErrorMessage = "Customer name cannot exceed 100 characters.")]
    public string CustomerName { get; set; } = string.Empty;

    // The API names these pickupDate / returnDate.
    [JsonPropertyName("pickupDate")]
    public DateTime StartDate { get; set; } = DateTime.Today.AddDays(1);

    [JsonPropertyName("returnDate")]
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(2);

    // Active = not finished yet (upcoming or in progress). Blocks deleting the car.
    [JsonIgnore]
    public bool IsActive => EndDate > DateTime.Now;

    // In progress right now. Makes the car unavailable for the booking period.
    [JsonIgnore]
    public bool IsOngoing => StartDate <= DateTime.Now && DateTime.Now < EndDate;

    [JsonIgnore]
    public int Days => Math.Max(1, (int)Math.Ceiling((EndDate - StartDate).TotalDays));

    // Two date ranges overlap when each one starts before the other ends.
    public bool Overlaps(DateTime start, DateTime end) => StartDate < end && start < EndDate;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate < DateTime.Today)
            yield return new ValidationResult("Start date cannot be in the past.", [nameof(StartDate)]);

        if (EndDate <= StartDate)
            yield return new ValidationResult("End date must be after the start date.", [nameof(EndDate)]);
    }
}
