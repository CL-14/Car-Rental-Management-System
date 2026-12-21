using DriveNow.Api.Data;
using DriveNow.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DriveNow.Api.Controllers;

// Rental branches are read-only.
[ApiController]
[Route("api/locations")]
public class LocationsController(DriveNowDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<List<Location>> GetAll() =>
        db.Locations.AsNoTracking().OrderBy(l => l.BranchName).ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Location>> GetById(int id)
    {
        var location = await db.Locations.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
        return location is null
            ? Problem("Location not found.", statusCode: StatusCodes.Status404NotFound)
            : location;
    }
}
