using DzSQL.Diagnostics;
using DzSQL.Project;

namespace DzSQL.Reader;

//>>>> CONTEXT: FILE
partial class Reader
{
    private List<DzFile> _fileStack = [];
    public DzFile EnterFile(string path)
    {
        CompilerConsole.AddFile();

        var file = Project.AddFile(path);
        _fileStack.Add(file);

        File = file;
        Init(file.Source.Content);

        return file;
    }
    public DzFile ExitFile()
    {
        var pastFile = _fileStack.RemoveLast();
        if (_fileStack.TryGetLast(out var file))
        {
            File = file;
            Init(file.Source.Content);
        }
        else
            File = null!;

        return pastFile;
    }
    public DzFile File = null!;
    public Diags Diags => File.Diags;
}