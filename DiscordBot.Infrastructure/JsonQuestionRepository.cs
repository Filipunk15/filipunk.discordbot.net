using DiscordBot.Services.Abstractions;
using DiscordBot.Services.Models;

namespace DiscordBot.Infrastructure;

public sealed class JsonQuestionRepository : IQuestionRepository
{
    private readonly object _lock = new();
    private readonly JsonFile<List<TriviaQuestion>> _file;
    private readonly List<TriviaQuestion> _questions;

    public JsonQuestionRepository(string path)
    {
        _file = new JsonFile<List<TriviaQuestion>>(path);
        _questions = _file.Load();
    }

    public TriviaQuestion? GetRandom()
    {
        lock (_lock)
            return _questions.Count == 0 ? null : _questions[Random.Shared.Next(_questions.Count)];
    }

    public void Add(TriviaQuestion question)
    {
        lock (_lock)
        {
            _questions.Add(question);
            _file.Save(_questions);
        }
    }
}
