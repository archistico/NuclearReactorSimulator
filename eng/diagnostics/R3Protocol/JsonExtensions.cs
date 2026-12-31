using System.Text.Json;

namespace R3Protocol;

internal static class JsonExtensions
{
    public static string Text(this JsonElement element, string name) =>
        element.GetProperty(name).GetString() ?? throw new InvalidDataException("Null text: " + name);

    public static double Number(this JsonElement element, string name) => element.GetProperty(name).GetDouble();

    public static bool Flag(this JsonElement element, string name) => element.GetProperty(name).GetBoolean();

    public static bool IsNull(this JsonElement element, string name) =>
        element.GetProperty(name).ValueKind == JsonValueKind.Null;

    public static JsonElement[] Items(this JsonElement element, string name) =>
        element.GetProperty(name).EnumerateArray().ToArray();

    public static double[] Numbers(this JsonElement element, string name) =>
        element.GetProperty(name).EnumerateArray().Select(value => value.GetDouble()).ToArray();

    public static Dictionary<string, JsonElement> ById(this IEnumerable<JsonElement> elements) =>
        elements.ToDictionary(element => element.Text("Id"));

    public static JsonElement ToElement(this object value) => JsonSerializer.SerializeToElement(value);

    /// <summary>Returns the path of the first difference, or null. Numbers must be the same binary64 value.</summary>
    public static string? Difference(JsonElement actual, JsonElement expected, string path = "$", string? ignoredRootProperty = null)
    {
        if (actual.ValueKind != expected.ValueKind)
        {
            return $"{path}: {actual.ValueKind} / {expected.ValueKind}";
        }

        switch (actual.ValueKind)
        {
            case JsonValueKind.Object:
                Dictionary<string, JsonElement> left = Properties(actual, ignoredRootProperty);
                Dictionary<string, JsonElement> right = Properties(expected, ignoredRootProperty);
                string? unmatched = left.Keys.Except(right.Keys).Concat(right.Keys.Except(left.Keys)).FirstOrDefault();
                return unmatched is not null
                    ? $"{path}.{unmatched}: present on one side only"
                    : left.Select(item => Difference(item.Value, right[item.Key], $"{path}.{item.Key}")).FirstOrDefault(d => d is not null);
            case JsonValueKind.Array:
                return actual.GetArrayLength() != expected.GetArrayLength()
                    ? $"{path}: length {actual.GetArrayLength()} / {expected.GetArrayLength()}"
                    : actual.EnumerateArray().Zip(expected.EnumerateArray())
                        .Select((pair, i) => Difference(pair.First, pair.Second, $"{path}[{i}]"))
                        .FirstOrDefault(d => d is not null);
            case JsonValueKind.Number:
                return actual.GetDouble() == expected.GetDouble() ? null : $"{path}: {actual.GetRawText()} / {expected.GetRawText()}";
            case JsonValueKind.String:
                return actual.GetString() == expected.GetString() ? null : $"{path}: '{actual.GetString()}' / '{expected.GetString()}'";
            default:
                return null;
        }
    }

    private static Dictionary<string, JsonElement> Properties(JsonElement element, string? ignored) =>
        element.EnumerateObject().Where(p => p.Name != ignored).ToDictionary(p => p.Name, p => p.Value);
}
