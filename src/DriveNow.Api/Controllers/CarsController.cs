using System.Linq.Expressions;
using DriveNow.Api.Data;
using DriveNow.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DriveNow.Api.Controllers;

[ApiController]
[Route("api/cars")]
public class CarsController(DriveNowDbContext db) : ControllerBase
{
    private const int SqliteUniqueConstraint = 2067;

    [HttpGet]
    public Task<List<CarResponse>> GetAll() => db.Cars.Select(ToResponse(DateTime.Now)).ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CarResponse>> GetById(int id)
    {
        var car = await db.Cars.Where(c => c.Id == id).Select(ToResponse(DateTime.Now)).FirstOrDefaultAsync();
        return car is null ? CarNotFound() : car;
    }

    [HttpPost]
    public async Task<ActionResult<CarResponse>> Create(CarRequest request)
    {
        var car = new Car { RegistrationNumber = "", Make = "", Model = "", FuelType = "" };
        Apply(request, car);
        db.Cars.Add(car);

        if (!await TrySaveAsync()) return DuplicateRegistration(car);

        var response = await db.Cars.Where(c => c.Id == car.Id).Select(ToResponse(DateTime.Now)).FirstAsync();
        return CreatedAtAction(nameof(GetById), new { id = car.Id }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, CarRequest request)
    {
        var car = await db.Cars.FindAsync(id);
        if (car is null) return CarNotFound();

        Apply(request, car);
        return await TrySaveAsync() ? NoContent() : DuplicateRegistration(car);
    }

    // Admins only, and never while the car has a booking in progress or coming up.
    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        // Holds SQLite's write lock, so no booking can be added between the check and the delete.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var car = await db.Cars.FindAsync(id);
        if (car is null) return CarNotFound();

        var now = DateTime.Now;
        if (await db.Bookings.AnyAsync(b => b.CarId == id && b.ReturnDate > now))
            return Problem("This car has active bookings and cannot be deleted.", statusCode: StatusCodes.Status409Conflict);

        db.Cars.Remove(car);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return NoContent();
    }

    private static Expression<Func<Car, CarResponse>> ToResponse(DateTime now) => c => new CarResponse(
        c.Id, c.RegistrationNumber, c.Make, c.Model, c.Year, c.DailyRate, c.FuelType, c.Available,
        c.Bookings.Any(b => b.PickupDate <= now && now < b.ReturnDate));

    private static void Apply(CarRequest request, Car car)
    {
        // One format for registrations, so "241-d-1234 " and "241-D-1234" count as the same car.
        car.RegistrationNumber = request.RegistrationNumber.Trim().ToUpperInvariant();
        car.Make = request.Make.Trim();
        car.Model = request.Model.Trim();
        car.Year = request.Year;
        car.DailyRate = request.DailyRate;
        car.FuelType = request.FuelType.Trim();
        car.Available = request.Available;
    }

    // False when the registration number is already taken. The unique index decides,
    // so this holds even when two requests arrive together.
    private async Task<bool> TrySaveAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueConstraint })
        {
            return false;
        }
    }

    private ObjectResult CarNotFound() => Problem("Car not found.", statusCode: StatusCodes.Status404NotFound);

    private ObjectResult DuplicateRegistration(Car car) =>
        Problem($"Registration number '{car.RegistrationNumber}' is already in use.", statusCode: StatusCodes.Status409Conflict);
}
