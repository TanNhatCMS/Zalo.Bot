using System.Collections;

namespace Zalo.Bot.UnitTests;

/// <summary>ChatId tests including string/numeric preservation and JSON serialization
/// (Zalo Bot API expects chat_id as a string).</summary>
public class ChatIdTests
{
    [Fact]
    public void Should_Throw_On_Null_String()
    {
        Assert.Throws<ArgumentNullException>(() => new ChatId((string)null!));
    }

    [Theory]
    [InlineData(123L)]
    [InlineData(123123412123341234L)]
    public void Should_Create_ChatId_From_Value(long identifier)
    {
        ChatId chatId = new(identifier);

        Assert.Null(chatId.Username);
        Assert.Equal(identifier, chatId.Identifier);
    }

    [Theory]
    [InlineData("123", 123L)]
    [InlineData("123123412123341234", 123123412123341234L)]
    public void Should_Create_ChatId_From_Numeric_String_Value(string identifier, long identifierValue)
    {
        ChatId chatId = new(identifier);

        Assert.Null(chatId.Username);
        Assert.Equal(identifierValue, chatId.Identifier);
    }

    [Theory]
    [InlineData("@valid_username")]
    [InlineData("6ede9afa66b88fe6d6a9")]
    [InlineData("abc-def")]
    public void Should_Create_ChatId_From_Raw_String(string identifier)
    {
        ChatId chatId = new(identifier);

        Assert.Equal(identifier, chatId.Username);
        Assert.Null(chatId.Identifier);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("123123412123341234")]
    [InlineData("@valid_username")]
    [InlineData("6ede9afa66b88fe6d6a9")]
    public void Should_Convert_ChatId_With_String_Value_ToString(string identifier)
    {
        ChatId chatId = new(identifier);

        Assert.Equal(identifier, chatId.ToString());
    }

    [Theory]
    [InlineData(123L, "123")]
    [InlineData(123123412123341234L, "123123412123341234")]
    public void Should_Convert_ChatId_ToString(long identifier, string identifierValue)
    {
        ChatId chatId = new(identifier);

        Assert.Equal(identifierValue, chatId.ToString());
    }

    [Theory]
    [InlineData(123L)]
    [InlineData(123123412123341234L)]
    public void Should_Be_Equal_ChatId_Identifier_To_Long_Value(long identifier)
    {
        ChatId chatId = new(identifier);

        Assert.True(chatId.Equals(identifier));
        Assert.False(identifier.Equals(chatId));
        Assert.True(chatId == identifier);
        Assert.True(identifier == chatId);
    }

    [Theory]
    [InlineData("123", 123L)]
    [InlineData("123123412123341234", 123123412123341234L)]
    public void Should_Be_Equal_ChatId_Identifier_To_Value(string identifier, long identifierValue)
    {
        ChatId chatId = new(identifier);

        Assert.True(chatId.Equals(identifierValue));
        Assert.False(identifierValue.Equals(chatId));
        Assert.True(chatId == identifierValue);
        Assert.True(identifierValue == chatId);
    }

    [Theory]
    [InlineData("@valid_username")]
    [InlineData("abc-def")]
    public void Should_Be_Equal_ChatId_Username_To_Identifier(string identifier)
    {
        ChatId chatId = new(identifier);

        Assert.True(chatId.Equals(identifier));
        Assert.True(chatId == identifier);
        Assert.True(identifier == chatId);
    }

    [Fact]
    public void Should_Compare_By_Value_And_Compute_Matching_HashCode()
    {
        ChatId a = 42;
        ChatId b = "42";
        ChatId other = "abc";

        Assert.True(a.Equals(b));
        Assert.True(a.Equals((object)b));
        Assert.False(a.Equals((object)"42"));
        Assert.True(a == b);
        Assert.True(a != other);
        Assert.False(a == null!);
        Assert.False(a.Equals(null));
        Assert.Equal(b.GetHashCode(), a.GetHashCode());
    }

    [Fact]
    public void Should_Convert_Implicitly_From_Long_String_And_User()
    {
        ChatId fromLong = 7L;
        ChatId fromString = "7";
        ChatId? fromUser = new User { Id = "99" };
        ChatId? fromNullUser = (User?)null;

        Assert.Equal(fromString, fromLong);
        Assert.NotNull(fromUser);
        Assert.Equal("99", fromUser.ToString());
        Assert.Null(fromNullUser);
    }

    [Theory]
    [ClassData(typeof(ChatIdTestData))]
    public void Should_Compare_ChatId_With_Equals_Operator(ChatId id1, ChatId id2, bool result)
    {
        Assert.Equal(result, id1 == id2);
    }

    [Fact]
    public void Serialize_Writes_Numeric_Ids_As_Strings()
    {
        Assert.Equal("\"123456789012\"", JsonSerializer.Serialize<ChatId?>(new ChatId(123456789012L)));
        Assert.Equal("\"5\"", JsonSerializer.Serialize<ChatId?>(new ChatId(5)));
    }

    [Fact]
    public void Serialize_Writes_Raw_String_Ids_As_Is()
    {
        Assert.Equal("\"abc-def\"", JsonSerializer.Serialize<ChatId?>(new ChatId("abc-def")));
        Assert.Equal("\"@h\"", JsonSerializer.Serialize<ChatId?>(new ChatId("@h")));
    }

    [Fact]
    public void Serialize_Writes_Null()
    {
        Assert.Equal("null", JsonSerializer.Serialize<ChatId?>(null));
    }

    [Fact]
    public void Deserialize_Reads_String_And_Numeric_Ids()
    {
        ChatId? strId = JsonSerializer.Deserialize<ChatId?>("\"abc-def\"");
        ChatId? handleId = JsonSerializer.Deserialize<ChatId>("\"@h\"");
        ChatId? numId = JsonSerializer.Deserialize<ChatId?>("123");
        ChatId? numId2 = JsonSerializer.Deserialize<ChatId>("12");

        Assert.NotNull(strId);
        Assert.Equal("abc-def", strId.Username);
        Assert.NotNull(handleId);
        Assert.Equal("@h", handleId.Username);
        Assert.NotNull(numId);
        Assert.Equal(123L, numId.Identifier);
        Assert.NotNull(numId2);
        Assert.Equal(12L, numId2.Identifier);
    }

    [Fact]
    public void RoundTrips_Numeric_Id()
    {
        string json = JsonSerializer.Serialize<ChatId?>(new ChatId(42));

        Assert.Equal(new ChatId(42), JsonSerializer.Deserialize<ChatId?>(json));
    }
}

public class ChatIdTestData : IEnumerable<object[]>
{
    public IEnumerator<object[]> GetEnumerator()
    {
        yield return [new ChatId(0), new ChatId(0), true];
        yield return [new ChatId(50), new ChatId(50), true];
        yield return [new ChatId(100), new ChatId(50), false];
        yield return [new ChatId("@user"), new ChatId("@user"), true];
        yield return [new ChatId("@user"), new ChatId("@USER"), false];
        yield return [new ChatId(50), new ChatId("@user"), false];
        yield return [new ChatId(50), new ChatId("@50"), false];
        yield return [new ChatId(50), new ChatId("50"), true];
        yield return [new ChatId(50), null!, false];
        yield return [null!, new ChatId(50), false];
        yield return [null!, null!, true];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
