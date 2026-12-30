using Discord.Interactions;
using DiscordBot.Services.Abstractions;
using DiscordBot.Services.Models;

namespace DiscordBot.Modules;

[RequireModuleEnabled(BotModule.Score)]
public class ScoreModule(IScoreRepository scores) : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("skóre", "Ukáže tvoje aktuální body")]
    public async Task Score()
    {
        var points = scores.GetScore(Context.User.Id);
        await RespondAsync(ScoreMessages.PlayerScore(Context.User.Mention, points));
    }

    [SlashCommand("top3", "Zobrazí 3 nejlepší hráče podle skóre")]
    public async Task Top3()
    {
        var top = scores.GetTop(3);

        if (top.Count == 0)
            await RespondAsync("❌ Zatím nikdo nezískal žádné body.");
        else
            await RespondAsync(embed: ScoreMessages.TopPlayers(top));
    }
}
