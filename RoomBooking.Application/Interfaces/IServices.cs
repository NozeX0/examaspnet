using Microsoft.EntityFrameworkCore;
using RoomBooking.Application.DTOs;
using RoomBooking.Domain.Entities;

namespace RoomBooking.Application.Interfaces;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Location> Locations { get; }
    DbSet<Room> Rooms { get; }
    DbSet<Booking> Bookings { get; }
    DbSet<Review> Reviews { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IAuthService
{
    Task RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task ConfirmEmailAsync(string email, string token, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
}

public interface ILocationService
{
    Task<IReadOnlyList<LocationResponse>> GetAllAsync(CancellationToken ct = default);
    Task<LocationResponse> CreateAsync(CreateLocationRequest request, CancellationToken ct = default);
}

public interface IRoomService
{
    Task<PagedResult<RoomResponse>> GetPagedAsync(
        int page,
        int pageSize,
        int? minPlaces,
        decimal? maxPrice,
        bool? canBook,
        int? locationId,
        CancellationToken ct = default
    );
    Task<RoomResponse> CreateAsync(CreateRoomRequest request, CancellationToken ct = default);
}

public interface IBookingService
{
    Task<BookingResponse> CreateAsync(int userId, CreateBookingRequest request, CancellationToken ct = default);
}

public interface IReviewService
{
    Task<ReviewResponse> CreateAsync(int userId, CreateReviewRequest request, CancellationToken ct = default);
}

public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string body, CancellationToken ct = default);
}

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAt) GenerateToken(int userId, string email, string fullName, string role);
}
