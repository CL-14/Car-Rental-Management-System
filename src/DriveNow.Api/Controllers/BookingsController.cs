using DriveNow.Api.Data;
using DriveNow.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DriveNow.Api.Controllers;

[ApiController]
[Route("api/bookings")]
public class BookingsController(DriveNowDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<List<BookingResponse>> GetAll() => db.Bookings
        .OrderBy(b => b.PickupDate)
        .Select(b => new BookingResponse(b.Id, b.CarId, b.LocationId, b.CustomerName, b.PickupDate, b.ReturnDate))
        .ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookingResponse>> GetById(int id)
    {
        var booking = await db.Bookings.FindAsync(id);
        return booking is null ? BookingNotFound() : ToResponse(booking);
    }

    [HttpPost]
    public async Task<ActionResult<BookingResponse>> Create(BookingRequest request)
    {
        // Holds SQLite's write lock from the overlap check until the insert, so two
        // people booking the same car at the same moment can't both succeed.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var car = await db.Cars.FindAsync(request.CarId);
        if (car is null)
            return Problem("The selected car does not exist.", statusCode: StatusCodes.Status400BadRequest);
        if (!await db.Locations.AnyAsync(l => l.Id == request.LocationId))
            return Problem("The selected location does not exist.", statusCode: StatusCodes.Status400BadRequest);
        if (!car.Available)
            return Problem("This car has been marked as unavailable and cannot be booked.", statusCode: StatusCodes.Status409Conflict);

        // Two date ranges overlap when each one starts before the other ends.
        var clash = await db.Bookings
            .Where(b => b.CarId == request.CarId && b.PickupDate < request.ReturnDate && request.PickupDate < b.ReturnDate)
            .OrderBy(b => b.PickupDate)
            .FirstOrDefaultAsync();
        if (clash is not null)
            return Problem(
                $"This car is already booked from {clash.PickupDate:dd MMM yyyy HH:mm} to {clash.ReturnDate:dd MMM yyyy HH:mm}.",
                statusCode: StatusCodes.Status409Conflict);

        var booking = new Booking
        {
            CarId = request.CarId,
            LocationId = request.LocationId,
            CustomerName = request.CustomerName.Trim(),
            PickupDate = request.PickupDate,
            ReturnDate = request.ReturnDate
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return CreatedAtAction(nameof(GetById), new { id = booking.Id }, ToResponse(booking));
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await db.Bookings.Where(b => b.Id == id).ExecuteDeleteAsync();
        return deleted == 0 ? BookingNotFound() : NoContent();
    }

    private static BookingResponse ToResponse(Booking b) =>
        new(b.Id, b.CarId, b.LocationId, b.CustomerName, b.PickupDate, b.ReturnDate);

    private ObjectResult BookingNotFound() => Problem("Booking not found.", statusCode: StatusCodes.Status404NotFound);
}
