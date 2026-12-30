using DiscordBot.Services.Abstractions;

namespace DiscordBot.Infrastructure;

public sealed class JsonSentFeedRepository : ISentFeedRepository
{
    private readonly object _lock = new();
    private readonly JsonFile<Dictionary<string, HashSet<string>>> _file;

    // Klíč je URL zdroje, hodnota jsou ID vyřízených článků.
    private readonly Dictionary<string, HashSet<string>> _sent;

    public JsonSentFeedRepository(string path)
    {
        _file = new JsonFile<Dictionary<string, HashSet<string>>>(path);
        _sent = _file.Load();
    }

    public bool IsKnownSource(string sourceUrl)
    {
        lock (_lock)
            return _sent.ContainsKey(sourceUrl);
    }

    public bool IsSent(string sourceUrl, string itemId)
    {
        lock (_lock)
            return _sent.TryGetValue(sourceUrl, out var ids) && ids.Contains(itemId);
    }

    public void MarkSent(string sourceUrl, IEnumerable<string> itemIds)
    {
        lock (_lock)
        {
            // Nový zdroj se musí uložit, i když je zatím prázdný.
            var changed = !_sent.TryGetValue(sourceUrl, out var ids);
            if (ids is null)
                _sent[sourceUrl] = ids = [];

            foreach (var id in itemIds)
                changed |= ids.Add(id);

            // Zapisuje se jen při změně, ne při každé kontrole.
            if (changed)
                _file.Save(_sent);
        }
    }
}
