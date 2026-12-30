using Discord;
using Discord.Interactions;
using DiscordBot.Services;
using DiscordBot.Services.Models;

namespace DiscordBot.Modules;

[RequireModuleEnabled(BotModule.Quiz)]
public class QuizModule(QuizService quizzes) : InteractionModuleBase<SocketInteractionContext>
{
    private static readonly TimeSpan AnswerTime = TimeSpan.FromSeconds(30);

    [SlashCommand("kvíz", "Zobrazí náhodnou otázku s tlačítky pro všechny hráče")]
    public async Task Quiz()
    {
        switch (quizzes.Start(Context.Channel.Id))
        {
            case StartQuizResult.AlreadyRunning:
                await RespondAsync("❗ V tomto kanálu už běží otázka.", ephemeral: true);
                break;
            case StartQuizResult.NoQuestions:
                await RespondAsync("❌ Zatím žádné otázky! Přidej první přes /přidej-kvíz.", ephemeral: true);
                break;
            case StartQuizResult.Started started:
                await ShowQuestionAsync(started.Question);
                _ = FinishAfterDelayAsync(Context.Channel);
                break;
        }
    }

    [ComponentInteraction("odpoved:*")]
    public async Task HandleAnswer(string odpoved)
    {
        var reply = quizzes.Answer(Context.Channel.Id, Context.User.Id, odpoved) switch
        {
            AnswerResult.Accepted => $"Zaznamenáno: {odpoved}",
            AnswerResult.AlreadyAnswered => "🕓 Už jsi odpověděl/a.",
            _ => "❌ Žádná aktivní otázka."
        };

        await RespondAsync(reply, ephemeral: true);
    }

    [SlashCommand("přidej-kvíz", "Přidej vlastní otázku do kvízu")]
    public async Task AddQuiz(
        [Summary("otázka", "Text otázky")] string otazka,
        [Summary("a", "Možnost A")] string a,
        [Summary("b", "Možnost B")] string b,
        [Summary("c", "Možnost C")] string c,
        [Summary("spravna", "Správná možnost (A/B/C)")] string spravna)
    {
        var added = quizzes.TryAddQuestion(otazka, a, b, c, spravna);

        await RespondAsync(added
            ? "✅ Otázka úspěšně přidána!"
            : "❌ Správná odpověď musí být A, B nebo C.");
    }

    private async Task ShowQuestionAsync(TriviaQuestion question)
    {
        try
        {
            await RespondAsync(
                embed: QuizMessages.Question(question, AnswerTime),
                components: QuizMessages.AnswerButtons());
        }
        catch
        {
            // Otázka se nezobrazila, kanál nesmí zůstat zablokovaný.
            quizzes.Cancel(Context.Channel.Id);
            throw;
        }
    }

    private async Task FinishAfterDelayAsync(IMessageChannel channel)
    {
        try
        {
            await Task.Delay(AnswerTime);

            if (quizzes.Finish(channel.Id) is { } result)
                await channel.SendMessageAsync(QuizMessages.Summary(result));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Vyhodnocení kvízu selhalo: {ex}");
        }
    }
}
