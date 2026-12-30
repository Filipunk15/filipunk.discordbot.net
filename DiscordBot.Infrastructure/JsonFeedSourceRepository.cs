using DiscordBot.Services.Abstractions;
using DiscordBot.Services.Models;

namespace DiscordBot.Infrastructure;

public sealed class JsonFeedSourceRepository : IFeedSourceRepository
{
    private readonly JsonFile<List<FeedSource>> _file;

    public JsonFeedSourceRepository(string path)
    {
        _file = new JsonFile<List<FeedSource>>(path);
    }

    public IReadOnlyList<FeedSource> GetFeeds()
    {
        return _file.Load();
    }
}
