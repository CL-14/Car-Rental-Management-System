using DriveNow.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DriveNow.Api.Data;

// Fills an empty database with demo data. All names and registrations are made up.
// Booking dates are relative to today, so a fresh database always has rentals
// in progress, upcoming and completed.
public static class DbSeeder
{
    public static async Task SeedAsync(DriveNowDbContext db, IPasswordHasher<User> hasher)
    {
        if (await db.Users.AnyAsync()) return;

        AddUser("admin", "Administrator", Roles.Admin, "Admin123!");
        AddUser("staff", "Staff Member", Roles.Staff, "Staff123!");

        Location[] locations =
        [
            NewLocation("Dublin Airport", "Dublin", "Dublin"),
            NewLocation("Dublin City Centre", "Dublin", "Dublin"),
            NewLocation("Cork Airport", "Cork", "Cork"),
            NewLocation("Shannon Airport", "Shannon", "Clare"),
            NewLocation("Galway City", "Galway", "Galway"),
            NewLocation("Kerry Airport", "Farranfore", "Kerry"),
            NewLocation("Knock Airport", "Charlestown", "Mayo"),
            NewLocation("Waterford City", "Waterford", "Waterford")
        ];

        Car[] cars =
        [
            NewCar("241-D-90412", "Toyota", "Yaris", 2024, 42, "Hybrid"),
            NewCar("242-D-91873", "Toyota", "Corolla", 2024, 55, "Hybrid"),
            NewCar("231-D-90256", "Volkswagen", "Golf", 2023, 58, "Diesel"),
            NewCar("251-D-90731", "Volkswagen", "ID.4", 2025, 89, "Electric"),
            NewCar("232-C-90144", "Ford", "Focus", 2023, 49, "Petrol"),
            NewCar("241-C-90962", "Ford", "Puma", 2024, 57, "Petrol"),
            NewCar("251-D-91508", "Hyundai", "Tucson", 2025, 76, "Hybrid"),
            NewCar("242-G-90387", "Hyundai", "i10", 2024, 36, "Petrol"),
            NewCar("251-G-90645", "Kia", "EV6", 2025, 98, "Electric"),
            NewCar("231-KY-90029", "Kia", "Sportage", 2023, 72, "Diesel"),
            NewCar("242-D-92236", "Skoda", "Octavia", 2024, 61, "Diesel"),
            NewCar("251-CE-90118", "Skoda", "Kodiaq", 2025, 95, "Diesel"),
            NewCar("232-MO-90073", "Renault", "Clio", 2023, 39, "Petrol"),
            NewCar("241-W-90191", "Peugeot", "3008", 2024, 74, "Hybrid"),
            NewCar("251-D-92804", "Opel", "Corsa", 2025, 41, "Petrol"),
            NewCar("222-D-90577", "Nissan", "Qashqai", 2022, 63, "Petrol", available: false)
        ];

        db.Locations.AddRange(locations);
        db.Cars.AddRange(cars);
        db.Bookings.AddRange(
            // In progress
            NewBooking(cars[1], locations[0], "Aoife Brennan", -2, 3),
            NewBooking(cars[3], locations[1], "Conor Gallagher", -1, 2),
            NewBooking(cars[6], locations[0], "Maria Kowalska", -4, 1),
            NewBooking(cars[9], locations[5], "Liam Fitzgerald", -3, 4),
            // Upcoming
            NewBooking(cars[1], locations[0], "Sofia Almeida", 5, 9),
            NewBooking(cars[0], locations[1], "Eoin Hartnett", 1, 3),
            NewBooking(cars[4], locations[2], "Niamh Costigan", 2, 6),
            NewBooking(cars[8], locations[4], "Daniel Weber", 3, 10),
            NewBooking(cars[11], locations[3], "Grace Okafor", 7, 14),
            // Completed
            NewBooking(cars[2], locations[0], "Patrick Devane", -20, -15),
            NewBooking(cars[5], locations[2], "Chloe Martin", -14, -11),
            NewBooking(cars[12], locations[6], "Ciara Lavelle", -12, -8),
            NewBooking(cars[13], locations[7], "Tomas Novak", -9, -5));

        await db.SaveChangesAsync();

        void AddUser(string username, string displayName, string role, string password)
        {
            var user = new User { Username = username, DisplayName = displayName, Role = role };
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Users.Add(user);
        }
    }

    private static Location NewLocation(string name, string city, string county) =>
        new() { BranchName = name, City = city, County = county };

    private static Car NewCar(string registration, string make, string model, int year, decimal rate,
        string fuel, bool available = true) => new()
    {
        RegistrationNumber = registration,
        Make = make,
        Model = model,
        Year = year,
        DailyRate = rate,
        FuelType = fuel,
        Available = available
    };

    // Pickup at 10:00 and return at 17:00, a number of days from today.
    private static Booking NewBooking(Car car, Location location, string customer, int fromDay, int toDay) => new()
    {
        Car = car,
        Location = location,
        CustomerName = customer,
        PickupDate = DateTime.Today.AddDays(fromDay).AddHours(10),
        ReturnDate = DateTime.Today.AddDays(toDay).AddHours(17)
    };
}
