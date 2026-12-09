namespace Zalo.Bot.Types;

/// <summary>Represents a Bot API response.</summary>
public class ApiResponse
{
    /// <summary>Gets a value indicating whether the request was successful.</summary>
    [JsonPropertyName("ok")]
    public bool Ok { get; init; }

    /// <summary>Gets the error message.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; init; }

    /// <summary>Gets the error code.</summary>
    [JsonPropertyName("error_code")]
    public int ErrorCode { get; init; }
}

/// <summary>Represents a successful Bot API response with result.</summary>
/// <typeparam name="TResult">Expected type of operation result.</typeparam>
public class ApiResponse<TResult> : ApiResponse
{
    /// <summary>Gets the result object.</summary>
    [JsonPropertyName("result")]
    public TResult? Result { get; init; }
}
