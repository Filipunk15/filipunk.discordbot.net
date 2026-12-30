using DiscordBot.Services.Models;

namespace DiscordBot.Services.Abstractions;

/// <summary>Zapnuté a vypnuté moduly pro jednotlivé servery. Ve výchozím stavu je vše zapnuté.</summary>
public interface IModuleSettingsRepository
{
    bool IsEnabled(ulong guildId, BotModule module);

    void SetEnabled(ulong guildId, BotModule module, bool enabled);
}
