using System.Net;
using BidaPlatform.Application.Common.Security;
using BidaPlatform.Domain.Entities;
using BidaPlatform.Domain.Enums;
using BidaPlatform.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace BidaPlatform.Application.Services;

/// <summary>Creates Manager and Staff accounts and emails their temporary password.</summary>
public class AccountService
{
    private readonly IUserRepository _users;
    private readonly IVenueRepository _venues;
    private readonly IEmailService _email;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AccountService> _logger;

    public AccountService(
        IUserRepository users,
        IVenueRepository venues,
        IEmailService email,
        IUnitOfWork unitOfWork,
        ILogger<AccountService> logger)
    {
        _users = users;
        _venues = venues;
        _email = email;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public Task<User> CreateForVenueAsync(
        Guid venueId, UserRole role, string email, string fullName, string intro, CancellationToken ct)
        => CreateAsync(venueId, newVenue: null, role, email, fullName, intro, ct);

    public Task<User> CreateWithNewVenueAsync(
        Venue venue, string email, string fullName, string intro, CancellationToken ct)
        => CreateAsync(venue.Id, venue, UserRole.Manager, email, fullName, intro, ct);

    private async Task<User> CreateAsync(
        Guid venueId, Venue? newVenue, UserRole role,
        string email, string fullName, string intro, CancellationToken ct)
    {
        if (await _users.EmailExistsAsync(email, ct: ct))
            throw new ConflictException("Email đã tồn tại");

        var password = PasswordGenerator.Generate();
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            Password = BCrypt.Net.BCrypt.HashPassword(password),
            FullName = fullName,
            Role = role.ToString(),
            VenueId = venueId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // The email carries the only copy of the password, so the account and the venue
        // are kept only when the email was sent.
        await _unitOfWork.BeginTransactionAsync(ct);

        try
        {
            // Venue and manager reference each other: venue first, then its manager.
            if (newVenue is not null)
            {
                await _venues.AddAsync(newVenue, ct);
                await _venues.SaveChangesAsync(ct);
            }

            await _users.AddAsync(user, ct);
            await _users.SaveChangesAsync(ct);

            if (newVenue is not null)
                newVenue.PrimaryManagerId = user.Id;

            await _email.SendAsync(
                email,
                "Tài khoản BidaPlatform của bạn",
                $"""
                Xin chào {fullName},

                {intro}

                Thông tin đăng nhập:
                - Email: {email}
                - Mật khẩu tạm thời: {password}

                Vui lòng đăng nhập và đổi mật khẩu ngay.

                --
                BidaPlatform System
                """);

            await _unitOfWork.CommitAsync(ct);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackAsync(ct);
            _logger.LogError(ex, "Could not create the account");

            throw new AppException(
                "ACCOUNT_NOT_CREATED",
                "Không thể tạo tài khoản lúc này, vui lòng thử lại sau",
                HttpStatusCode.ServiceUnavailable);
        }

        return user;
    }
}
