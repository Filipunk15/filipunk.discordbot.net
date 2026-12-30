using System.Diagnostics.CodeAnalysis;

namespace DiscordBot;

/// <summary>Nastavení bota z proměnných prostředí.</summary>
public sealed class BotSettings
{
    public required string Token { get; init; }

    /// <summary>Kanál pro novinky. Null = novinky se neposílají.</summary>
    public ulong? FeedChannelId { get; init; }

    public static bool TryLoad(
        [NotNullWhen(true)] out BotSettings? settings,
        [NotNullWhen(false)] out string? error)
    {
        settings = null;

        var token = Environment.GetEnvironmentVariable("DISCORD_TOKEN");
        if (string.IsNullOrWhiteSpace(token))
        {
            error = "Chybí proměnná prostředí DISCORD_TOKEN (token bota).";
            return false;
        }

        // Kanál je nepovinný, ale překlep v něm je lepší ohlásit hned při startu.
        ulong? feedChannelId = null;
        var channelText = Environment.GetEnvironmentVariable("DISCORD_FEED_CHANNEL_ID");
        if (!string.IsNullOrWhiteSpace(channelText))
        {
            if (!ulong.TryParse(channelText, out var parsedId))
            {
                error = "Proměnná prostředí DISCORD_FEED_CHANNEL_ID není platné číselné ID kanálu.";
                return false;
            }

            feedChannelId = parsedId;
        }

        settings = new BotSettings { Token = token, FeedChannelId = feedChannelId };
        error = null;
        return true;
    }
}
