using System.Text.Json;
namespace Recipe.Common;
public sealed record Request(string[] Ingredients, bool Exit = false);
public sealed record Response(string[] Recipes, string? Error = null);
public static class Wire
{
    public static string Encode<T>(T value) => JsonSerializer.Serialize(value);
    public static T? Decode<T>(string line) => JsonSerializer.Deserialize<T>(line);
}
