namespace XISOStudio.Models;

/// <summary>
/// Describes an expected automatic-update failure (network, checksum, disk space, permissions,
/// unsupported package, and similar environmental conditions) whose message can be shown to the user.
/// </summary>
public sealed class UpdateException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="UpdateException"/> class.</summary>
    public UpdateException()
        : base("An automatic update error occurred.")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="UpdateException"/> class.</summary>
    /// <param name="message">Actionable description of the failure.</param>
    public UpdateException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="UpdateException"/> class.</summary>
    /// <param name="message">Actionable description of the failure.</param>
    /// <param name="innerException">Underlying exception that caused the failure.</param>
    public UpdateException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
