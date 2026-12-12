namespace RoomBooking.Domain.Exceptions;

public class NotFoundException(string message) : Exception(message);
public class ConflictException(string message) : Exception(message);
public class BadRequestDomainException(string message) : Exception(message);
