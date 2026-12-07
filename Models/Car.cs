using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DriveNow.Models;

public class Car
{
    public int Id { get; set; }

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
    public int Year { get; set; } = DateTime.Today.Year;

    [Range(typeof(decimal), "1", "1000", ErrorMessage = "Daily rate must be between 1 and 1000.")]
    public decimal DailyRate { get; set; } = 50;

    public bool Available { get; set; } = true;

    [Required(ErrorMessage = "Fuel type is required.")]
    [StringLength(20, ErrorMessage = "Fuel type cannot exceed 20 characters.")]
    public string FuelType { get; set; } = "Petrol";

    // Set by CarService when the car has a booking in progress right now.
    // Kept out of the JSON so it is never sent back to the API.
    [JsonIgnore]
    public bool IsBooked { get; set; }

    // What the UI should treat as "available": not withdrawn by staff and not currently rented out.
    [JsonIgnore]
    public bool IsAvailableNow => Available && !IsBooked;

    [JsonIgnore]
    public string DisplayName => $"{Make} {Model} ({RegistrationNumber})";

    public static readonly string[] FuelTypes = ["Petrol", "Diesel", "Hybrid", "Electric"];
}
