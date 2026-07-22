using DzSQL.Diagnostics;
using DzSQL.Project;
using DzSQL.Reader;

namespace DzSQL;

public static class Compiler
{
    //>>>> COMPILE
    public static DzProject Compile(string name, string path)
    {
        var project = ProjectManager.BuildProject(path, name);
        if (!project.Diags.IsValid())
            goto TERMINATE;

        ReadProject(project);
        if (!project.Diags.IsValid())
            goto TERMINATE;

        WriteProject(project);

    TERMINATE:
        CompilerConsole.Terminate(success: false);
        return project;
    }

    //>>>> COMPILE: READ
    private static void ReadProject(DzProject project)
    {
        project.AddMainFile();
        
        //READ FILES

        CompilerConsole.EndProcess("Reading", success: project.Diags.IsStageValid(DiagStage.Reader));
        CompilerConsole.EndProcess("Parsing", success: project.Diags.IsStageValid(DiagStage.Parser));

        //03-ANALYZE
    }

    //>>>> COMPILE: WRITE
    private static void WriteProject(DzProject project)
    {
        //04-WRITE
    }

    //>>>> DEBUG
    public static void Debug(DzProject project)
    => project.Debug(@"C:\Driza\DrizaSQL\Debug\debug.dzdiag");
}