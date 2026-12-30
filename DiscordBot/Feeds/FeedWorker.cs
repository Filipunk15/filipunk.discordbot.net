using DiscordBot.Services;
using DiscordBot.Services.Abstractions;
using DiscordBot.Services.Models;

namespace DiscordBot.Feeds;

/// <summary>Pravidelně na pozadí spouští kontrolu novinek.</summary>
public sealed class FeedWorker(
    FeedService feeds,
    DiscordFeedPublisher publisher,
    IModuleSettingsRepository modules,
    BotSettings settings)
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    private int _started;

    /// <summary>Spustí kontrolu na pozadí. Další volání nic neudělají.</summary>
    public void Start()
    {
        // Událost Ready může po výpadku přijít znovu, smyčka ale smí běžet jen jedna.
        if (Interlocked.Exchange(ref _started, 1) == 1)
            return;

        if (settings.FeedChannelId is null)
        {
            Console.WriteLine("Novinky se neposílají, není nastavené DISCORD_FEED_CHANNEL_ID.");
            return;
        }

        // Na smyčku se nečeká, jinak by zablokovala zpracování událostí z Discordu.
        _ = Task.Run(RunAsync);
    }

    private async Task RunAsync()
    {
        using var timer = new PeriodicTimer(Interval);

        // do-while: první kontrola proběhne hned po startu, ne až za 15 minut.
        do
        {
            try
            {
                await CheckAsync();
            }
            catch (Exception ex)
            {
                // Třeba překlep ve feeds.json. Smyčka musí běžet dál, aby stačilo soubor opravit.
                Console.Error.WriteLine($"Kontrola novinek selhala: {ex.Message}");
            }
        } while (await timer.WaitForNextTickAsync());
    }

    private async Task CheckAsync()
    {
        if (publisher.Channel is not { } channel)
        {
            Console.Error.WriteLine("Kanál pro novinky bot nevidí. Zkontroluj DISCORD_FEED_CHANNEL_ID a práva.");
            return;
        }

        // [RequireModuleEnabled] hlídá jen příkazy, tady se na nastavení musíme zeptat sami.
        var enabled = modules.IsEnabled(channel.Guild.Id, BotModule.Feed);
        await feeds.CheckAsync(publish: enabled, CancellationToken.None);
    }
}
