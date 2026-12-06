namespace Ventema.Application.Common.Exceptions;

public class NotFoundException(string message) : Exception(message);

public class ForbiddenAccessException(string message) : Exception(message);

public class ConflictException(string message) : Exception(message);

public class UnauthorizedAppException(string message) : Exception(message);
