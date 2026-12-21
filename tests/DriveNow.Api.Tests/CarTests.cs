using System.Net;
using System.Net.Http.Json;
using DriveNow.Api.Models;
using Xunit;

namespace DriveNow.Api.Tests;

public class CarTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private static CarRequest NewCar(string registration) => new()
    {
        RegistrationNumber = registration, Make = "Toyota", Model = "Yaris", Year = 2024, DailyRate = 45.50m, FuelType = "Hybrid"
    };

    [Fact]
    public async Task Staff_can_add_and_edit_a_car()
    {
        var staff = await api.AsStaffAsync();

        var created = await staff.PostAsJsonAsync("api/cars", NewCar("241-D-70001"));
        await created.AssertStatusAsync(HttpStatusCode.Created);
        var car = (await created.Content.ReadFromJsonAsync<CarResponse>())!;

        // Saving with its own registration must not count as a duplicate.
        var edit = NewCar("241-D-70001");
        edit.DailyRate = 60;
        await (await staff.PutAsJsonAsync($"api/cars/{car.Id}", edit)).AssertStatusAsync(HttpStatusCode.NoContent);

        Assert.Equal(60, (await staff.GetFromJsonAsync<CarResponse>($"api/cars/{car.Id}"))!.DailyRate);
    }

    [Fact]
    public async Task Registration_must_be_unique_ignoring_case_and_spaces()
    {
        var staff = await api.AsStaffAsync();
        await (await staff.PostAsJsonAsync("api/cars", NewCar("241-D-70002"))).AssertStatusAsync(HttpStatusCode.Created);
        var otherId = api.AddCar();

        await (await staff.PostAsJsonAsync("api/cars", NewCar(" 241-d-70002 ")))
            .AssertStatusAsync(HttpStatusCode.Conflict, "already in use");
        await (await staff.PutAsJsonAsync($"api/cars/{otherId}", NewCar("241-d-70002")))
            .AssertStatusAsync(HttpStatusCode.Conflict, "already in use");
    }

    [Theory]
    [InlineData("AB", 2024, 50)]          // registration too short
    [InlineData("241-D-70003", 1980, 50)] // too old
    [InlineData("241-D-70003", 2024, 0)]  // free car
    public async Task Invalid_cars_are_rejected(string registration, int year, int rate)
    {
        var staff = await api.AsStaffAsync();
        var car = NewCar(registration);
        car.Year = year;
        car.DailyRate = rate;

        await (await staff.PostAsJsonAsync("api/cars", car)).AssertStatusAsync(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(-1, 2, true)]    // in progress
    [InlineData(3, 5, false)]    // upcoming
    [InlineData(-5, -2, false)]  // completed
    public async Task A_car_is_booked_only_while_a_rental_is_in_progress(int fromDay, int toDay, bool expected)
    {
        var carId = api.AddCar(bookings: (fromDay, toDay));
        var staff = await api.AsStaffAsync();

        Assert.Equal(expected, (await staff.GetFromJsonAsync<CarResponse>($"api/cars/{carId}"))!.IsBooked);
    }

    [Theory]
    [InlineData(-1, 2)] // in progress
    [InlineData(3, 5)]  // upcoming
    public async Task A_car_with_active_bookings_cannot_be_deleted(int fromDay, int toDay)
    {
        var carId = api.AddCar(bookings: (fromDay, toDay));
        var admin = await api.AsAdminAsync();

        await (await admin.DeleteAsync($"api/cars/{carId}")).AssertStatusAsync(HttpStatusCode.Conflict, "active bookings");

        Assert.True(api.Query(db => db.Cars.Any(c => c.Id == carId)));
    }

    [Fact]
    public async Task A_car_with_only_completed_bookings_can_be_deleted()
    {
        var carId = api.AddCar(bookings: (-10, -5));
        var admin = await api.AsAdminAsync();

        await (await admin.DeleteAsync($"api/cars/{carId}")).AssertStatusAsync(HttpStatusCode.NoContent);

        Assert.False(api.Query(db => db.Cars.Any(c => c.Id == carId) || db.Bookings.Any(b => b.CarId == carId)));
    }
}
