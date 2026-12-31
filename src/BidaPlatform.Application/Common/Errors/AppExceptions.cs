using System.Net;

namespace BidaPlatform.Application.Common.Errors;

public class BadRequestException : AppException
{
    public BadRequestException(string message)
        : base("BAD_REQUEST", message, HttpStatusCode.BadRequest) { }
}

public class ForbiddenException : AppException
{
    public ForbiddenException(string message = "You are not allowed to perform this action")
        : base("FORBIDDEN", message, HttpStatusCode.Forbidden) { }
}

public class NotFoundException : AppException
{
    public NotFoundException(string message)
        : base("NOT_FOUND", message, HttpStatusCode.NotFound) { }
}

public class ConflictException : AppException
{
    public ConflictException(string message)
        : base("CONFLICT", message, HttpStatusCode.Conflict) { }
}
