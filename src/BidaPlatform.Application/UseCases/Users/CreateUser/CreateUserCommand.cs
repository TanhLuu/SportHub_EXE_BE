using MediatR;

namespace BidaPlatform.Application.UseCases.Users.CreateUser;

/// <summary>A manager adds a staff member to their own venue.</summary>
public record CreateUserCommand(Guid CreatorUserId, string Email, string FullName) : IRequest;
