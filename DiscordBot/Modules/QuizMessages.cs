using Discord;
using DiscordBot.Services.Models;

namespace DiscordBot.Modules;

/// <summary>Podoba kvízových zpráv v Discordu.</summary>
internal static class QuizMessages
{
    public static Embed Question(TriviaQuestion question, TimeSpan answerTime) =>
        new EmbedBuilder()
            .WithTitle("🎯 Kvízová otázka")
            .WithDescription($"{question.Question}\n\n" +
                             $"A) {question.Options[0]}\n" +
                             $"B) {question.Options[1]}\n" +
                             $"C) {question.Options[2]}\n\n" +
                             $"Klikni na odpověď. Máš {answerTime.TotalSeconds} sekund!")
            .WithColor(Color.Blue)
            .Build();

    public static MessageComponent AnswerButtons() =>
        new ComponentBuilder()
            .WithButton("A", customId: "odpoved:A", ButtonStyle.Primary)
            .WithButton("B", customId: "odpoved:B", ButtonStyle.Primary)
            .WithButton("C", customId: "odpoved:C", ButtonStyle.Primary)
            .Build();

    public static string Summary(QuizResult result)
    {
        var summary = $"✅ Správná odpověď: **{result.CorrectAnswer}**\n";

        if (result.CorrectUsers.Count > 0)
            summary += $"🎉 Správně: {Mentions(result.CorrectUsers)}\n";
        if (result.WrongUsers.Count > 0)
            summary += $"❌ Špatně: {Mentions(result.WrongUsers)}\n";
        if (result.CorrectUsers.Count == 0 && result.WrongUsers.Count == 0)
            summary += "😢 Nikdo neodpověděl.";

        return summary;
    }

    private static string Mentions(IEnumerable<ulong> userIds) =>
        string.Join(", ", userIds.Select(id => $"<@{id}>"));
}
