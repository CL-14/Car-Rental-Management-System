using DriveNow.Models;
using DriveNow.Services.Auth;

namespace DriveNow.Services;

// Read-only access to rental branches.
public class LocationService(HttpClient http, DriveNowAuthStateProvider auth, ILogger<LocationService> logger)
    : ApiServiceBase(http, auth, logger)
{
    public Task<ApiResult<List<Location>>> GetAllAsync() => GetAsync<List<Location>>("locations");

    public Task<ApiResult<Location>> GetByIdAsync(int id) => GetAsync<Location>($"locations/{id}");

    // Matches the search term against branch name, city and county.
    public static IEnumerable<Location> Search(IEnumerable<Location> locations, string? term)
    {
        if (string.IsNullOrWhiteSpace(term)) return locations;
        term = term.Trim();
        return locations.Where(l =>
            l.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            l.City.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            l.County.Contains(term, StringComparison.OrdinalIgnoreCase));
    }
}
