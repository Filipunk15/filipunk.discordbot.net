using DiscordBot.Services.Abstractions;
using DiscordBot.Services.Models;

namespace DiscordBot.Infrastructure;

public sealed class JsonScoreRepository : IScoreRepository
{
    private readonly object _lock = new();
    private readonly JsonFile<Dictionary<ulong, int>> _file;
    private readonly Dictionary<ulong, int> _scores;

    public JsonScoreRepository(string path)
    {
        _file = new JsonFile<Dictionary<ulong, int>>(path);
        _scores = _file.Load();
    }

    public int GetScore(ulong userId)
    {
        lock (_lock)
            return _scores.GetValueOrDefault(userId);
    }

    public IReadOnlyList<PlayerScore> GetTop(int count)
    {
        lock (_lock)
            return _scores
                .OrderByDescending(x => x.Value)
                .Take(count)
                .Select(x => new PlayerScore(x.Key, x.Value))
                .ToList();
    }

    public void AddPoint(ulong userId)
    {
        lock (_lock)
        {
            _scores[userId] = _scores.GetValueOrDefault(userId) + 1;
            _file.Save(_scores);
        }
    }
}
