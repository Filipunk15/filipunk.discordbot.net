using DiscordBot.Services.Models;

namespace DiscordBot.Services.Abstractions;

public interface IFeedReader
{
    Task<IReadOnlyList<FeedItem>> GetDownloadedFeedsAsync(string url, CancellationToken ct);
    
}