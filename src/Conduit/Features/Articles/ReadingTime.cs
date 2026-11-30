namespace Conduit.Features.Articles;

public static class ReadingTime
{
    private const int WordsPerMinute = 200;

    public static int Calculate(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return 0;
        }

        var words = 0;
        var inWord = false;
        foreach (var character in body)
        {
            if (char.IsWhiteSpace(character))
            {
                inWord = false;
            }
            else if (!inWord)
            {
                inWord = true;
                words++;
            }
        }

        return (words + WordsPerMinute - 1) / WordsPerMinute;
    }
}
