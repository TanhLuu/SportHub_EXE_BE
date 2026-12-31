using MediatR;
using BidaPlatform.Domain.Interfaces;
using BidaPlatform.Domain.Enums;

namespace BidaPlatform.Application.UseCases.Users.UpdateUser;

public class UpdateProfileHandler
    : IRequestHandler<UpdateProfileCommand>
{
    private readonly IUserRepository _userRepo;

    public UpdateProfileHandler(IUserRepository userRepo)
    {
        _userRepo = userRepo;
    }

    public async Task Handle(
        UpdateProfileCommand request,
        CancellationToken ct)
    {
        if (request.Role == UserRole.SuperAdmin.ToString())
            throw new ForbiddenException(
                "SuperAdmin không được phép sửa thông tin cá nhân ở endpoint này");

        var user = await _userRepo
            .GetByIdAsync(request.UserId, ct)
            ?? throw new ForbiddenException("User không tồn tại");

        if (!user.IsActive)
            throw new ForbiddenException("Tài khoản đã bị khóa");

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            if (await _userRepo.EmailExistsAsync(request.Email, user.Id, ct))
                throw new ConflictException("Email đã tồn tại");

            user.Email = request.Email;
        }

        if (!string.IsNullOrWhiteSpace(request.FullName))
        {
            user.FullName = request.FullName;
        }

        user.UpdatedAt = DateTime.UtcNow;

        await _userRepo.SaveChangesAsync(ct);
    }
}
