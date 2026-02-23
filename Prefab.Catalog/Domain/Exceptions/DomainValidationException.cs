namespace Prefab.Catalog.Domain.Exceptions;

/// <summary>
/// Represents a domain rule violation caused by invalid user input.
/// </summary>
/// <param name="message">Details about the validation failure.</param>
public sealed class DomainValidationException(string message) : DomainException(message);

