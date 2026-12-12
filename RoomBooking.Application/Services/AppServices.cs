using Microsoft.EntityFrameworkCore;
using RoomBooking.Application.DTOs;
using RoomBooking.Application.Interfaces;
using RoomBooking.Domain.Entities;
using RoomBooking.Domain.Enums;
using RoomBooking.Domain.Exceptions;

namespace RoomBooking.Application.Services;

public class LocationService(IAppDbContext db) : ILocationService
{
    public async Task<IReadOnlyList<LocationResponse>> GetAllAsync(CancellationToken ct = default)
    {
        return await db.Locations
            .AsNoTracking()
            .Select(l => new LocationResponse(l.Id, l.Name, l.City, l.Address, l.IsOpen))
            .ToListAsync(ct);
    }

    public async Task<LocationResponse> CreateAsync(CreateLocationRequest request, CancellationToken ct = default)
    {
        var location = new Location
        {
            Name = request.Name.Trim(),
            City = request.City.Trim(),
            Address = request.Address.Trim(),
            IsOpen = request.IsOpen
        };

        db.Locations.Add(location);
        await db.SaveChangesAsync(ct);

        return new LocationResponse(location.Id, location.Name, location.City, location.Address, location.IsOpen);
    }
}

public class RoomService(IAppDbContext db) : IRoomService
{
    public async Task<PagedResult<RoomResponse>> GetPagedAsync(
        int page,
        int pageSize,
        int? minPlaces,
        decimal? maxPrice,
        bool? canBook,
        int? locationId,
        CancellationToken ct = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 10 : pageSize;

        var query = db.Rooms
            .AsNoTracking()
            .Include(r => r.Location)
            .Include(r => r.Reviews)
            .AsQueryable();

        if (minPlaces.HasValue)
            query = query.Where(r => r.PlacesCount >= minPlaces.Value);

        if (maxPrice.HasValue)
            query = query.Where(r => r.PricePerHour <= maxPrice.Value);

        if (canBook.HasValue)
            query = query.Where(r => r.CanBook == canBook.Value);

        if (locationId.HasValue)
            query = query.Where(r => r.LocationId == locationId.Value);

        var total = await query.CountAsync(ct);
        var totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);

        var items = await query
            .OrderBy(r => r.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new RoomResponse(
                r.Id,
                r.Title,
                r.Details,
                r.Kind,
                r.PlacesCount,
                r.PricePerHour,
                r.CanBook,
                r.LocationId,
                r.Location.Name,
                r.Reviews.Count > 0 ? Math.Round(r.Reviews.Average(rv => rv.Score), 2) : 0,
                r.Reviews.Count
            ))
            .ToListAsync(ct);

        return new PagedResult<RoomResponse>(items, page, pageSize, total, totalPages);
    }

    public async Task<RoomResponse> CreateAsync(CreateRoomRequest request, CancellationToken ct = default)
    {
        var location = await db.Locations.FirstOrDefaultAsync(l => l.Id == request.LocationId, ct)
            ?? throw new NotFoundException($"Location {request.LocationId} not found.");

        var room = new Room
        {
            Title = request.Title.Trim(),
            Details = request.Details.Trim(),
            Kind = request.Kind,
            PlacesCount = request.PlacesCount,
            PricePerHour = request.PricePerHour,
            LocationId = location.Id,
            CanBook = request.CanBook
        };

        db.Rooms.Add(room);
        await db.SaveChangesAsync(ct);

        return new RoomResponse(
            room.Id,
            room.Title,
            room.Details,
            room.Kind,
            room.PlacesCount,
            room.PricePerHour,
            room.CanBook,
            room.LocationId,
            location.Name,
            0,
            0
        );
    }
}

public class BookingService(IAppDbContext db, IEmailSender emailSender) : IBookingService
{
    public async Task<BookingResponse> CreateAsync(int userId, CreateBookingRequest request, CancellationToken ct = default)
    {
        var room = await db.Rooms
            .Include(r => r.Location)
            .FirstOrDefaultAsync(r => r.Id == request.RoomId, ct)
            ?? throw new NotFoundException($"Room {request.RoomId} not found.");

        if (!room.CanBook || !room.Location.IsOpen)
            throw new BadRequestDomainException("Room is currently unavailable for booking.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("User not found.");

        var hasConflict = await db.Bookings.AnyAsync(b =>
            b.RoomId == request.RoomId &&
            b.Status != BookingStatus.Cancelled &&
            b.StartAt < request.EndAt &&
            b.EndAt > request.StartAt, ct);

        if (hasConflict)
            throw new ConflictException("Selected time slot overlaps with an existing booking.");

        var duration = request.EndAt - request.StartAt;
        var hours = (decimal)duration.TotalHours;

        var discountPercent = hours >= 4m ? 10m : 0m;
        var rawCost = hours * room.PricePerHour;
        var totalCost = Math.Round(rawCost * (1m - discountPercent / 100m), 2);

        var bookingCode = $"BK-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

        var booking = new Booking
        {
            BookingCode = bookingCode,
            RoomId = room.Id,
            UserId = user.Id,
            StartAt = request.StartAt.ToUniversalTime(),
            EndAt = request.EndAt.ToUniversalTime(),
            DiscountPercent = discountPercent,
            TotalCost = totalCost,
            Note = request.Note,
            Status = BookingStatus.Confirmed
        };

        db.Bookings.Add(booking);
        await db.SaveChangesAsync(ct);

        await emailSender.SendAsync(
            user.Email,
            $"Booking Confirmed: {booking.BookingCode}",
            $"Room: {room.Title}\nCode: {booking.BookingCode}\nFrom: {booking.StartAt:u}\nTo: {booking.EndAt:u}\nDiscount: {booking.DiscountPercent}%\nTotal: {booking.TotalCost}",
            ct
        );

        return new BookingResponse(
            booking.Id,
            booking.BookingCode,
            room.Id,
            room.Title,
            user.Id,
            booking.StartAt,
            booking.EndAt,
            (double)hours,
            booking.DiscountPercent,
            booking.TotalCost,
            booking.Note,
            booking.Status
        );
    }
}

public class ReviewService(IAppDbContext db) : IReviewService
{
    public async Task<ReviewResponse> CreateAsync(int userId, CreateReviewRequest request, CancellationToken ct = default)
    {
        var roomExists = await db.Rooms.AnyAsync(r => r.Id == request.RoomId, ct);
        if (!roomExists)
            throw new NotFoundException($"Room {request.RoomId} not found.");

        var review = new Review
        {
            RoomId = request.RoomId,
            UserId = userId,
            Score = request.Score,
            Comment = request.Comment.Trim()
        };

        db.Reviews.Add(review);
        await db.SaveChangesAsync(ct);

        var authorName = await db.Users
            .Where(u => u.Id == userId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(ct) ?? "User";

        return new ReviewResponse(review.Id, review.RoomId, userId, authorName, review.Score, review.Comment, review.CreatedAt);
    }
}
