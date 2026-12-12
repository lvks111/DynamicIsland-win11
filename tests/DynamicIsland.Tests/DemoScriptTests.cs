using DynamicIsland.Demo;

namespace DynamicIsland.Tests;

public class DemoScriptTests
{
    [Theory]
    [InlineData("", false, false)]
    [InlineData("--something-else", false, false)]
    [InlineData("--demo", true, false)]
    [InlineData("--demo-loop", true, true)]
    [InlineData("--demo --demo-loop", true, true)]
    public void Only_runs_with_its_argument(string commandLine, bool isRequested, bool isLooping)
    {
        string[] args = commandLine.Split(' ');

        Assert.Equal(isRequested, DemoScript.IsRequested(args));
        Assert.Equal(isLooping, DemoScript.IsLoopRequested(args));
    }
}
