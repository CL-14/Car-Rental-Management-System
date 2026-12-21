namespace DriveNow.Api.Models;

public class Car
{
    public int Id { get; set; }
    public required string RegistrationNumber { get; set; }
    public required string Make { get; set; }
    public required string Model { get; set; }
    public int Year { get; set; }
    public decimal DailyRate { get; set; }
    public required string FuelType { get; set; }

    // False when staff have withdrawn the car (e.g. for repair).
    public bool Available { get; set; } = true;

    public List<Booking> Bookings { get; set; } = [];
}

public class Location
{
    public int Id { get; set; }
    public required string BranchName { get; set; }
    public required string City { get; set; }
    public required string County { get; set; }
}

public class Booking
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public Car? Car { get; set; }
    public int LocationId { get; set; }
    public Location? Location { get; set; }
    public required string CustomerName { get; set; }

    // Irish local time, as typed in by staff.
    public DateTime PickupDate { get; set; }
    public DateTime ReturnDate { get; set; }
}

public class User
{
    public int Id { get; set; }

    // Always stored in lower case, so sign-in is case-insensitive.
    public required string Username { get; set; }
    public required string DisplayName { get; set; }
    public required string Role { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Staff = "Staff";
}
