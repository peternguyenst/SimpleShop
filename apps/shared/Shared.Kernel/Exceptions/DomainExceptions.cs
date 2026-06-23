namespace Shared.Kernel;

/// <summary>A requested resource does not exist. Maps to HTTP 404 (see Shared.Telemetry.DomainExceptionHandler).</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>
/// A request conflicts with current state — e.g. a violated domain invariant (stock below zero).
/// Maps to HTTP 409.
/// </summary>
public sealed class ConflictException(string message) : Exception(message);
