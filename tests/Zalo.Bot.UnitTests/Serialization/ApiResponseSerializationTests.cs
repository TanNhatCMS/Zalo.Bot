namespace Zalo.Bot.UnitTests.Serialization;

public class ApiResponseSerializationTests
{
    [Fact]
    public void Should_Deserialize_Successful_ApiResponse_With_Value_Type()
    {
        const string json = """
        {
            "ok": true,
            "result": true
        }
        """;

        ApiResponse<bool>? apiResponse = JsonSerializer.Deserialize<ApiResponse<bool>>(json, JsonBotAPI.Options);

        Assert.NotNull(apiResponse);
        Assert.True(apiResponse.Ok);
        Assert.True(apiResponse.Result);
    }

    [Fact]
    public void Should_Deserialize_Successful_ApiResponse_With_Reference_Type()
    {
        const string json = """
        {
            "ok": true,
            "result": {
                "id": "bot-1",
                "display_name": "Test Bot",
                "account_name": "bot.test",
                "account_type": "BASIC",
                "can_join_groups": true
            }
        }
        """;

        ApiResponse<User>? apiResponse = JsonSerializer.Deserialize<ApiResponse<User>>(json, JsonBotAPI.Options);

        Assert.NotNull(apiResponse);
        Assert.True(apiResponse.Ok);
        Assert.NotNull(apiResponse.Result);
        Assert.Equal("bot-1", apiResponse.Result.Id);
        Assert.Equal("Test Bot", apiResponse.Result.DisplayName);
        Assert.Equal("bot.test", apiResponse.Result.AccountName);
        Assert.Equal("BASIC", apiResponse.Result.AccountType);
        Assert.True(apiResponse.Result.CanJoinGroups);
    }

    [Fact]
    public void Should_Deserialize_Failed_ApiResponse()
    {
        const string json = """
        {
            "ok": false,
            "description": "Test error description",
            "error_code": 400
        }
        """;

        ApiResponse<User>? apiResponse = JsonSerializer.Deserialize<ApiResponse<User>>(json, JsonBotAPI.Options);

        Assert.NotNull(apiResponse);
        Assert.False(apiResponse.Ok);
        Assert.Null(apiResponse.Result);
        Assert.Equal(400, apiResponse.ErrorCode);
        Assert.Equal("Test error description", apiResponse.Description);
    }

    [Fact]
    public void Should_Deserialize_ApiResponse_Via_SourceGeneratedContext()
    {
        const string json = """
        {
            "ok": false,
            "description": "Rate limited",
            "error_code": 429
        }
        """;

        ApiResponse? apiResponse = JsonSerializer.Deserialize(json, JsonBotSerializerContext.Default.ApiResponse);

        Assert.NotNull(apiResponse);
        Assert.False(apiResponse.Ok);
        Assert.Equal(429, apiResponse.ErrorCode);
        Assert.Equal("Rate limited", apiResponse.Description);
    }
}
