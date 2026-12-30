namespace DiscordBot.Services.Models;

/// <summary>Převod mezi písmenem odpovědi (A/B/C) a jejím pořadím.</summary>
public static class AnswerLetters
{
    private static readonly string[] Letters = ["A", "B", "C"];

    public static string FromIndex(int index) =>
        index >= 0 && index < Letters.Length ? Letters[index] : "?";

    public static bool TryGetIndex(string letter, out int index)
    {
        index = Array.IndexOf(Letters, letter.ToUpperInvariant());
        return index >= 0;
    }
}
