namespace DynamicIsland.Activities;

/// <summary>A view that needs to know whether it is on screen, so as not to use CPU when it isn't.</summary>
public interface IIslandView
{
    bool IsShown { set; }
}
