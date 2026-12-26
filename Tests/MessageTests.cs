using System.Text.Json;
using Domain.Common;

namespace Tests;

// What a refusal and the table's log are said with (Message): the text and the args of one expression, and the JSON the client reads.
public class MessageTests
{
    private enum DamageType { Fire }
    private enum EffectTarget { MaxHP }

    private static Message Again(Message message) => JsonSerializer.Deserialize<Message>(JsonSerializer.Serialize(message))!;

    [Fact]
    public void OneExpression_IsTheTextAndTheArgs()
    {
        var orc = new NameRef("Orc 2", "npc.orc", 2, Guid.NewGuid());
        var feet = 45;
        var message = Message.Of("table.too-far", $"{orc:target} is out of range ({feet:feet} ft, {30:maxFeet} ft at most)");

        Assert.Equal("Orc 2 is out of range (45 ft, 30 ft at most)", message.Text);
        Assert.Equal("""{"code":"table.too-far","args":{"target":{"name":"Orc 2","catalogKey":"npc.orc","nameNumber":2},"feet":45,"maxFeet":30},"text":"Orc 2 is out of range (45 ft, 30 ft at most)"}""",
            JsonSerializer.Serialize(message));
    }

    [Fact]
    public void EveryKindOfArg_ComesBackTheSame()
    {
        var why = Message.Of("item.broken", $"broken by {Term.Of("damageType", DamageType.Fire):by}");
        MessageArg[] both = [new NameRef("Лира"), why, "2024-05-06T10:00:00Z", 2.50m];
        var message = Message.Of("common.with-reason", $"{"Меч \"Зари\"":subject}: {why:reason}; {both:all}; {0.5:half}");

        Assert.Equal("Меч \"Зари\": broken by Fire; Лира, broken by Fire, 2024-05-06T10:00:00Z, 2.50; 0.5", message.Text);
        var json = JsonSerializer.Serialize(message);
        var back = Again(message);
        Assert.Equal(json, JsonSerializer.Serialize(back));
        Assert.Contains("""{"term":"damageType.fire"}""", json);
        Assert.Contains("2.50", json);
        Assert.Equal("effectTarget.maxHP", Term.Of("effectTarget", EffectTarget.MaxHP).Key);
        Assert.Equal("item.broken", Assert.IsType<Message>(back.Args!["reason"]).Code);
        Assert.Equal(4, Assert.IsType<ListArg>(back.Args["all"]).Items.Count);
        Assert.Equal(new NameRef("Лира"), Assert.IsType<ListArg>(back.Args["all"]).Items[0]);
    }

    [Fact]
    public void TextWithNothingPutIn_TakesTheOtherOf()
    {
        const string who = "Orc";
        Assert.Null(Message.Of("a.b", "Plain").Args);
        // A constant interpolation is a string as well: a hole without a name compiles only when it is a constant.
        Assert.Null(Message.Of("a.b", $"{who} is here").Args);
        Assert.Equal("""{"code":"a.b","text":"Plain"}""", JsonSerializer.Serialize(Message.Of("a.b", "Plain")));
        var error = DomainError.Of("a.b", "Plain", 409);
        Assert.Equal(("a.b", 409, "Plain"), (error.ErrorCode, error.Code, error.Message));
        var named = DomainError.Of("a.b", $"{who:who} is here");
        Assert.Equal(("Orc is here", 400, "Orc"), (named.Message, named.Code, named.Args!["who"].Text));
    }

    // Without a code: a piece of the log nobody has named yet. The names are the wire's whatever the options.
    [Fact]
    public void AMessageWithoutACode_AndOptionsOfAnotherCase()
    {
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseUpper, WriteIndented = false };
        Assert.Equal("""{"text":"hm"}""", JsonSerializer.Serialize(new Message(null, "hm"), options));
        Assert.Null(Again(new Message(null, "hm")).Code);
        Assert.Null(JsonSerializer.Deserialize<Message?>("null"));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Message>("""{"name":"Orc"}"""));
    }

    [Fact]
    public void AnArgNeverHasTheTokensId()
    {
        var id = Guid.NewGuid();
        Assert.DoesNotContain(id.ToString(), JsonSerializer.Serialize(Message.Of("a.b", $"{new NameRef("Orc", TokenId: id):who}")));
        Assert.DoesNotContain(id.ToString(), JsonSerializer.Serialize(new NameRef("Orc", TokenId: id)));
    }
}
