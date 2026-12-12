using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using RoomBooking.Application.DTOs;
using RoomBooking.Application.Interfaces;
using RoomBooking.Domain.Entities;
using RoomBooking.Domain.Exceptions;
using RoomBooking.Infrastructure.Data;

namespace RoomBooking.Infrastructure.Services;

public class JwtOptions
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "RoomBookingApi";
    public string Audience { get; set; } = "RoomBookingClient";
    public int ExpiresMinutes { get; set; } = 120;
}

public class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public bool EnableSsl { get; set; } = true;
}

public class JwtTokenGenerator(IOptions<JwtOptions> options) : IJwtTokenGenerator
{
    public (string Token, DateTime ExpiresAt) GenerateToken(int userId, string email, string fullName, string role)
    {
        var jwt = options.Value;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTime.UtcNow.AddMinutes(jwt.ExpiresMinutes);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Name, fullName),
            new Claim(ClaimTypes.Role, role)
        };

        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds
        );

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}

public class SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(string toEmail, string subject, string body, CancellationToken ct = default)
    {
        var s = options.Value;
        logger.LogInformation("EMAIL TO {Email} | {Subject} | {Body}", toEmail, subject, body);

        if (string.IsNullOrWhiteSpace(s.Host) || s.User.Contains("your-email"))
            return;

        using var client = new SmtpClient(s.Host, s.Port)
        {
            EnableSsl = s.EnableSsl,
            Credentials = new NetworkCredential(s.User, s.Password)
        };

        using var message = new MailMessage(s.From, toEmail, subject, body);
        await client.SendMailAsync(message, ct);
    }
}

public class AuthService(BookingDbContext db, IJwtTokenGenerator jwtGenerator, IEmailSender emailSender) : IAuthService
{
    public async Task RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("User with this email already exists.");

        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = "User",
            IsEmailConfirmed = false,
            EmailConfirmationCode = code,
            ConfirmationCodeExpiresAt = DateTime.UtcNow.AddHours(24)
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        await emailSender.SendAsync(
            user.Email,
            "Confirm your RoomBooking account",
            $"Your confirmation code: {code}",
            ct
        );
    }

    public async Task ConfirmEmailAsync(string email, string token, CancellationToken ct = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct)
            ?? throw new NotFoundException("User not found.");

        if (user.IsEmailConfirmed)
            return;

        if (string.IsNullOrWhiteSpace(user.EmailConfirmationCode) ||
            !string.Equals(user.EmailConfirmationCode, token.Trim(), StringComparison.OrdinalIgnoreCase) ||
            (user.ConfirmationCodeExpiresAt.HasValue && user.ConfirmationCodeExpiresAt.Value < DateTime.UtcNow))
        {
            throw new ConflictException("Invalid confirmation code.");
        }

        user.IsEmailConfirmed = true;
        user.EmailConfirmationCode = null;
        user.ConfirmationCodeExpiresAt = null;
        await db.SaveChangesAsync(ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct)
            ?? throw new BadRequestDomainException("Invalid email or password.");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new BadRequestDomainException("Invalid email or password.");

        if (!user.IsEmailConfirmed)
            throw new BadRequestDomainException("Email is not confirmed.");

        var (token, expiresAt) = jwtGenerator.GenerateToken(user.Id, user.Email, user.FullName, user.Role);
        return new AuthResponse(token, expiresAt, user.Email, user.Role);
    }
}
