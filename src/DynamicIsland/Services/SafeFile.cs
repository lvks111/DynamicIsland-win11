using System.IO;

namespace DynamicIsland.Services;

public static class SafeFile
{
    /// <summary>Replaces the file in one go: if the app is cut off halfway, the previous one remains.</summary>
    public static void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        string temporary = path + ".tmp";
        File.WriteAllText(temporary, content);
        File.Move(temporary, path, overwrite: true);
    }
}
