namespace DynamicIsland.Activities;

/// <summary>Vista que necesita saber si está en pantalla, para no gastar CPU cuando no lo está.</summary>
public interface IIslandView
{
    bool IsShown { set; }
}
