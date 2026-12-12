using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoomBooking.Application.DTOs;
using RoomBooking.Application.Interfaces;

namespace RoomBooking.Api.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController(
    IAuthService authService,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        await registerValidator.ValidateAndThrowAsync(request, ct);
        await authService.RegisterAsync(request, ct);
        return Ok(new { message = "Registration successful. Confirmation code sent to email." });
    }

    [HttpGet("confirm")]
    public async Task<IActionResult> Confirm([FromQuery] string email, [FromQuery] string token, CancellationToken ct)
    {
        await authService.ConfirmEmailAsync(email, token, ct);
        return Ok(new { message = "Confirmed" });
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);
        var result = await authService.LoginAsync(request, ct);
        return Ok(result);
    }
}

[ApiController]
[Route("api/locations")]
public class LocationsController(
    ILocationService locationService,
    IValidator<CreateLocationRequest> createValidator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LocationResponse>>> GetAll(CancellationToken ct)
        => Ok(await locationService.GetAllAsync(ct));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<LocationResponse>> Create([FromBody] CreateLocationRequest request, CancellationToken ct)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);
        var created = await locationService.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }
}

[ApiController]
[Route("api/rooms")]
public class RoomsController(
    IRoomService roomService,
    IValidator<CreateRoomRequest> createValidator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<RoomResponse>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] int? minPlaces = null,
        [FromQuery] decimal? maxPrice = null,
        [FromQuery] bool? canBook = null,
        [FromQuery] int? locationId = null,
        CancellationToken ct = default)
        => Ok(await roomService.GetPagedAsync(page, pageSize, minPlaces, maxPrice, canBook, locationId, ct));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<RoomResponse>> Create([FromBody] CreateRoomRequest request, CancellationToken ct)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);
        var created = await roomService.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }
}

[ApiController]
[Route("api/bookings")]
[Authorize]
public class BookingsController(
    IBookingService bookingService,
    IValidator<CreateBookingRequest> createValidator) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<BookingResponse>> Create([FromBody] CreateBookingRequest request, CancellationToken ct)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var created = await bookingService.CreateAsync(userId, request, ct);
        return Ok(created);
    }
}

[ApiController]
[Route("api/reviews")]
[Authorize]
public class ReviewsController(
    IReviewService reviewService,
    IValidator<CreateReviewRequest> createValidator) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ReviewResponse>> Create([FromBody] CreateReviewRequest request, CancellationToken ct)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var created = await reviewService.CreateAsync(userId, request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }
}
