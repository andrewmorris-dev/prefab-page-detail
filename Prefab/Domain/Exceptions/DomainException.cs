namespace Prefab.Domain.Exceptions;

/// <summary>
/// Root of all domain‐rule violations.
/// </summary>
public class DomainException(string message) : Exception(message);