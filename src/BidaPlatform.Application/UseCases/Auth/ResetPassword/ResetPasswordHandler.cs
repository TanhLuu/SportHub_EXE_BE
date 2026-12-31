using BidaPlatform.Domain.Enums;
using MediatR;
using BidaPlatform.Domain.Interfaces;

namespace BidaPlatform.Application.UseCases.Auth.ResetPassword;

public class ResetPasswordHandler : IRequestHandler<ResetPasswordCommand>
{
    private readonly IAuthTokenRepository _tokenRepo;

    public ResetPasswordHandler(
        IAuthTokenRepository tokenRepo)
    {
        _tokenRepo = tokenRepo;
    }

    public async Task Handle(
    ResetPasswordCommand request,
    CancellationToken ct)
    {
        var tokenEntity =
            await _tokenRepo.GetActiveTokenAsync(request.Token, AuthTokenType.PasswordReset, ct);

        if (tokenEntity == null ||
            tokenEntity.RefreshTokenExpiresAt < DateTime.UtcNow)
            throw new BadRequestException("Reset token không hợp lệ");

        var user = tokenEntity.User
            ?? throw new BadRequestException("Reset token không hợp lệ");

        // 🔐 Update password
        user.Password = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

        // Ends every session, including this reset token.
        foreach (var token in user.AuthTokens)
            token.IsRevoked = true;

        await _tokenRepo.SaveChangeAsync(ct);
    }

}
