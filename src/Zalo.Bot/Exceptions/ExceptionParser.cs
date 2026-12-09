namespace Zalo.Bot.Exceptions;

/// <summary>Parses unsuccessful responses from Zalo Bot API to make specific exceptions.</summary>
public interface IExceptionParser
{
    /// <summary>Parses an unsuccessful API response and constructs a specific <see cref="ApiRequestException"/> out of it.</summary>
    /// <param name="apiResponse"><see cref="ApiResponse"/> with an error.</param>
    ApiRequestException Parse(ApiResponse apiResponse);
}

/// <summary>Default implementation of <see cref="IExceptionParser"/> that delegates to <see cref="ZaloSdkErrorTaxonomy.CreateException(int, string?)"/>.</summary>
public class DefaultExceptionParser : IExceptionParser
{
    /// <inheritdoc/>
    public ApiRequestException Parse(ApiResponse apiResponse)
    {
        ArgumentNullException.ThrowIfNull(apiResponse);
        return ZaloSdkErrorTaxonomy.CreateException(apiResponse.ErrorCode, apiResponse.Description);
    }
}
