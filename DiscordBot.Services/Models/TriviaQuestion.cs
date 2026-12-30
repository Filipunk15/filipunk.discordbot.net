namespace DiscordBot.Services.Models;

public sealed class TriviaQuestion
{
    public required string Question { get; init; }
    public required string[] Options { get; init; }
    public int CorrectIndex { get; init; }

    public string CorrectLetter => AnswerLetters.FromIndex(CorrectIndex);
}
