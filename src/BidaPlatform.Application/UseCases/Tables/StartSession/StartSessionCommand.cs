using MediatR;

namespace BidaPlatform.Application.UseCases.Tables.StartSession;

public record StartSessionCommand(Guid ActorUserId, Guid TableId) : IRequest;
