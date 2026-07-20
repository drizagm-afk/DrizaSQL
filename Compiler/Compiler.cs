using DzSQL.Diagnostics;
using DzSQL.Project;
using DzSQL.Reader;

namespace DzSQL;

public static class Compiler
{
    //>>>> COMPILE
    public static DzProject Compile(string path, string name)
    {
        DzProject project = new(path, name);

        ReadProject(project);
        WriteProject(project);

        CompilerConsole.Terminate(success: false);
        return project;
    }

    //>>>> COMPILE: READ
    private static void ReadProject(DzProject project)
    {
        if (!FindMain(project))
            return;

        //01-READ
        var reader = ReaderManager.Reader(project);
        reader.Read();

        CompilerConsole.EndProcess("Reading", success: project.Diags.IsStageValid(DiagStage.Reader));

        //02-PARSE
        //03-ANALYZE
    }
    private static bool FindMain(DzProject project)
    {
        project.Diags.StartStage(DiagStage.Load);

        //FIND MAIN
        var mainName = project.Name;

        var files = Directory.EnumerateFiles(project.Path, $"{mainName}.dzsql", SearchOption.AllDirectories).ToList();
        if (files.Count > 1)
        {
            project.Diags.AddError("Main File Not Found", $"Ambiguity between {string.Join(", ", files)}");
            return false;
        }
        else if (files.Count == 0)
        {
            project.Diags.AddError("Main File Not Found", $"No '{mainName}.dzsql' file was found {(
                $"use 'dzsql [name]' for named dzsql files".If(mainName == "")
            )}");
            return false;
        }

        project.Main = files[0];
        return true;
    }

    //>>>> COMPILE: WRITE
    private static void WriteProject(DzProject project)
    {
        //04-WRITE
    }

    //>>>> DEBUG
    public static void Debug(DzProject project)
    {
        project.Debug(@"C:\UNI\DrizaSQL\Debug\debug.dzdiag");

        /*
        project.WriteDebugDump(@"C:\UNI\DrizaSQL\Debug\debug.dzdiag");
        */
    }
}