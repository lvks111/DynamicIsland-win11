using System.IO;

namespace DynamicIsland.Services;

public static class SafeFile
{
    /// <summary>Reemplaza el archivo de una vez: si la app se corta a la mitad, queda el anterior.</summary>
    public static void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        string temporary = path + ".tmp";
        File.WriteAllText(temporary, content);
        File.Move(temporary, path, overwrite: true);
    }
}
