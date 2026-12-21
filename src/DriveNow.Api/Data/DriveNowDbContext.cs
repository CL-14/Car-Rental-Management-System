using DriveNow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DriveNow.Api.Data;

public class DriveNowDbContext(DbContextOptions<DriveNowDbContext> options) : DbContext(options)
{
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Car>(car =>
        {
            car.Property(c => c.RegistrationNumber).HasMaxLength(20);
            car.Property(c => c.Make).HasMaxLength(50);
            car.Property(c => c.Model).HasMaxLength(50);
            car.Property(c => c.FuelType).HasMaxLength(20);

            // The database guarantees uniqueness even if two people save at the same moment.
            car.HasIndex(c => c.RegistrationNumber).IsUnique();
        });

        model.Entity<Booking>(booking =>
        {
            booking.Property(b => b.CustomerName).HasMaxLength(100);
            booking.HasIndex(b => new { b.CarId, b.PickupDate });

            // Deleting a car removes its completed bookings. Cars with active
            // bookings can't be deleted at all (see CarsController).
            booking.HasOne(b => b.Car).WithMany(c => c.Bookings).OnDelete(DeleteBehavior.Cascade);
            booking.HasOne(b => b.Location).WithMany().OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<User>().HasIndex(u => u.Username).IsUnique();
    }
}
