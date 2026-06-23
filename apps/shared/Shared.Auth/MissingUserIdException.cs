namespace Shared.Auth;

/// <summary>
/// The request is authenticated but carries no user id (no JWT <c>sub</c> claim) — an invalid identity.
/// Thrown by <see cref="ICurrentUser.GetUserId"/> and mapped to HTTP 401 by
/// <see cref="MissingUserIdExceptionHandler"/> (registered via <c>AddPlatformAuth</c>).
/// </summary>
public sealed class MissingUserIdException()
    : Exception("The authenticated request has no user id.");
