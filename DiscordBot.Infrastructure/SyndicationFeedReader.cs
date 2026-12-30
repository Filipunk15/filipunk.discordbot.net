using System.ServiceModel.Syndication;
using System.Xml;
using DiscordBot.Services.Abstractions;
using DiscordBot.Services.Models;

namespace DiscordBot.Infrastructure;

public class SyndicationFeedReader : IFeedReader
{
    private HttpClient _httpClient;

    public SyndicationFeedReader(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }
    public async Task<IReadOnlyList<FeedItem>> GetDownloadedFeedsAsync(string url, CancellationToken ct)
    {
        // Stáhne se celý feed najednou. U GetStreamAsync by časový limit platil jen do začátku odpovědi
        // a web, který přestane posílat data, by zastavil kontrolu všech novinek.
        using var stream = new MemoryStream(await _httpClient.GetByteArrayAsync(url, ct));
        
        using var reader = XmlReader.Create(stream);
        
        var response = SyndicationFeed.Load(reader);

        List<FeedItem> result = new List<FeedItem>();
        foreach (var item in response.Items)
        {
            string? link = item.Links.FirstOrDefault()?.Uri?.ToString();
            if (string.IsNullOrEmpty(link))
            {
                continue;
            }

            FeedItem feedItem = new FeedItem
            {
                ID = item.Id ?? link,
                // Titulek může ve feedu úplně chybět, proto "?." – místo něj se použije odkaz.
                Title = item.Title?.Text ?? link,
                Link = link,
                Date = item.PublishDate,
            };
            
            result.Add(feedItem);
        }
        
        return result;
    }
}