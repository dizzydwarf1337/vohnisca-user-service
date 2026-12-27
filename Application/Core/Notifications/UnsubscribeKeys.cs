using System.Buffers;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Application.Core.Notifications;

// The key of a letter's link: a random id and our signature of it. It says nothing of whose it is and is good for nothing else.
public class UnsubscribeKeys(string secret)
{
    // Not the secret itself: a signature of ours must never pass for a token's.
    private readonly byte[] _key = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), "notification-unsubscribe"u8);

    public string For(Guid mailKey)
    {
        var id = mailKey.ToByteArray();
        return Base64Url.EncodeToString([.. id, .. HMACSHA256.HashData(_key, id)]);
    }

    // Null: not a key of ours.
    public Guid? Read(string key)
    {
        Span<byte> bytes = stackalloc byte[16 + HMACSHA256.HashSizeInBytes];
        // Not TryDecode: it throws on a character that has no place in a key.
        if (Base64Url.DecodeFromChars(key, bytes, out _, out var length) != OperationStatus.Done || length != bytes.Length) return null;
        return CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(_key, bytes[..16]), bytes[16..]) ? new Guid(bytes[..16]) : null;
    }
}
