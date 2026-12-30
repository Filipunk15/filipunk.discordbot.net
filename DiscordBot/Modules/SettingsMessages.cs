using Discord;
using DiscordBot.Services.Models;

namespace DiscordBot.Modules;

/// <summary>Podoba menu s nastavením v Discordu.</summary>
internal static class SettingsMessages
{
    /// <summary>nastaveni:{modul}:{má být zapnutý}</summary>
    public const string ButtonIdPattern = "nastaveni:*:*";

    public static Embed Menu(IReadOnlyDictionary<BotModule, bool> modules) =>
        new EmbedBuilder()
            .WithTitle("⚙️ Nastavení bota")
            .WithDescription(string.Join("\n", modules.Select(x =>
                                 $"{(x.Value ? "🟢" : "🔴")} **{Name(x.Key)}** – {(x.Value ? "zapnuto" : "vypnuto")}")) +
                             "\n\nTlačítkem modul zapneš nebo vypneš.")
            .WithColor(Color.Blue)
            .Build();

    public static MessageComponent Buttons(IReadOnlyDictionary<BotModule, bool> modules)
    {
        var builder = new ComponentBuilder();

        foreach (var (module, enabled) in modules)
        {
            builder.WithButton(
                $"{(enabled ? "Vypnout" : "Zapnout")}: {Name(module)}",
                customId: $"nastaveni:{module}:{!enabled}",
                enabled ? ButtonStyle.Danger : ButtonStyle.Success);
        }

        return builder.Build();
    }

    private static string Name(BotModule module) => module switch
    {
        BotModule.Quiz => "Kvíz",
        BotModule.Score => "Skóre",
        BotModule.Feed => "Novinky",
        _ => module.ToString()
    };
}
