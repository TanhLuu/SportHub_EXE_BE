using MediatR;

namespace BidaPlatform.Application.UseCases.Users.ToggleActive;

public record ToggleUserActiveCommand(Guid RequesterId, Guid TargetUserId, bool IsActive) : IRequest;
