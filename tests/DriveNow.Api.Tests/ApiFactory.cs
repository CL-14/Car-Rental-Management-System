using System.Net.Http.Headers;
using System.Net.Http.Json;
using DriveNow.Api.Data;
using DriveNow.Api.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DriveNow.Api.Tests;

// Runs the real API in memory against a throwaway SQLite file, filled by the
// API's own seeder. Each test class gets its own database.
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string dbPath = Path.Combine(Path.GetTempPath(), $"drivenow-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={dbPath}");
    }

    public T Query<T>(Func<DriveNowDbContext, T> query)
    {
        using var scope = Services.CreateScope();
        return query(scope.ServiceProvider.GetRequiredService<DriveNowDbContext>());
    }

    public Task<HttpClient> AsAdminAsync() => SignInAsync("admin", "Admin123!");
    public Task<HttpClient> AsStaffAsync() => SignInAsync("staff", "Staff123!");

    // Signs in through the real login endpoint.
    private async Task<HttpClient> SignInAsync(string username, string password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("api/auth/login", new { username, password });
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    // Adds a car straight to the database, so each test has one that no other test touches.
    public int AddCar(bool available = true, params (int FromDay, int ToDay)[] bookings) => Query(db =>
    {
        var car = new Car
        {
            RegistrationNumber = $"T-{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}",
            Make = "Test", Model = "Car", FuelType = "Petrol", Year = 2024, DailyRate = 50, Available = available
        };
        var location = db.Locations.First();
        foreach (var (from, to) in bookings)
            car.Bookings.Add(new Booking
            {
                Location = location, CustomerName = "Existing Customer",
                PickupDate = DateTime.Today.AddDays(from), ReturnDate = DateTime.Today.AddDays(to)
            });
        db.Cars.Add(car);
        db.SaveChanges();
        return car.Id;
    });

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        foreach (var file in new[] { dbPath, dbPath + "-wal", dbPath + "-shm" }) File.Delete(file);
    }
}

public static class ResponseExtensions
{
    public static async Task AssertStatusAsync(this HttpResponseMessage response, System.Net.HttpStatusCode expected, string? message = null)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"Expected {expected}, got {response.StatusCode}: {body}");
        if (message is not null) Assert.Contains(message, body);
    }
}
