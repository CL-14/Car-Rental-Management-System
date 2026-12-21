using DriveNow.Models;
using DriveNow.Services.Auth;

namespace DriveNow.Services;

// Unique registrations and "no deleting a car with active bookings" are enforced
// by the API, which answers 409 Conflict with a message to show.
public class CarService(HttpClient http, DriveNowAuthStateProvider auth, AppState state, ILogger<CarService> logger)
    : ApiServiceBase(http, auth, logger)
{
    public Task<ApiResult<List<Car>>> GetAllAsync() => GetAsync<List<Car>>("cars");

    public Task<ApiResult<Car>> GetByIdAsync(int id) => GetAsync<Car>($"cars/{id}");

    public async Task<ApiResult<Car>> CreateAsync(Car car)
    {
        var result = await SendAsync<Car>(c => c.PostAsJsonAsync("cars", car, JsonOptions));
        if (result.Success) state.NotifyDataChanged();
        return result;
    }

    public async Task<ApiResult> UpdateAsync(Car car)
    {
        var result = await SendAsync(c => c.PutAsJsonAsync($"cars/{car.Id}", car, JsonOptions));
        if (result.Success) state.NotifyDataChanged();
        return result;
    }

    public async Task<ApiResult> DeleteAsync(int id)
    {
        var result = await SendAsync(c => c.DeleteAsync($"cars/{id}"));
        if (result.Success) state.NotifyDataChanged();
        return result;
    }
}
