namespace WinGetScout.Tests;

public sealed class UiTextTests
{
    [Theory]
    [InlineData ("plain ASCII")]
    [InlineData ("A界Z")]
    [InlineData ("A👩‍💻Z")]
    [InlineData ("e\u0301Z")]
    [InlineData ("A\tZ")]
    [InlineData ("🇺🇸✈️Z")]
    [InlineData ("")]
    public void ClippingMatchesTerminalGuiGraphemeWidthsAcrossBoundaries (string text)
    {
        // Compare the allocation-free path against the previous implementation using
        // Terminal.Gui 2.6.0's actual width calculation (including Wcwidth 5.0.2).
        for (int width = 0; width <= text.GetColumns () + 1; width++)
        {
            StringBuilder expected = new ();
            int used = 0;
            var elements = System.Globalization.StringInfo.GetTextElementEnumerator (text);
            while (width > 0 && elements.MoveNext ())
            {
                string element = elements.GetTextElement ();
                int columns = element.GetColumns ();
                if (used + columns > width) break;
                expected.Append (element);
                used += columns;
            }
            Assert.Equal (expected.ToString (), UiText.TakeColumns (text, width));
        }
    }

    [Theory]
    [InlineData ("A界Z", 2, "A")]
    [InlineData ("A界Z", 3, "A界")]
    [InlineData ("A👩‍💻Z", 3, "A👩‍💻")]
    [InlineData ("e\u0301Z", 1, "e\u0301")]
    [InlineData ("A\tZ", 1, "A\t")]
    [InlineData ("🇺🇸Z", 1, "")]
    public void ClippingKeepsWholeGraphemesWithinTheTerminalWidth (string text, int width, string expected)
    {
        Assert.Equal (expected, UiText.TakeColumns (text, width));
    }
}
