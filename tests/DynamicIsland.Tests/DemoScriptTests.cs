using DynamicIsland.Demo;

namespace DynamicIsland.Tests;

public class DemoScriptTests
{
    [Theory]
    [InlineData("", false, false)]
    [InlineData("--otra-cosa", false, false)]
    [InlineData("--demo", true, false)]
    [InlineData("--demo-loop", true, true)]
    [InlineData("--demo --demo-loop", true, true)]
    public void Solo_se_activa_con_su_argumento(string commandLine, bool isRequested, bool isLooping)
    {
        string[] args = commandLine.Split(' ');

        Assert.Equal(isRequested, DemoScript.IsRequested(args));
        Assert.Equal(isLooping, DemoScript.IsLoopRequested(args));
    }
}
