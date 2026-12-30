namespace DiscordBot.Services.Models;

public sealed record QuizResult(
    string CorrectAnswer,
    IReadOnlyList<ulong> CorrectUsers,
    IReadOnlyList<ulong> WrongUsers);
