using DriveNow.Models;
using DriveNow.Services.Auth;

namespace DriveNow.Services;

// The booking rules (no overlaps, valid dates, available car) are enforced by the API,
// which answers 409 Conflict or 400 Bad Request with a message to show.
public class BookingService(HttpClient http, DriveNowAuthStateProvider auth, AppState state, ILogger<BookingService> logger)
    : ApiServiceBase(http, auth, logger)
{
    public Task<ApiResult<List<Booking>>> GetAllAsync() => GetAsync<List<Booking>>("bookings");

    public async Task<ApiResult<Booking>> CreateAsync(Booking booking)
    {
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
