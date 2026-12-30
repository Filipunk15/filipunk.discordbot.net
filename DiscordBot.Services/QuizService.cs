using System.Collections.Concurrent;
using DiscordBot.Services.Abstractions;
using DiscordBot.Services.Models;

namespace DiscordBot.Services;

/// <summary>Pravidla kvízu. V každém kanálu může běžet nejvýš jedna otázka.</summary>
public sealed class QuizService(IQuestionRepository questions, IScoreRepository scores)
{
    private readonly ConcurrentDictionary<ulong, ActiveQuiz> _activeQuizzes = new();

    public StartQuizResult Start(ulong channelId)
    {
        if (_activeQuizzes.ContainsKey(channelId))
            return new StartQuizResult.AlreadyRunning();

        var question = questions.GetRandom();
        if (question is null)
            return new StartQuizResult.NoQuestions();

        return _activeQuizzes.TryAdd(channelId, new ActiveQuiz(question.CorrectLetter))
            ? new StartQuizResult.Started(question)
            : new StartQuizResult.AlreadyRunning();
    }

    public AnswerResult Answer(ulong channelId, ulong userId, string answer)
    {
        if (!_activeQuizzes.TryGetValue(channelId, out var quiz))
            return AnswerResult.NoActiveQuiz;

        return quiz.TryAnswer(userId, answer)
            ? AnswerResult.Accepted
            : AnswerResult.AlreadyAnswered;
    }

    /// <summary>Ukončí otázku a připíše body za správné odpovědi.</summary>
    /// <returns>Výsledek, nebo null, když v kanálu nic neběží.</returns>
    public QuizResult? Finish(ulong channelId)
    {
        if (!_activeQuizzes.TryRemove(channelId, out var quiz))
            return null;

        var result = quiz.Evaluate();
        foreach (var userId in result.CorrectUsers)
            scores.AddPoint(userId);

        return result;
    }

    /// <summary>Zruší otázku bez vyhodnocení.</summary>
    public void Cancel(ulong channelId) => _activeQuizzes.TryRemove(channelId, out _);

    /// <returns>False, pokud správná odpověď není A, B ani C.</returns>
    public bool TryAddQuestion(string text, string a, string b, string c, string correctLetter)
    {
        if (!AnswerLetters.TryGetIndex(correctLetter, out var correctIndex))
            return false;

        questions.Add(new TriviaQuestion
        {
            Question = text,
            Options = [a, b, c],
            CorrectIndex = correctIndex
        });
        return true;
    }
}
