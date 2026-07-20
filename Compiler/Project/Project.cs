using DzSQL.Diagnostics;
using DzSQL.Model;

namespace DzSQL.Project;

//>>>> PROJECT
public class DzProject(string path, string name)
{
    public readonly string Name = name;
    public readonly string Path = path;
    public string Main { get; internal set; } = "";

    //MODELS
    public readonly DocModel Document = new();

    public readonly GlobalDiags Diags = new();

    //FILES
    public readonly List<DzFile> Files = [];
    public DzFile AddFile(string path)
    {
        DzFile file = new(this, path);
        Files.Add(file);

        return file;
    }
}

//>>>> FILE
public class DzFile(DzProject project, string path)
{
    public readonly string Path = path;

    //MODELS
    public readonly Source Source = new(File.ReadAllText(path));

    public readonly Diags Diags = new(project);
}