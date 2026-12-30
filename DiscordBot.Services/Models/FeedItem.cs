namespace DiscordBot.Services.Models;

public class FeedItem
{
    public required string ID { get; set; }
    public string Title  { get; set; } = String.Empty;
    public string Link { get; set; } = String.Empty;
    public DateTimeOffset Date { get; set; }
}