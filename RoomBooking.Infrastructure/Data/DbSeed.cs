using Microsoft.EntityFrameworkCore;
using RoomBooking.Domain.Entities;
using RoomBooking.Domain.Enums;

namespace RoomBooking.Infrastructure.Data;

public static class DbSeed
{
    public static async Task SeedAsync(BookingDbContext db, CancellationToken ct = default)
    {
        await db.Database.MigrateAsync(ct);

        if (!await db.Users.AnyAsync(u => u.Email == "admin@room.local", ct))
        {
            db.Users.Add(new User
            {
                FullName = "System Admin",
                Email = "admin@room.local",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),
                Role = "Admin",
                IsEmailConfirmed = true
            });
        }

        if (!await db.Locations.AnyAsync(ct))
        {
            db.Locations.Add(new Location
            {
                Name = "Central Hub",
                City = "Chisinau",
                Address = "Pushkin 24",
                IsOpen = true,
                Rooms =
                [
                    new Room
                    {
                        Title = "Focus Room 1",
                        Details = "Monitor + Whiteboard",
                        Kind = RoomKind.MeetingRoom,
                        PlacesCount = 6,
                        PricePerHour = 15,
                        CanBook = true
                    }
                ]
            });
        }

        await db.SaveChangesAsync(ct);
    }
}
