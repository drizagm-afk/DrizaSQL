using System.ComponentModel.DataAnnotations.Schema;
using DzSQL.Diagnostics;
using DzSQL.Model;
using DzSQL.Project;

namespace DzSQL.Reader;

//>>>> READER
public static class ReaderManager
{
    public static Reader Reader(DzProject project)
    => new(project);
}

//READER
public sealed partial class Reader(DzProject project)
{
    public readonly DzProject Project = project;
    public DocModel Model => Project.Document;
    public GlobalDiags GlobalDiags => Project.Diags;

    public void Read()
    {
        Project.Diags.StartStage(DiagStage.Reader);
        ReadFile(Project.Main);
    }

    //>>>> READ FILE
    private int _sectionTab = 0;
    private void ReadFile(string path)
    {
        EnterFile(path);
        CompilerConsole.StartProcess("Reading", path);

        while (HasNext())
        {
            //TABS
            int tabs = 0;

            Back();
            while (TryNext(out var c))
            {
                if (c == ' ')
                    tabs++;
                else if (c == '\t')
                    tabs += 4;
                else
                    break;
            }

            //PRAGMAS && SECTIONS
            while (true)
            {
                if (TryWhitespace())
                    continue;
                
                //PRAGMA
                if (TryMatch(Pragma))
                    continue;
                
                if (TryMatch(Comment))
                    continue;
                
                //SECTION
                if (TryMatch(Section))
                    continue;

                break;
            }

            //NODES
            EnterSlot();
            while (HasNext())
            {
                if (TryNewline())
                    break;

                TryMatchAllOrSkip();
            }
            var tokens = ExitSlot(out var isValid);

            if (tokens.Count == 0)
                continue;

            //NODE: INCLUDE
            try
            {
                if (Include(tokens))
                    continue;
            }
            catch (AbortException) { continue; }

            //BUILD
            Model.AddNode(tabs, tokens.Source(), tokens, isValid);
        }
        CompilerConsole.PauseProcess("Reading");
        ExitFile();
    }

    //SECTION
    private bool Section(SourcePatternCtx ctx)
    {
        if (!TryChar(out var c) || c is not '[')
            return false;

        int srt = ctx.Cursor;

        //LEFT TAB
        int leftTab = 0;

        ctx.Back();
        while (ctx.TryNext(out c))
        {
            if (c != '[')
                break;

            leftTab++;
        }

        //SECTION NAME
        bool isNameValid = true;

        ctx.Back();
        while (ctx.TryNext(out c))
        {
            if (c is ']' or '\n')
                break;
            if (c is '[')
                isNameValid = false;
        }

        //RIGHT TAB
        int rightTab = 0;

        ctx.Back();
        while (ctx.TryNext(out c))
        {
            if (c != ']')
                break;

            rightTab++;
        }

        //BUILD
        var source = ctx.Slice(srt);
        var name = ctx.SliceSource(srt + leftTab, ctx.Cursor - rightTab);

        if (!isNameValid)
            ctx.AddError(source, "Invalid Section", m => m
                .AddParagraph($"Section Name '{name}' cannot contain '['")
            );
        if (leftTab != rightTab)
            ctx.AddError(source, "Invalid Section", m => m
                .AddParagraph($"Brackets must be equal in both left '{leftTab}' and right '{rightTab}' sides")
            );

        Model.AddSection(_sectionTab + leftTab, source, name, !Diags.HasErrors);
        return true;
    }

    //NODE: INCLUDE
    private bool Include(Tokens tokens)
    {
        if (tokens[0] is not Token<string> kw || kw.Type != TokenType.KEYWORD
        || !string.Equals(kw.Value, "include", StringComparison.OrdinalIgnoreCase))
            return false;

        if (tokens.Count > 2)
            Diags.AddUnexpected(tokens[2].Source + tokens[^1].Source);

        var source = tokens.Source();

        //VALIDATE PATH
        string path = "";
        try
        {
            if (tokens.Count == 1)
                AbortException.Abort();

            path = tokens[1].ReadValue<string>();

            //VALIDATE FORMAT
            var dir = Path.GetDirectoryName(File.Path)!;
            path = Path.Combine(dir, path);
        }
        catch
        {
            Diags.Abort(source, "SYSTEM", "Invalid File Include", m => m
                .AddParagraph($"Include must direct to a valid File Path '{Path.GetFullPath(path)}'")
            );
            return true;
        }

        if (!System.IO.File.Exists(path))
            Diags.Abort(source, "SYSTEM", "Invalid File Include", m => m
                .AddParagraph($"Include must direct to an existing File Path '{Path.GetFullPath(path)}'")
            );

        //VALIDATE DEPENDENCY
        for (int i = 0; i < _fileStack.Count; i++)
        {
            if (_fileStack[i].Path == path)
            {
                List<string> cycle = [path];
                for (int f = i + 1; f < _fileStack.Count; f++)
                    cycle.Add(_fileStack[i].Path);

                Diags.Abort(source, "SYSTEM", "Invalid File Include", m => m
                    .AddParagraph($"Include directs to a cyclic dependency: {cycle.Select(p => $"File '{p}' -> ")} File '{path}'")
                );
            }
        }

        //INCLUDE
        var save = _i;
        var sectionTab = _sectionTab;

        _sectionTab = Model.LastSectionTab();
        ReadFile(path);

        _i = save;
        _sectionTab = sectionTab;
        return true;
    }
}