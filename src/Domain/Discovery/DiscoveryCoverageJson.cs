using System.Text;

namespace LinerNotes.Domain.Discovery;

public static class DiscoveryCoverageJson
{
    // PostgreSQL jsonb::text adds a space after separators outside string values.
    // Keeping existing escaping/whitespace makes this a conservative upper bound.
    public static int StorageByteUpperBound(string json)
    {
        int bytes = Encoding.UTF8.GetByteCount(json);
        bool quoted = false, escaped = false;
        foreach (char value in json)
        {
            if (quoted)
            {
                if (escaped) escaped = false;
                else if (value == '\\') escaped = true;
                else if (value == '"') quoted = false;
            }
            else if (value == '"') quoted = true;
            else if (value is ':' or ',') bytes = checked(bytes + 1);
        }
        return bytes;
    }
}
