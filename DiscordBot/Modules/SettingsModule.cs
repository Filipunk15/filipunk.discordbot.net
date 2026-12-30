using Discord;
using Discord.Interactions;
using DiscordBot.Services.Abstractions;
using DiscordBot.Services.Models;

namespace DiscordBot.Modules;

[DefaultMemberPermissions(GuildPermission.ManageGuild)]
[RequireUserPermission(GuildPermission.ManageGuild)]
public class SettingsModule(IModuleSettingsRepository settings, CommandRegistrar commands)
    : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("nastavení", "Zapne nebo vypne moduly bota na tomto serveru")]
    public async Task Settings()
    {
        var modules = GetModules();
        await RespondAsync(
            embed: SettingsMessages.Menu(modules),
            components: SettingsMessages.Buttons(modules),
            ephemeral: true);
    }

    [ComponentInteraction(SettingsMessages.ButtonIdPattern)]
    public async Task SetModule(BotModule module, bool enabled)
    {
        settings.SetEnabled(Context.Guild.Id, module, enabled);

        var modules = GetModules();
        await ((IComponentInteraction)Context.Interaction).UpdateAsync(message =>
        {
            message.Embed = SettingsMessages.Menu(modules);
            message.Components = SettingsMessages.Buttons(modules);
        });

        // Až po odpovědi, Discord na ni čeká jen 3 sekundy.
        await commands.RegisterAsync(Context.Guild.Id);
    }

    private Dictionary<BotModule, bool> GetModules() =>
        Enum.GetValues<BotModule>().ToDictionary(x => x, x => settings.IsEnabled(Context.Guild.Id, x));
}
