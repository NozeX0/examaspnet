using RoomBooking.Domain.Enums;

namespace RoomBooking.Application.DTOs;

public record RegisterRequest(string FullName, string Email, string Password);
public record LoginRequest(string Email, string Password);
public record AuthResponse(string Token, DateTime ExpiresAt, string Email, string Role);

public record CreateLocationRequest(string Name, string City, string Address, bool IsOpen);
public record LocationResponse(int Id, string Name, string City, string Address, bool IsOpen);

public record CreateRoomRequest(
    string Title,
    string Details,
    RoomKind Kind,
    int PlacesCount,
    decimal PricePerHour,
    int LocationId,
    bool CanBook
);

public record RoomResponse(
    int Id,
    string Title,
    string Details,
    RoomKind Kind,
    int PlacesCount,
    decimal PricePerHour,
    bool CanBook,
    int LocationId,
    string LocationName,
    double AverageScore,
    int ReviewsCount
);

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int Total,
    int TotalPages
);

public record CreateBookingRequest(int RoomId, DateTime StartAt, DateTime EndAt, string? Note);
public record BookingResponse(
    int Id,
    string BookingCode,
    int RoomId,
    string RoomTitle,
    int UserId,
    DateTime StartAt,
    DateTime EndAt,
    double Hours,
    decimal DiscountPercent,
    decimal TotalCost,
    string? Note,
    BookingStatus Status
);

public record CreateReviewRequest(int RoomId, int Score, string Comment);
public record ReviewResponse(int Id, int RoomId, int UserId, string UserName, int Score, string Comment, DateTime CreatedAt);
