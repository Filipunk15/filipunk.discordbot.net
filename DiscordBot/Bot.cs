using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using DiscordBot.Feeds;

namespace DiscordBot;

/// <summary>Připojení k Discordu a předávání příkazů modulům.</summary>
public sealed class Bot(
    DiscordSocketClient client,
    InteractionService interactions,
    CommandRegistrar commands,
    FeedWorker feeds,
    IServiceProvider services,
    BotSettings settings)
{
    public async Task RunAsync()
    {
        client.Log += LogAsync;
        interactions.Log += LogAsync;
        interactions.InteractionExecuted += ReportUnmetPreconditionAsync;
        client.Ready += OnReadyAsync;
        client.JoinedGuild += RegisterGuildCommandsAsync;
        client.InteractionCreated += HandleInteractionAsync;

        // Moduly se načítají jen jednou, událost Ready může po výpadku spojení přijít znovu.
        await interactions.AddModulesAsync(typeof(Bot).Assembly, services);

        await client.LoginAsync(TokenType.Bot, settings.Token);
        await client.StartAsync();
        await Task.Delay(Timeout.Infinite);
    }

    private async Task OnReadyAsync()
    {
        // Až teď bot zná kanály, dřív by kanál pro novinky nenašel.
        feeds.Start();

        await commands.RemoveGlobalCommandsAsync();

        foreach (var guild in client.Guilds)
            await RegisterGuildCommandsAsync(guild);
    }

    private async Task RegisterGuildCommandsAsync(SocketGuild guild)
    {
        try
        {
            await commands.RegisterAsync(guild.Id);
            Console.WriteLine($"✅ Slash příkazy registrovány: {guild.Name}");
        }
        catch (Exception ex)
        {
            // Chyba na jednom serveru nesmí zastavit registraci na ostatních.
            Console.Error.WriteLine($"Registrace příkazů selhala ({guild.Name}): {ex.Message}");
        }
    }

    private Task HandleInteractionAsync(SocketInteraction interaction) =>
        interactions.ExecuteCommandAsync(new SocketInteractionContext(client, interaction), services);

    /// <summary>Řekne uživateli, proč se příkaz neprovedl (vypnutý modul, chybějící oprávnění).</summary>
    private static async Task ReportUnmetPreconditionAsync(
        ICommandInfo command, IInteractionContext context, IResult result)
    {
        if (result.Error == InteractionCommandError.UnmetPrecondition)
            await context.Interaction.RespondAsync($"❌ {result.ErrorReason}", ephemeral: true);
    }

    private static Task LogAsync(LogMessage message)
    {
        Console.WriteLine(message.ToString());
        return Task.CompletedTask;
    }
}
