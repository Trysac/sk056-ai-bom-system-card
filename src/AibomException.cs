namespace Trysac.AiBomSystemCard;

/// <summary>Base error of the library; <see cref="Code"/> is a stable machine-readable identifier.</summary>
public sealed class AibomException : Exception
{
    /// <summary>Gets the stable error code (for example <c>usage</c>, <c>not_found</c>, <c>invalid_yaml</c>).</summary>
    public string Code { get; }

    /// <summary>Creates a generic error.</summary>
    public AibomException()
        : this("aibom_error", "aibom error")
    {
    }

    /// <summary>Creates a generic error with a message.</summary>
    /// <param name="message">The message.</param>
    public AibomException(string message)
        : this("aibom_error", message)
    {
    }

    /// <summary>Creates a generic error with a message and a cause.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The cause.</param>
    public AibomException(string message, Exception innerException)
        : base(message, innerException)
    {
        Code = "aibom_error";
    }

    /// <summary>Creates an error with a code.</summary>
    /// <param name="code">The stable code.</param>
    /// <param name="message">The message (never more than a short clip of the input).</param>
    public AibomException(string code, string message)
        : base(message)
    {
        Code = code;
    }
}
