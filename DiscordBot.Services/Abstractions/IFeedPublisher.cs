using DiscordBot.Services.Models;

namespace DiscordBot.Services.Abstractions;

/// <summary>Odešle článek čtenářům. FeedService díky tomu neví nic o Discordu.</summary>
public interface IFeedPublisher
{
    /// <summary>Když se odeslání nepovede, vyhodí výjimku.</summary>
    Task PublishAsync(FeedItem item);
}
