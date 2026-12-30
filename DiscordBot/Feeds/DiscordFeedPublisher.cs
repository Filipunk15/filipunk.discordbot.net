using Discord;
using Discord.WebSocket;
using DiscordBot.Services.Abstractions;
using DiscordBot.Services.Models;

namespace DiscordBot.Feeds;

/// <summary>Posílá články do kanálu nastaveného v DISCORD_FEED_CHANNEL_ID.</summary>
public sealed class DiscordFeedPublisher(DiscordSocketClient client, BotSettings settings) : IFeedPublisher
{
    /// <summary>Kanál pro novinky, nebo null, když není nastavený nebo ho bot nevidí.</summary>
    public SocketTextChannel? Channel =>
        settings.FeedChannelId is { } id ? client.GetChannel(id) as SocketTextChannel : null;

    public async Task PublishAsync(FeedItem item)
    {
        var channel = Channel ?? throw new InvalidOperationException("Kanál pro novinky není dostupný.");

        // AllowedMentions.None: kdyby byl v titulku @everyone, nikoho neupozorní.
        await channel.SendMessageAsync(FormatMessage(item), allowedMentions: AllowedMentions.None);
    }

    /// <summary>Tučný titulek a pod ním odkaz. Kartu s obrázkem si z odkazu vytvoří Discord sám.</summary>
    internal static string FormatMessage(FeedItem item) =>
        // Sanitize zařídí, aby znaky jako * nebo _ v titulku nerozbily formátování.
        $"{Format.Bold(Format.Sanitize(item.Title))}\n{item.Link}";
}
