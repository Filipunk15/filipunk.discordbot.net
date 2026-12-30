using System.Collections.Concurrent;

namespace DiscordBot.Services.Models;

/// <summary>Otázka, která právě běží v jednom kanálu, a odpovědi hráčů.</summary>
internal sealed class ActiveQuiz(string correctAnswer)
{
    private readonly ConcurrentDictionary<ulong, string> _answers = new();

    /// <returns>False, pokud hráč už odpověděl.</returns>
    public bool TryAnswer(ulong userId, string answer) => _answers.TryAdd(userId, answer);

    public QuizResult Evaluate()
    {
        var answers = _answers.ToArray();

        return new QuizResult(
            correctAnswer,
            answers.Where(x => x.Value == correctAnswer).Select(x => x.Key).ToList(),
            answers.Where(x => x.Value != correctAnswer).Select(x => x.Key).ToList());
    }
}
