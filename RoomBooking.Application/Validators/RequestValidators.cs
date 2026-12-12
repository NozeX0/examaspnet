using FluentValidation;
using RoomBooking.Application.DTOs;

namespace RoomBooking.Application.Validators;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6).MaximumLength(100);
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class CreateLocationRequestValidator : AbstractValidator<CreateLocationRequest>
{
    public CreateLocationRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.City).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(200);
    }
}

public class CreateRoomRequestValidator : AbstractValidator<CreateRoomRequest>
{
    public CreateRoomRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Details).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.PlacesCount).GreaterThan(0).LessThanOrEqualTo(500);
        RuleFor(x => x.PricePerHour).GreaterThan(0).LessThanOrEqualTo(100000);
        RuleFor(x => x.LocationId).GreaterThan(0);
    }
}

public class CreateBookingRequestValidator : AbstractValidator<CreateBookingRequest>
{
    public CreateBookingRequestValidator()
    {
        RuleFor(x => x.RoomId).GreaterThan(0);
        RuleFor(x => x.EndAt).GreaterThan(x => x.StartAt)
            .WithMessage("EndAt must be greater than StartAt.");
        RuleFor(x => x).Must(x => (x.EndAt - x.StartAt).TotalMinutes >= 30)
            .WithMessage("Minimum booking duration is 30 minutes.");
        RuleFor(x => x.Note).MaximumLength(300);
    }
}

public class CreateReviewRequestValidator : AbstractValidator<CreateReviewRequest>
{
    public CreateReviewRequestValidator()
    {
        RuleFor(x => x.RoomId).GreaterThan(0);
        RuleFor(x => x.Score).InclusiveBetween(1, 5)
            .WithMessage("Score must be between 1 and 5.");
        RuleFor(x => x.Comment).NotEmpty().MaximumLength(500)
            .WithMessage("Comment is required.");
    }
}
