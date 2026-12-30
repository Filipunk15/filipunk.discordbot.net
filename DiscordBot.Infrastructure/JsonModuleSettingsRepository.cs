using DiscordBot.Services.Abstractions;
using DiscordBot.Services.Models;

namespace DiscordBot.Infrastructure;

/// <summary>Ukládá jen vypnuté moduly, takže nově přidaný modul je na všech serverech zapnutý.</summary>
public sealed class JsonModuleSettingsRepository : IModuleSettingsRepository
{
    private readonly object _lock = new();
    private readonly JsonFile<Dictionary<ulong, HashSet<BotModule>>> _file;
    private readonly Dictionary<ulong, HashSet<BotModule>> _disabledModules;

    public JsonModuleSettingsRepository(string path)
    {
        _file = new JsonFile<Dictionary<ulong, HashSet<BotModule>>>(path);
        _disabledModules = _file.Load();
    }

    public bool IsEnabled(ulong guildId, BotModule module)
    {
        lock (_lock)
            return !_disabledModules.TryGetValue(guildId, out var disabled) || !disabled.Contains(module);
    }

    public void SetEnabled(ulong guildId, BotModule module, bool enabled)
    {
        lock (_lock)
        {
            if (!_disabledModules.TryGetValue(guildId, out var disabled))
                _disabledModules[guildId] = disabled = [];

            var changed = enabled ? disabled.Remove(module) : disabled.Add(module);
            if (changed)
                _file.Save(_disabledModules);
        }
    }
}
