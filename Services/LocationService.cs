using System.Net;
using DriveNow.Models;

namespace DriveNow.Services;

//Read-only access to rental branches.
public class LocationService(HttpClient http, ILogger<LocationService> logger)
    : ApiServiceBase(http, logger)
{
    public async Task<ApiResult<List<Location>>> GetAllAsync()
    {
        var result = await GetAsync<List<Location>>("locations");
        result.Data?.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return result;
    }

    /// The API's locations/{id} endpoint currently returns 404 for valid ids,
    /// so on a 404 the location is looked up in the full list instead.
    public async Task<ApiResult<Location>> GetByIdAsync(int id)
    {
        var result = await GetAsync<Location>($"locations/{id}");
        if (result.Success || result.StatusCode != HttpStatusCode.NotFound) return result;

        var all = await GetAllAsync();
        if (!all.Success) return ApiResult<Location>.Fail(all.Error!, all.StatusCode);

        var match = all.Data!.FirstOrDefault(l => l.Id == id);
        return match is not null
            ? ApiResult<Location>.Ok(match)
            : ApiResult<Location>.Fail("Location not found.", HttpStatusCode.NotFound);
    }

   //Matches the search term against branch name, city and county.</summary>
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
