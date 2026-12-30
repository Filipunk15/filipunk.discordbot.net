using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using DiscordBot;
using DiscordBot.Feeds;
using DiscordBot.Infrastructure;
using DiscordBot.Services;
using DiscordBot.Services.Abstractions;
using Microsoft.Extensions.DependencyInjection;

if (!BotSettings.TryLoad(out var settings, out var error))
{
    Console.Error.WriteLine(error);
    return 1;
}

// Jeden HttpClient na celou dobu běhu bota. "using" bez závorek ho zavře až na konci programu,
// blok using (...) { } by ho zavřel hned za svou poslední závorkou.
using var httpClient = new HttpClient();

// Když web do 20 sekund neodpoví, stahování skončí chybou a bot na něj nečeká dál.
httpClient.Timeout = TimeSpan.FromSeconds(20);

// Představíme se webu. Některé weby (třeba blog JetBrains) bez této hlavičky vrací 403.
httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("DiscordFeedBot/1.0");

await using var services = new ServiceCollection()
    .AddSingleton(settings)
    .AddSingleton(new DiscordSocketClient(new DiscordSocketConfig
    {
        GatewayIntents = GatewayIntents.AllUnprivileged | GatewayIntents.MessageContent
    }))
    .AddSingleton(provider => new InteractionService(provider.GetRequiredService<DiscordSocketClient>().Rest))
    .AddSingleton<IQuestionRepository>(_ => new JsonQuestionRepository("questions.json"))
    .AddSingleton<IScoreRepository>(_ => new JsonScoreRepository("score.json"))
    .AddSingleton<IModuleSettingsRepository>(_ => new JsonModuleSettingsRepository("settings.json"))
    .AddSingleton<IFeedSourceRepository>(_ => new JsonFeedSourceRepository("feeds.json"))
    .AddSingleton<ISentFeedRepository>(_ => new JsonSentFeedRepository("sent-feeds.json"))
    .AddSingleton<QuizService>()
    .AddSingleton<CommandRegistrar>()
    // Hotový objekt patří do kulatých závorek, takže se použije náš klient s limitem a hlavičkou.
    .AddSingleton(httpClient)
    // Vlevo co si ostatní třídy vyžádají, vpravo která třída se vytvoří. HttpClient dostane sama.
    .AddSingleton<IFeedReader, SyndicationFeedReader>()
    // FeedWorker potřebuje přímo DiscordFeedPublisher, FeedService jen rozhraní. Oba dostanou stejný objekt.
    .AddSingleton<DiscordFeedPublisher>()
    .AddSingleton<IFeedPublisher>(provider => provider.GetRequiredService<DiscordFeedPublisher>())
    .AddSingleton<FeedService>()
    .AddSingleton<FeedWorker>()
    .AddSingleton<Bot>()
    .BuildServiceProvider();

await services.GetRequiredService<Bot>().RunAsync();
return 0;
