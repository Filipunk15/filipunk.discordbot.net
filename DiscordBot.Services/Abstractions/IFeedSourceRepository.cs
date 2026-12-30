using DiscordBot.Services.Models;

namespace DiscordBot.Services.Abstractions;

public interface IFeedSourceRepository
{
    IReadOnlyList<FeedSource> GetFeeds();
}