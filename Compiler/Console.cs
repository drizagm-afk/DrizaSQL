using System.Diagnostics;
using Spectre.Console;

public static class CompilerConsole
{
    public static Task Start()
    {
        RenderTitle();
        return RenderContent();
    }

    //>>>> TITLE
    private static void RenderTitle()
    {
        AnsiConsole.WriteLine(
            @"   ___      ________    __ " + "\n" +
            @"  / _ \___ / __/ __ \  / / " + "\n" +
            @" / // /_ /_\ \/ /_/ / / /__" + "\n" +
            @"/____//__/___/\___\_\/____/" + "\n"
        );
    }

    //>>>> CONTENT
    private static Task RenderContent()
    {
        return AnsiConsole.Live(RenderProcesses()).StartAsync(async ctx =>
        {
            while (!_terminated)
            {
                ctx.UpdateTarget(RenderProcesses());
                ctx.Refresh();

                await Task.Delay(1);
            }

            ctx.UpdateTarget(RenderProcesses());
            ctx.Refresh();
        });
    }

    //PROCESSES
    private static readonly string[] _spinner = ["⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏"];
    private static Grid RenderProcesses()
    {
        var grid = new Grid().Expand();
        grid.AddColumn();
        grid.AddColumn(new GridColumn().RightAligned());
        grid.AddColumn(new GridColumn().RightAligned());

        //START UP
        if (_processes.Count <= 0)
        {
            if (!_terminated)
                grid.AddRow($"[grey]○ Starting...[/]", "", "");
            else
                grid.AddRow($"[red]✘ Starting[/]", "", "");
        }

        //PROCESSES
        foreach (var process in _processes)
        {
            var spinner = _spinner[(int)process.Stopwatch.ElapsedMilliseconds % _spinner.Length];
            string header = process.State switch
            {
                ProcessState.Running => $"[yellow]{spinner}[/] {process.Name}{$" ({process.Desc})".If(process.Desc != "")}",
                ProcessState.Waiting => $"[grey]○ {process.Name}[/]",
                ProcessState.Success => $"[green]✔ {process.Name}[/]",
                _ => $"[red]✘ {process.Name}[/]",
            };
            grid.AddRow(header, $"({process.FileCount}/{_fileCount})", $"{process.Stopwatch.ElapsedMilliseconds}ms");
        }
        return grid;
    }

    private static readonly List<ProcessInfo> _processes = [];
    private static bool TryFindProcess(string name, out ProcessInfo info)
    {
        foreach (var process in _processes)
        {
            if (process.Name == name)
            {
                info = process;
                return true;
            }
        }

        info = null!;
        return false;
    }
    public static void StartProcess(string name, string desc = "")
    {
        if (!TryFindProcess(name, out var info))
        {
            info = new(name);
            _processes.Add(info);
        }

        info.Desc = desc;
        info.State = ProcessState.Running;

        info.Stopwatch.Start();
    }
    public static void PauseProcess(string name)
    {
        if (!TryFindProcess(name, out var info))
            return;

        info.Desc = "";
        info.State = ProcessState.Waiting;

        info.FileCount++;
        info.Stopwatch.Stop();
    }
    public static void EndProcess(string name, bool success = true)
    {
        if (!TryFindProcess(name, out var info))
            return;

        EndProcess(info, success);
    }
    private static void EndProcess(ProcessInfo info, bool success = true)
    {
        info.Desc = "";
        info.State = success ? ProcessState.Success : ProcessState.Failure;

        info.Stopwatch.Stop();
    }

    private static bool _terminated = false;
    public static void Terminate(bool success = true)
    {
        foreach (var process in _processes)
        {
            if (process.State is not (ProcessState.Success or ProcessState.Failure))
                EndProcess(process, success);
        }

        _terminated = true;
    }

    private class ProcessInfo(string name)
    {
        public readonly string Name = name;
        public string Desc = "";
        public ProcessState State = ProcessState.Running;

        public int FileCount = 0;
        public Stopwatch Stopwatch = new();
    }
    private enum ProcessState
    { Running, Waiting, Success, Failure }

    private static int _fileCount = 0;
    public static void AddFile()
    {
        _fileCount++;
    }
}