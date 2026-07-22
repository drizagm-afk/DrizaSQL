using DzSQL.Diagnostics;
using DzSQL.Model;

namespace DzSQL.Project;

//>>>> DzPROJECT
public static class ProjectManager
{
    public static DzProject BuildProject(string name, string path)
    {
        DzProject project = new(name, path);

        //00-MAIN
        project.FindMain();

        return project;
    }
}

//DzPROJECT
public sealed partial class DzProject(string name, string path)
{
    public readonly string Name = name;
    public readonly string Path = path;

    //DIAGNOSTICS
    public readonly ProjectDiags Diags = new();

    //MAIN FILE
    public string Main { get; internal set; } = "";
    internal void FindMain()
    {
        Diags.StartStage(DiagStage.Load);

        //FIND MAIN
        var mainName = Name;

        var files = Directory.EnumerateFiles(Path, $"{mainName}.dzsql", SearchOption.AllDirectories).ToList();
        if (files.Count > 1)
        {
            Diags.Abort("Main File Not Found", $"Ambiguity between {string.Join(", ", files)}");
            return;
        }
        else if (files.Count == 0)
        {
            Diags.Abort("Main File Not Found", $"No '{mainName}.dzsql' file was found {(
                $"use 'dzsql [name]' for named dzsql files".If(mainName == "")
            )}");
            return;
        }

        Main = files[0];
    }
}

//>>>> DzPROJECT NODES
partial class DzProject
{
    //FILES
    public DzProjectNode Root { get; private set; }
    public DzProjectNode AddMainFile()
    {
        var file = FileManager.BuildFile(Main);
        Diags.InitFileDiags(file);

        return Root = new(file);
    }
    public DzProjectNode AddFile(DzProjectNode parent, string path)
    {
        var file = FileManager.BuildFile(path);
        Diags.InitFileDiags(file);

        DzProjectNode node = new(file);
        parent.Children.Add(node);
        return node;
    }

    public IEnumerable<DzFile> GetFiles()
    {
        var stack = new Stack<DzProjectNode>();
        stack.Push(Root);

        while (stack.Count > 0)
        {
            var node = stack.Pop();
            yield return node.File;

            for (int i = node.Children.Count - 1; i >= 0; i--)
                stack.Push(node.Children[i]);
        }
    }
}

//DzPROJECT NODES
public readonly struct DzProjectNode(DzFile file)
{
    public DzFile File => file;
    public readonly List<DzProjectNode> Children = [];
}