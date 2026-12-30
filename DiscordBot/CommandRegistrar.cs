using Discord.Interactions;
using DiscordBot.Modules;
using DiscordBot.Services.Abstractions;

namespace DiscordBot;

/// <summary>Registruje na serverech jen příkazy zapnutých modulů, ostatní z nabídky zmizí.</summary>
public sealed class CommandRegistrar(InteractionService interactions, IModuleSettingsRepository settings)
{
    // Rychlé změny za sebou se registrují postupně, aby v nabídce vyhrála ta poslední.
    private readonly SemaphoreSlim _lock = new(1, 1);

    public async Task RegisterAsync(ulong guildId)
    {
        await _lock.WaitAsync();
        try
        {
            var modules = interactions.Modules.Where(x => IsEnabled(x, guildId)).ToArray();
            await interactions.AddModulesToGuildAsync(guildId, deleteMissing: true, modules);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Smaže globální příkazy. Nedají se skrýt na jednom serveru a zobrazovaly by se dvakrát.</summary>
    public Task RemoveGlobalCommandsAsync() => interactions.AddModulesGloballyAsync(deleteMissing: true);

    private bool IsEnabled(ModuleInfo module, ulong guildId) =>
        module.Preconditions
            .OfType<RequireModuleEnabledAttribute>()
            .All(x => settings.IsEnabled(guildId, x.Module));
}
