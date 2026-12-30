using DiscordBot.Services.Abstractions;
using DiscordBot.Services.Models;

namespace DiscordBot.Services;

/// <summary>Projde zdroje novinek a nechá odeslat články, které ještě odeslané nebyly.</summary>
public sealed class FeedService(
    IFeedSourceRepository sources,
    IFeedReader reader,
    ISentFeedRepository sent,
    IFeedPublisher publisher)
{
    /// <param name="publish">
    /// False = články se jen označí jako vyřízené. Hodí se při vypnutém modulu,
    /// aby se po zapnutí neposlalo všechno, co mezitím vyšlo.
    /// </param>
    /// <param name="ct">Přeruší kontrolu.</param>
    public async Task CheckAsync(bool publish, CancellationToken ct)
    {
        // Zdroje se čtou při každé kontrole znovu, takže se úprava feeds.json projeví bez restartu.
        foreach (var source in sources.GetFeeds())
        {
            try
            {
                await CheckSourceAsync(source, publish, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                // Jeden nefunkční web nesmí zastavit ostatní. Příště se zkusí znovu.
                Console.Error.WriteLine($"Novinky z {source.Title} se nepodařilo zpracovat: {ex.Message}");
            }
        }
    }

    private async Task CheckSourceAsync(FeedSource source, bool publish, CancellationToken ct)
    {
        var items = await reader.GetDownloadedFeedsAsync(source.Url, ct);

        // Nový zdroj: staré články se jen označí, jinak by jich do kanálu přišlo třeba deset naráz.
        if (!publish || !sent.IsKnownSource(source.Url))
        {
            sent.MarkSent(source.Url, items.Select(x => x.ID));
            return;
        }

        // Feedy mívají nejnovější článek první, do kanálu ale patří od nejstaršího.
        foreach (var item in items.OrderBy(x => x.Date))
        {
            ct.ThrowIfCancellationRequested();

            if (sent.IsSent(source.Url, item.ID))
                continue;

            // Nejdřív odeslat, pak označit. Když odeslání selže, článek se příště zkusí znovu.
            await publisher.PublishAsync(item);
            sent.MarkSent(source.Url, [item.ID]);
        }
    }
}
