using Discord;
using Discord.Interactions;
using DiscordBot.Services.Abstractions;
using DiscordBot.Services.Models;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.Modules;

/// <summary>
/// Povolí příkazy jen tehdy, když je modul na serveru zapnutý.
/// Platí i pro tlačítka ve starších zprávách, která z nabídky skrýt nejde.
/// </summary>
public sealed class RequireModuleEnabledAttribute(BotModule module) : PreconditionAttribute
{
    public BotModule Module { get; } = module;

    public override Task<PreconditionResult> CheckRequirementsAsync(
        IInteractionContext context, ICommandInfo commandInfo, IServiceProvider services)
    {
        var settings = services.GetRequiredService<IModuleSettingsRepository>();

        // V soukromých zprávách žádné nastavení serveru neplatí.
        var enabled = context.Interaction.GuildId is not { } guildId || settings.IsEnabled(guildId, Module);

        return Task.FromResult(enabled
            ? PreconditionResult.FromSuccess()
            : PreconditionResult.FromError("Tento modul je na serveru vypnutý."));
    }
}
