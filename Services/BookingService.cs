using System.Net;
using DriveNow.Models;

namespace DriveNow.Services;

public class BookingService(HttpClient http, AppState state, ILogger<BookingService> logger)
    : ApiServiceBase(http, logger)
{
    public Task<ApiResult<List<Booking>>> GetAllAsync() => GetAsync<List<Booking>>("bookings");

    public Task<ApiResult<Booking>> GetByIdAsync(int id) => GetAsync<Booking>($"bookings/{id}");

    // Enforces the booking rules before posting: the car must exist, the
    // dates must be valid and the car must not already be booked for any
    // part of the period (409 Conflict).
    public async Task<ApiResult<Booking>> CreateAsync(Booking booking)
    {
        if (booking.StartDate < DateTime.Today)
            return ApiResult<Booking>.Fail("Start date cannot be in the past.", HttpStatusCode.BadRequest);
        if (booking.EndDate <= booking.StartDate)
            return ApiResult<Booking>.Fail("End date must be after the start date.", HttpStatusCode.BadRequest);

        var car = await GetAsync<Car>($"cars/{booking.CarId}");
        if (!car.Success)
            return ApiResult<Booking>.Fail(
                car.StatusCode == HttpStatusCode.NotFound ? "The selected car does not exist." : car.Error!,
                car.StatusCode);

        if (car.Data is { Available: false })
            return ApiResult<Booking>.Fail("This car has been marked as unavailable and cannot be booked.", HttpStatusCode.Conflict);

        var existing = await GetAllAsync();
        if (!existing.Success)
            return ApiResult<Booking>.Fail(existing.Error!, existing.StatusCode);

        var clash = existing.Data!.FirstOrDefault(b => b.CarId == booking.CarId && b.Overlaps(booking.StartDate, booking.EndDate));
        if (clash is not null)
            return ApiResult<Booking>.Fail(
                $"This car is already booked from {clash.StartDate:dd MMM yyyy HH:mm} to {clash.EndDate:dd MMM yyyy HH:mm}.",
                HttpStatusCode.Conflict);

        var result = await SendAsync<Booking>(c => c.PostAsJsonAsync("bookings", booking, JsonOptions));
        if (result.Success) state.NotifyDataChanged();
        return result;
    }

    public async Task<ApiResult> DeleteAsync(int id)
    {
        var result = await SendAsync(c => c.DeleteAsync($"bookings/{id}"));
        if (result.Success) state.NotifyDataChanged();
        return result;
    }
}
