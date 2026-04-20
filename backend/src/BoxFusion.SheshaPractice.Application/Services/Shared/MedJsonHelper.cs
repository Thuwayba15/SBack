using System.Collections.Generic;
using System.Text.Json;

namespace BoxFusion.SheshaPractice.Common.Services.Shared;

public static class MedJsonHelper
{
    public static string SerializeStringList(IEnumerable<string> values)
    {
        return JsonSerializer.Serialize(values ?? new List<string>());
    }

    public static List<string> DeserializeStringList(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new List<string>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(value) ?? new List<string>();
        }
        catch
        {
            return new List<string>();
        }
    }

    public static string SerializeDictionary(IDictionary<string, object> values)
    {
        return JsonSerializer.Serialize(values ?? new Dictionary<string, object>());
    }
}
