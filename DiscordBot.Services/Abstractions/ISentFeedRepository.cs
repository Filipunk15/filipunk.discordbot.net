namespace DiscordBot.Services.Abstractions;

/// <summary>Pamatuje si, které články z jednotlivých zdrojů už bot vyřídil.</summary>
public interface ISentFeedRepository
{
    /// <returns>False, pokud bot tenhle zdroj ještě nikdy nekontroloval.</returns>
    bool IsKnownSource(string sourceUrl);

    bool IsSent(string sourceUrl, string itemId);

    /// <summary>Označí články jako vyřízené. I s prázdným seznamem se zdroj začne počítat jako známý.</summary>
    void MarkSent(string sourceUrl, IEnumerable<string> itemIds);
}
