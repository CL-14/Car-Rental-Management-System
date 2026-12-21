using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace DriveNow.Api.Tests;

public class AccessTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData("api/cars")]
    [InlineData("api/bookings")]
    [InlineData("api/locations")]
    public async Task Requests_without_a_token_are_rejected(string url)
    {
        var response = await api.CreateClient().GetAsync(url);
        await response.AssertStatusAsync(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("admin", "wrong-password")]
    [InlineData("nobody", "Admin123!")]
    public async Task Wrong_credentials_get_the_same_answer(string username, string password)
    {
        var response = await api.CreateClient().PostAsJsonAsync("api/auth/login", new { username, password });
        await response.AssertStatusAsync(HttpStatusCode.Unauthorized, "Invalid username or password.");
    }

    [Fact]
    public void Passwords_are_stored_hashed()
    {
        var hashes = api.Query(db => db.Users.Select(u => u.PasswordHash).ToList());
        Assert.Equal(2, hashes.Count);
        Assert.All(hashes, h => Assert.True(h.Length > 50 && !h.Contains("123!")));
    }

    [Fact]
    public async Task Staff_cannot_delete_cars_or_bookings()
    {
        var carId = api.AddCar(bookings: (-10, -5));
        var bookingId = api.Query(db => db.Bookings.Single(b => b.CarId == carId).Id);
        var staff = await api.AsStaffAsync();

        await (await staff.DeleteAsync($"api/cars/{carId}")).AssertStatusAsync(HttpStatusCode.Forbidden);
        await (await staff.DeleteAsync($"api/bookings/{bookingId}")).AssertStatusAsync(HttpStatusCode.Forbidden);

        Assert.True(api.Query(db => db.Cars.Any(c => c.Id == carId) && db.Bookings.Any(b => b.Id == bookingId)));
    }

    [Fact]
    public async Task Admin_can_delete_a_booking()
    {
        var carId = api.AddCar(bookings: (3, 5));
        var bookingId = api.Query(db => db.Bookings.Single(b => b.CarId == carId).Id);
        var admin = await api.AsAdminAsync();

        await (await admin.DeleteAsync($"api/bookings/{bookingId}")).AssertStatusAsync(HttpStatusCode.NoContent);

        Assert.False(api.Query(db => db.Bookings.Any(b => b.Id == bookingId)));
    }
}
