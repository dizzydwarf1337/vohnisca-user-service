using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Domain.Common;

/// <summary>
/// Something said to a person as data: a code the client has a phrase for in each language, the phrase's arguments, and
/// the English text for whoever has none. The wire is { "code", "args", "text" }, one form for refusals and the table's log,
/// so the services keep this file the same.
/// </summary>
[JsonConverter(typeof(MessageArgConverter<Message>))]
public sealed record Message(string? Code, string Text, IReadOnlyDictionary<string, MessageArg>? Args = null) : MessageArg
{
    // $"{name:target} is out of range ({feet:feet} ft)": the English text and the args by the name after the colon.
    public static Message Of(string code, MessageText text) => new(code, text.ToString(), text.Args);

    // Text with nothing put in is a string to the compiler, never a MessageText.
    public static Message Of(string code, string text) => new(code, text);

    // Text nobody has given a code yet: the client shows it as it is.
    [return: NotNullIfNotNull(nameof(text))]
    public static implicit operator Message?(string? text) => text is null ? null : new(null, text);

    // A line put together piece by piece. The English is glued as it is; the client puts the spaces between the parts itself.
    public static Message operator +(Message left, Message right)
        => left.Text.Length == 0 ? right : right.Text.Length == 0 ? left : Joined("log.join", "", [left, right]);

    // Several lines said at once.
    public static Message Lines(IReadOnlyList<Message> lines) => lines.Count == 1 ? lines[0] : Joined("log.lines", "\n", lines);

    private static Message Joined(string code, string between, IReadOnlyList<Message> pieces)
        => new(code, string.Join(between, pieces), new Dictionary<string, MessageArg>
        {
            ["parts"] = new ListArg(pieces.SelectMany(p => p.Code == code && p.Args?["parts"] is ListArg inner ? inner.Items : [p]).ToList()),
        });
}

/// <summary>What a message may carry, and nothing else: a number, text a person wrote, a name, a term, a message, a list of these.</summary>
[JsonConverter(typeof(MessageArgConverter<MessageArg>))]
public abstract record MessageArg
{
    private protected MessageArg() { }

    // How the English text says it.
    public abstract string Text { get; init; }

    public sealed override string ToString() => Text;

    public static implicit operator MessageArg(int value) => new NumberArg(value);
    public static implicit operator MessageArg(decimal value) => new NumberArg(value);
    public static implicit operator MessageArg(double value) => new NumberArg((decimal)value);
    // No text is no arg, as with a Message: a reason that isn't there mustn't look like one.
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator MessageArg?(string? value) => value is null ? null : new TextArg(value);
    public static implicit operator MessageArg(MessageArg[] items) => new ListArg(items);
}

public sealed record NumberArg(decimal Value) : MessageArg
{
    public override string Text { get; init; } = Value.ToString(CultureInfo.InvariantCulture);
}

// As a person wrote it: the client shows it untouched. An English word of ours is a Term or a Message.
public sealed record TextArg(string Text) : MessageArg;

public sealed record ListArg(IReadOnlyList<MessageArg> Items) : MessageArg
{
    public override string Text { get; init; } = string.Join(", ", Items);
}

/// <summary>
/// The name of a record or of a creature on the table. CatalogKey: only of a catalog's record under its own name, the client
/// translates it; NameNumber: the 2 of "Orc 2". TokenId stays in memory (who may see the name is decided by it): no JSON has it.
/// </summary>
[JsonConverter(typeof(MessageArgConverter<NameRef>))]
public sealed record NameRef(string Name, string? CatalogKey = null, int? NameNumber = null, Guid? TokenId = null) : MessageArg
{
    public override string Text { get; init; } = Name;
}

// A word of the rules by its key in the client's game dictionary ("damageType.fire"); read back from JSON it has no English text but the key.
public sealed record Term(string Key, string Text) : MessageArg
{
    // DamageType.Fire: "damageType.fire". The dictionary has to have the value: it doesn't have every enum whole.
    public static Term Of(string group, Enum value) => new($"{group}.{JsonNamingPolicy.CamelCase.ConvertName(value.ToString())}", value.ToString());
}

