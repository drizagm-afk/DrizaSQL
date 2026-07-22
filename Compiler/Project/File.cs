using DzSQL.Diagnostics;
using DzSQL.Model;
using DzSQL.Reader;

namespace DzSQL.Project;

//>>>> DzFILE
public static class FileManager
{
    private static readonly Dictionary<string, DzFile> Files = [];
    public static DzFile BuildFile(string path)
    {
        CompilerConsole.AddFile();
        if (Files.TryGetValue(path, out var file))
            return file;

        file = Files[path] = new(path);
        CompileFile(file);

        return file;
    }
    public static void CompileFile(DzFile file)
    {
        //01-READ
        file.Read();

        //02-PARSE
        //file.Parse();
    }
}

//DzFILE
public sealed class DzFile(string path)
{
    public readonly string Path = path;

    //MODELS
    public readonly Source Source = new(File.ReadAllText(path));
    public readonly DocModel Document = new();

    //DIAGNOSTICS
    public readonly FileDiags Diags = new();
}