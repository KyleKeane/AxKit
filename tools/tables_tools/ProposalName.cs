using System.Text.Json;

namespace Tables;

/// <summary>A proposal's name comes from its content, so a proposal that was changed after it was made no longer fits its name.</summary>
public static class ProposalName
{
    /// <summary>
    /// "P-" and the first 12 signs of the digest of the file's bytes without its member "id": everything from the
    /// quote that opens the name to the value's last sign is left out, the comma and the spaces around it stay. So a
    /// file written with any id in its place has the same name as with the right one. Null for no JSON object, or one
    /// with two such members, the second of which could hide.
    /// </summary>
    public static string? Of(byte[] bytes)
    {
        var start = bytes is [0xEF, 0xBB, 0xBF, ..] ? 3 : 0;
        var reader = new Utf8JsonReader(bytes.AsSpan(start));
        (int From, int To)? id = null;
        try
        {
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                return null;
            }

            while (reader.Read())
            {
                if (reader.TokenType != JsonTokenType.PropertyName || reader.CurrentDepth != 1)
                {
                    continue;
                }

                var isId = reader.ValueTextEquals("id");
                var from = start + (int)reader.TokenStartIndex;
                reader.Skip();
                if (isId && id is not null)
                {
                    return null;
                }

                id = isId ? (from, start + (int)reader.BytesConsumed) : id;
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return "P-" + Digest.Of(id is var (first, end) ? [.. bytes[..first], .. bytes[end..]] : bytes)[..12];
    }
}
