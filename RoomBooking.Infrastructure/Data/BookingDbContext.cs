using Microsoft.EntityFrameworkCore;
using RoomBooking.Application.Interfaces;
using RoomBooking.Domain.Entities;

namespace RoomBooking.Infrastructure.Data;

public class BookingDbContext(DbContextOptions<BookingDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.Email).HasMaxLength(150).IsRequired();
            entity.Property(u => u.FullName).HasMaxLength(120).IsRequired();
            entity.Property(u => u.Role).HasMaxLength(30).IsRequired();
        });

        modelBuilder.Entity<Location>(entity =>
        {
            entity.Property(l => l.Name).HasMaxLength(120).IsRequired();
            entity.Property(l => l.City).HasMaxLength(80).IsRequired();
            entity.Property(l => l.Address).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.Property(r => r.Title).HasMaxLength(120).IsRequired();
            entity.Property(r => r.Details).HasMaxLength(300).IsRequired();
            entity.Property(r => r.PricePerHour).HasColumnType("decimal(10,2)");
            entity.HasOne(r => r.Location)
                .WithMany(l => l.Rooms)
                .HasForeignKey(r => r.LocationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasIndex(b => b.BookingCode).IsUnique();
            entity.Property(b => b.BookingCode).HasMaxLength(32).IsRequired();
            entity.Property(b => b.DiscountPercent).HasColumnType("decimal(5,2)");
            entity.Property(b => b.TotalCost).HasColumnType("decimal(10,2)");
            entity.HasOne(b => b.Room)
                .WithMany(r => r.Bookings)
                .HasForeignKey(b => b.RoomId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(b => b.User)
                .WithMany(u => u.Bookings)
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.Property(rv => rv.Comment).HasMaxLength(500).IsRequired();
            entity.HasOne(rv => rv.Room)
                .WithMany(r => r.Reviews)
                .HasForeignKey(rv => rv.RoomId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(rv => rv.User)
                .WithMany(u => u.Reviews)
                .HasForeignKey(rv => rv.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
