using System.Net;
using DriveNow.Models;

namespace DriveNow.Services;

public class CarService(HttpClient http, BookingService bookingService, AppState state, ILogger<CarService> logger)
    : ApiServiceBase(http, logger)
{
    /// Loads all cars and flags the ones with a booking in progress, so a car
    /// shows as unavailable during its booking period and becomes available
    /// again once the booking ends or is cancelled.
    public async Task<ApiResult<List<Car>>> GetAllAsync()
    {
        var cars = await GetAsync<List<Car>>("cars");
        if (!cars.Success) return cars;

        // If bookings fail to load the cars are still shown, just without the booked flag.
        var bookings = await bookingService.GetAllAsync();
        if (bookings.Success)
        {
            var bookedNow = bookings.Data!.Where(b => b.IsOngoing).Select(b => b.CarId).ToHashSet();
            foreach (var car in cars.Data!)
                car.IsBooked = bookedNow.Contains(car.Id);
        }

        return cars;
    }

    public Task<ApiResult<Car>> GetByIdAsync(int id) => GetAsync<Car>($"cars/{id}");

    public async Task<ApiResult<Car>> CreateAsync(Car car)
    {
        var duplicate = await CheckRegistrationAsync(car);
        if (duplicate is not null) return ApiResult<Car>.Fail(duplicate.Error!, duplicate.StatusCode);

        var result = await SendAsync<Car>(c => c.PostAsJsonAsync("cars", car, JsonOptions));
        if (result.Success) state.NotifyDataChanged();
        return result;
    }

    public async Task<ApiResult> UpdateAsync(Car car)
    {
        var duplicate = await CheckRegistrationAsync(car);
        if (duplicate is not null) return duplicate;

        var result = await SendAsync(c => c.PutAsJsonAsync($"cars/{car.Id}", car, JsonOptions));
        if (result.Success) state.NotifyDataChanged();
        return result;
    }

    /// Refuses to delete a car that still has upcoming or in-progress
    /// bookings (409 Conflict). The API's own 409 is passed through too.
    public async Task<ApiResult> DeleteAsync(int id)
    {
        var bookings = await bookingService.GetAllAsync();
        if (!bookings.Success) return bookings;

        if (bookings.Data!.Any(b => b.CarId == id && b.IsActive))
            return ApiResult.Fail("This car has active bookings and cannot be deleted.", HttpStatusCode.Conflict);

        var result = await SendAsync(c => c.DeleteAsync($"cars/{id}"));
        if (result.Success) state.NotifyDataChanged();
        return result;
    }

    // Registration numbers must be unique (case-insensitive), ignoring the car being edited.
    private async Task<ApiResult?> CheckRegistrationAsync(Car car)
    {
        var cars = await GetAsync<List<Car>>("cars");
        if (!cars.Success) return cars;

        var taken = cars.Data!.Any(c => c.Id != car.Id &&
            string.Equals(c.RegistrationNumber.Trim(), car.RegistrationNumber.Trim(), StringComparison.OrdinalIgnoreCase));

        return taken
            ? ApiResult.Fail($"Registration number '{car.RegistrationNumber}' is already in use.", HttpStatusCode.Conflict)
            : null;
    }
}
