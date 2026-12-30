namespace DiscordBot.Services.Models;

public abstract record StartQuizResult
{
    public sealed record Started(TriviaQuestion Question) : StartQuizResult;
    public sealed record AlreadyRunning : StartQuizResult;
    public sealed record NoQuestions : StartQuizResult;
}
