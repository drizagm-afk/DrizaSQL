using DzSQL.Model;
using DzSQL.Project;

namespace DzSQL.Diagnostics;

//>>>> MODEL
public sealed class Diags(DzProject project)
{
    public readonly DzProject Project = project;

    //ENTRIES
    internal readonly Dictionary<DiagStage, List<DiagEntry>> Entries = [];

    private void AddEntry(DiagType type, Slice slice, string caller, string header, Action<DiagBuilder>? builder = null)
    {
        DiagBuilder message = new();
        builder?.Invoke(message);

        //SLICE TO SLICETREE
        var stage = Project.Diags.Stage;
        if (!Entries.TryGetValue(stage, out var list))
            list = Entries[stage] = [];

        list.Add(new(Project.Diags.Stage, type, slice, caller, header, message));
    }

    public void AddUnexpected(Slice slice)
    {
        if (_errors.Count > 0)
            _errors[^1] = true;
        
        Project.Diags.InvalidateStage();
        AddEntry(DiagType.Unexpected, slice, "", "", null);
    }
    public void AddError(Slice slice, string caller, string header, Action<DiagBuilder>? message = null)
    {
        if (_errors.Count > 0)
            _errors[^1] = true;
        
        Project.Diags.InvalidateStage();
        AddEntry(DiagType.Error, slice, caller, header, message);
    }
    public void AddWarning(Slice slice, string caller, string header, Action<DiagBuilder>? message = null)
    => AddEntry(DiagType.Warning, slice, caller, header, message);
    public void AddInfo(Slice slice, string caller, string header, Action<DiagBuilder>? message = null)
    => AddEntry(DiagType.Warning, slice, caller, header, message);

    //ABORT
    private readonly List<bool> _errors = [];

    public bool HasErrors => _errors[^1];
    public int TrackErrors()
    {
        _errors.Add(false);
        return _errors.Count - 1;
    }
    public void EndTrack(int track)
    => _errors.RemoveAfter(track - 1);

    public void Abort(Slice slice, string caller, string header, Action<DiagBuilder>? message = null)
    {
        AddError(slice, caller, header, message);
        AbortException.Abort();
    }
    public void AbortIfError()
    {
        if (!HasErrors)
            return;

        AbortException.Abort();
    }
}

//>>>> ENTRY
public sealed class DiagEntry
(DiagStage stage, DiagType type, Slice source, string caller, string header, DiagBuilder message)
{
    public DiagStage Stage => stage;
    public DiagType Type => type;

    public Slice Source => source;
    public string Caller => caller;

    public string Header => header;
    public DiagBuilder Message => message;
}

//>>>> MESSAGE BUILDER
public sealed class DiagBuilder
{
    public readonly List<DiagBlock> Blocks = [];

    public DiagBuilder AddParagraph(string paragraph)
    {
        Blocks.Add(new DiagParagraph(paragraph));
        return this;
    }
    public DiagBuilder AddCode(params Tokens tokens)
    {
        Blocks.Add(new DiagCode(tokens));
        return this;
    }
    public DiagBuilder AddNewline()
    {
        Blocks.Add(new DiagNewline());
        return this;
    }
    public DiagBuilder AddSplitter()
    {
        Blocks.Add(new DiagSplitter());
        return this;
    }
}

public interface DiagBlock { }

//PARAGRAPH
public sealed class DiagParagraph(string paragraph) : DiagBlock
{
    public string Paragraph => paragraph;
}

//CODE
public sealed class DiagCode(Tokens tokens) : DiagBlock
{
    public Tokens Tokens => tokens;
}

//NEWLINE
public sealed class DiagNewline : DiagBlock { }

//SPLITTER
public sealed class DiagSplitter : DiagBlock { }