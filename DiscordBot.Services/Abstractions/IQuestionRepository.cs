using DiscordBot.Services.Models;

namespace DiscordBot.Services.Abstractions;

public interface IQuestionRepository
{
    /// <returns>Náhodnou otázku, nebo null, když žádná není.</returns>
    TriviaQuestion? GetRandom();

    void Add(TriviaQuestion question);
}
