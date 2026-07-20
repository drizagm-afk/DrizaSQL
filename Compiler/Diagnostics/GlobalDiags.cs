namespace DzSQL.Diagnostics;

//>>>> MODEL
public sealed class GlobalDiags
{
    //STAGES
    public DiagStage Stage { get; private set; }
    public void StartStage(DiagStage stage)
    {
        Stage = stage;
    }

    private bool[] _hasErrors = new bool[Enum.GetValues<DiagStage>().Cast<int>().Max()];
    public void InvalidateStage()
    => _hasErrors[(int)Stage] = true;
    public bool IsStageValid(DiagStage stage)
    => !_hasErrors[(int)stage];

    //ENTRIES
    internal readonly Dictionary<DiagStage, List<GlobalDiagEntry>> Entries = [];
    private void AddEntry(DiagType type, string header, string message)
    {
        if (!Entries.TryGetValue(Stage, out var list))
            list = Entries[Stage] = [];

        list.Add(new(Stage, type, header, message));
    }

    public void AddError(string header, string message = "")
    {
        InvalidateStage();
        AddEntry(DiagType.Error, header, message);
    }
    public void AddWarning(string header, string message = "")
    => AddEntry(DiagType.Warning, header, message);
    public void AddInfo(string header, string message = "")
    => AddEntry(DiagType.Info, header, message);

    //ABORT
    public void Abort(string header, string message = "")
    {
        AddError(header, message);
        AbortException.Abort();
    }
}

//>>>> ENTRY
public sealed class GlobalDiagEntry
(DiagStage stage, DiagType type, string header, string message)
{
    public DiagStage Stage => stage;
    public DiagType Type => type;

    public string Header => header;
    public string Message => message;
}