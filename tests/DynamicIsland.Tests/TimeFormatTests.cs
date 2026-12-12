using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class TimeFormatTests
{
    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(12, "0:12")]
    [InlineData(754, "12:34")]
    [InlineData(3599, "59:59")]
    [InlineData(3600, "1:00:00")]
    [InlineData(3723, "1:02:03")]
    public void Shows_hours_only_if_there_are_any(long seconds, string expected)
    {
        Assert.Equal(expected, TimeFormat.Format(seconds));
    }
}
