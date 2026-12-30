using Discord;
using DiscordBot.Services.Models;

namespace DiscordBot.Modules;

/// <summary>Podoba zpráv se skóre v Discordu.</summary>
internal static class ScoreMessages
{
    public static string PlayerScore(string mention, int points) =>
        $"🎯 {mention}, máš {points} {PointsWord(points)}!";

    public static Embed TopPlayers(IEnumerable<PlayerScore> players) =>
        new EmbedBuilder()
            .WithTitle("🏆 Top 3 hráči")
            .WithDescription(string.Join("\n", players.Select((player, index) =>
                $"#{index + 1}: <@{player.UserId}> - {player.Points} bodů")))
            .WithColor(Color.Gold)
            .Build();

    private static string PointsWord(int points) => points switch
    {
        1 => "bod",
        >= 2 and <= 4 => "body",
        _ => "bodů"
    };
}
