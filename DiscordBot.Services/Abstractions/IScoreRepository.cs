using DiscordBot.Services.Models;

namespace DiscordBot.Services.Abstractions;

public interface IScoreRepository
{
    int GetScore(ulong userId);

    IReadOnlyList<PlayerScore> GetTop(int count);

    void AddPoint(ulong userId);
}
