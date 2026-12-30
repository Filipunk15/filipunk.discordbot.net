using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using DiscordBot;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

class Program
{
    private DiscordSocketClient _client;
    private InteractionService _interactions;
    private IServiceProvider _services;

    static Task Main(string[] args) => new Program().MainAsync();

    public async Task MainAsync()
    {
        var token = Environment.GetEnvironmentVariable("DISCORD_TOKEN");
        if (string.IsNullOrWhiteSpace(token))
        {
            Console.Error.WriteLine("Chybí proměnná prostředí DISCORD_TOKEN (token bota).");
            Environment.ExitCode = 1;
            return;
        }

        if (!ulong.TryParse(Environment.GetEnvironmentVariable("DISCORD_GUILD_ID"), out var guildId))
        {
            Console.Error.WriteLine("Proměnná prostředí DISCORD_GUILD_ID chybí nebo není platné číselné ID serveru.");
            Environment.ExitCode = 1;
            return;
        }

        _client = new DiscordSocketClient(new DiscordSocketConfig
        {
            GatewayIntents = GatewayIntents.AllUnprivileged | GatewayIntents.MessageContent
        });

        _interactions = new InteractionService(_client.Rest);
        _services = new ServiceCollection()
            .AddSingleton(_client)
            .AddSingleton(_interactions)
            .AddSingleton<QuestionService>()
            .AddSingleton<ScoreService>()
            .BuildServiceProvider();

        _client.Log += LogAsync;
        _interactions.Log += LogAsync;

        _client.Ready += async () =>
        {
            await _interactions.AddModulesAsync(Assembly.GetEntryAssembly(), _services);

            await _interactions.RegisterCommandsToGuildAsync(guildId);
            await _interactions.RegisterCommandsGloballyAsync();
            Console.WriteLine("✅ Slash příkazy registrovány.");
        };

        _client.InteractionCreated += async interaction =>
        {
            var ctx = new SocketInteractionContext(_client, interaction);
            await _interactions.ExecuteCommandAsync(ctx, _services);
        };

        await _client.LoginAsync(TokenType.Bot, token);
        await _client.StartAsync();
        await Task.Delay(-1);
    }

    private Task LogAsync(LogMessage msg)
    {
        Console.WriteLine(msg.ToString());
        return Task.CompletedTask;
    }
}
