using System.Text.Json;
using System.Text.Json.Serialization;

namespace DiscordBot.Infrastructure;

/// <summary>Načítání a ukládání jedné hodnoty do JSON souboru.</summary>
internal sealed class JsonFile<T>(string path) where T : new()
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public T Load() =>
        File.Exists(path)
            ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options) ?? new T()
            : new T();

    public void Save(T value) => File.WriteAllText(path, JsonSerializer.Serialize(value, Options));
}
