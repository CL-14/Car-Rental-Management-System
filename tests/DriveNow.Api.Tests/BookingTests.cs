using System.Net;
using System.Net.Http.Json;
using DriveNow.Api.Models;
using Xunit;

namespace DriveNow.Api.Tests;

public class BookingTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private static BookingRequest NewBooking(int carId, int fromDay, int toDay) => new()
    {
        CarId = carId, LocationId = 1, CustomerName = "New Customer",
        PickupDate = DateTime.Today.AddDays(fromDay), ReturnDate = DateTime.Today.AddDays(toDay)
    };

    // The car is already booked from day 10 to day 15.
    [Theory]
    [InlineData(8, 11)]   // runs into the start
    [InlineData(14, 18)]  // starts before the end
    [InlineData(11, 13)]  // inside
    [InlineData(8, 18)]   // around
    [InlineData(10, 15)]  // identical
    public async Task Overlapping_bookings_are_rejected(int fromDay, int toDay)
    {
        var carId = api.AddCar(bookings: (10, 15));
        var staff = await api.AsStaffAsync();

        await (await staff.PostAsJsonAsync("api/bookings", NewBooking(carId, fromDay, toDay)))
            .AssertStatusAsync(HttpStatusCode.Conflict, "already booked");

        Assert.Equal(1, api.Query(db => db.Bookings.Count(b => b.CarId == carId)));
    }

    [Theory]
    [InlineData(7, 10)]   // returned as the next rental starts
    [InlineData(15, 18)]  // picked up as the last one ends
    public async Task Back_to_back_bookings_are_allowed(int fromDay, int toDay)
    {
        var carId = api.AddCar(bookings: (10, 15));
        var staff = await api.AsStaffAsync();

        await (await staff.PostAsJsonAsync("api/bookings", NewBooking(carId, fromDay, toDay)))
            .AssertStatusAsync(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Only_one_of_many_simultaneous_bookings_succeeds()
    {
        var carId = api.AddCar();
        var staff = await api.AsStaffAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => staff.PostAsJsonAsync("api/bookings", NewBooking(carId, 1, 3))));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(9, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, api.Query(db => db.Bookings.Count(b => b.CarId == carId)));
    }

    [Theory]
    [InlineData(-1, 2, "cannot be in the past")]
    [InlineData(5, 5, "must be after the start date")]
    [InlineData(5, 3, "must be after the start date")]
    public async Task Invalid_dates_are_rejected(int fromDay, int toDay, string message)
    {
        var staff = await api.AsStaffAsync();
        await (await staff.PostAsJsonAsync("api/bookings", NewBooking(api.AddCar(), fromDay, toDay)))
            .AssertStatusAsync(HttpStatusCode.BadRequest, message);
    }

    [Fact]
    public async Task Unavailable_or_unknown_cars_cannot_be_booked()
    {
        var staff = await api.AsStaffAsync();

        await (await staff.PostAsJsonAsync("api/bookings", NewBooking(api.AddCar(available: false), 1, 2)))
            .AssertStatusAsync(HttpStatusCode.Conflict, "marked as unavailable");
        await (await staff.PostAsJsonAsync("api/bookings", NewBooking(999_999, 1, 2)))
            .AssertStatusAsync(HttpStatusCode.BadRequest, "does not exist");
    }
}
