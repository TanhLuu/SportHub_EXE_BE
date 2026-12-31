using MediatR;

namespace BidaPlatform.Application.UseCases.Tables.DeleteTable;

public record DeleteTableCommand(Guid ActorUserId, Guid TableId) : IRequest;