/// <summary>
/// The text of a message and its args out of one interpolated string. Every hole is named: one without a name doesn't compile,
/// so a reason put into a longer text can't lose its code unseen.
/// </summary>
[InterpolatedStringHandler]
public readonly struct MessageText
{
    private readonly StringBuilder _text;
    private readonly Dictionary<string, MessageArg> _args;

    public MessageText(int literalLength, int formattedCount)
    {
        _text = new StringBuilder(literalLength);
        _args = new Dictionary<string, MessageArg>(formattedCount);
    }

    public IReadOnlyDictionary<string, MessageArg> Args => _args;

    public void AppendLiteral(string text) => _text.Append(text);

    // Nothing in a hole reads as empty text. The arg stays: the client's phrase for the code asks for it by name.
    public void AppendFormatted(MessageArg? value, string format)
    {
        _text.Append(value?.Text);
        _args[format] = value ?? new TextArg(string.Empty);
    }

    public override string ToString() => _text.ToString();
}

// By hand, so the names are the wire's under any options of the serializer: the same args go through JSON-RPC, the bus and Redis.
public sealed class MessageArgConverter<T> : JsonConverter<T> where T : MessageArg
{
    public override T Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        => Of(JsonElement.ParseValue(ref reader)) as T ?? throw new JsonException($"Not a {typeof(T).Name}");

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => Write(writer, value);

    private static MessageArg Of(JsonElement json) => json.ValueKind switch
    {
        JsonValueKind.Number => json.GetDecimal(),
        JsonValueKind.String => json.GetString()!,
        JsonValueKind.Array => json.EnumerateArray().Select(Of).ToArray(),
        JsonValueKind.Object when Text(json, "term") is { } term => new Term(term, term),
        JsonValueKind.Object when Text(json, "text") is { } text => new Message(Text(json, "code"), text,
            json.TryGetProperty("args", out var args) && args.ValueKind == JsonValueKind.Object
                ? args.EnumerateObject().ToDictionary(a => a.Name, a => Of(a.Value)) : null),
        JsonValueKind.Object when Text(json, "name") is { } name => new NameRef(name, Text(json, "catalogKey"),
            json.TryGetProperty("nameNumber", out var number) && number.ValueKind == JsonValueKind.Number ? number.GetInt32() : null),
        _ => throw new JsonException("Not an argument of a message"),
    };

    private static string? Text(JsonElement json, string name)
        => json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static void Write(Utf8JsonWriter writer, MessageArg value)
    {
        switch (value)
        {
            case NumberArg number:
                writer.WriteNumberValue(number.Value);
                break;
            case ListArg list:
                writer.WriteStartArray();
                foreach (var item in list.Items) Write(writer, item);
                writer.WriteEndArray();
                break;
            case NameRef name:
                writer.WriteStartObject();
                writer.WriteString("name", name.Name);
                if (name.CatalogKey is { } key) writer.WriteString("catalogKey", key);
                if (name.NameNumber is { } which) writer.WriteNumber("nameNumber", which);
                writer.WriteEndObject();
                break;
            case Term term:
                writer.WriteStartObject();
                writer.WriteString("term", term.Key);
                writer.WriteEndObject();
                break;
            case Message message:
                writer.WriteStartObject();
                if (message.Code is { } code) writer.WriteString("code", code);
                if (message.Args is { Count: > 0 } args)
                {
                    writer.WriteStartObject("args");
                    foreach (var (named, arg) in args)
                    {
                        writer.WritePropertyName(named);
                        Write(writer, arg);
                    }
                    writer.WriteEndObject();
                }
                writer.WriteString("text", message.Text);
                writer.WriteEndObject();
                break;
            default:
                writer.WriteStringValue(value.Text);
                break;
        }
    }
}
