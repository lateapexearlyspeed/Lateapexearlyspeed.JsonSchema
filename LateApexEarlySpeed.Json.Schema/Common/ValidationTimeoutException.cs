namespace LateApexEarlySpeed.Json.Schema.Common;

/// <summary>
/// The exception that is thrown when a validation operation exceeds its time-out interval.
/// </summary>
public class ValidationTimeoutException : TimeoutException
{
    public ValidationTimeoutException(string message, TimeSpan validationTimeout) : base(message)
    {
        ValidationTimeout = validationTimeout;
    }

    /// <summary>
    /// Gets the time-out interval for a validation.
    /// </summary>
    /// <returns>The time-out interval.</returns>
    public TimeSpan ValidationTimeout { get; }
}