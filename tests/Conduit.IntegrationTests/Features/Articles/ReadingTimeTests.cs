using System.Text;
using Conduit.Features.Articles;
using Xunit;

namespace Conduit.IntegrationTests.Features.Articles;

public class ReadingTimeTests
{
    private static readonly string[] SingleSpace = [" "];
    private static readonly string[] MixedWhitespace = [" ", "\t", "   ", "\r\n", "\t \r\n"];
    [Fact(DisplayName = "[QP-SMDOTNET-10-1] Returns 3 minutes for a body of 450 words")]
    public void Returns_3_Minutes_For_450_Words()
    {
        var body = BuildBody(450, SingleSpace);

        Assert.Equal(3, ReadingTime.Calculate(body));
    }

    [Fact(DisplayName = "[QP-SMDOTNET-10-2] Returns 1 minute for a body of exactly 200 words")]
    public void Returns_1_Minute_For_200_Words()
    {
        var body = BuildBody(200, SingleSpace);

        Assert.Equal(1, ReadingTime.Calculate(body));
    }

    [Fact(DisplayName = "[QP-SMDOTNET-10-3] Returns 2 minutes for a body of 201 words")]
    public void Returns_2_Minutes_For_201_Words()
    {
        var body = BuildBody(201, SingleSpace);

        Assert.Equal(2, ReadingTime.Calculate(body));
    }

    [Fact(
        DisplayName = "[QP-SMDOTNET-10-4] Returns the minimum of 1 minute for a body with a single word"
    )]
    public void Returns_Minimum_Of_1_Minute_For_A_Single_Word()
    {
        var body = BuildBody(1, SingleSpace);

        Assert.Equal(1, ReadingTime.Calculate(body));
    }

    [Fact(DisplayName = "[QP-SMDOTNET-10-5] Returns 0 minutes for a null body")]
    public void Returns_0_For_Null_Body()
    {
        Assert.Equal(0, ReadingTime.Calculate(null));
    }

    [Fact(
        DisplayName = "[QP-SMDOTNET-10-6] Returns 0 minutes for an empty or whitespace-only body"
    )]
    public void Returns_0_For_Empty_And_Whitespace_Body()
    {
        Assert.Equal(0, ReadingTime.Calculate(""));
        Assert.Equal(0, ReadingTime.Calculate(" \t\r\n  \t\r\n "));
    }

    [Fact(
        DisplayName = "[QP-SMDOTNET-10-7] Counts a mixed whitespace run between words as one separator"
    )]
    public void Counts_Mixed_Whitespace_Runs_As_One_Separator()
    {
        var body = BuildBody(201, MixedWhitespace);

        Assert.Equal(2, ReadingTime.Calculate(body));
    }

    private static string BuildBody(int wordCount, string[] separators)
    {
        var builder = new StringBuilder();
        for (var i = 0; i < wordCount; i++)
        {
            if (i > 0)
            {
                builder.Append(separators[(i - 1) % separators.Length]);
            }

            builder.Append("word");
        }

        return builder.ToString();
    }
}
