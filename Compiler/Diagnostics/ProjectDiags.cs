using DzSQL.Project;

namespace DzSQL.Diagnostics;

//>>>> MODEL
public sealed class ProjectDiags
{
    //>>>> STAGE
    private DiagStage _stage;
    internal void StartStage(DiagStage stage)
    {
        _stage = stage;
        SetStageValidity(true);

        //FILES
        foreach (var (_, file) in _files)
            file.StartStage(stage);
    }

    //STAGE: VALIDITY
    private bool[] _isValid = DiagStageManager.ValidityArray();
    private void SetStageValidity(bool isValid)
    => _isValid[(int)_stage] = isValid;
    public bool IsStageValid(DiagStage stage)
    {
        if (!_isValid[(int)stage])
            return false;
        else if (stage is DiagStage.Load)
            return true;

        //FILES
        foreach (var (_, file) in _files)
        {
            if (!file.IsStageValid(stage))
                return false;
        }
        return true;
    }
    public bool IsValid()
    {
        foreach (var stage in DiagStageManager.Stages)
        {
            if (!IsStageValid(stage))
                return false;

            if (stage == _stage)
                return true;
        }
        return true;
    }

    //>>>> ENTRIES
    private readonly Dictionary<DiagStage, List<GlobalDiagEntry>> _entries = [];
    private void AddEntry(DiagType type, string header, string message)
    {
        if (!_entries.TryGetValue(_stage, out var list))
            list = _entries[_stage] = [];

        list.Add(new(_stage, type, header, message));
    }

    public void AddError(string header, string message = "")
    {
        SetStageValidity(false);
        AddEntry(DiagType.Error, header, message);
    }
    public void AddWarning(string header, string message = "")
    => AddEntry(DiagType.Warning, header, message);
    public void AddInfo(string header, string message = "")
    => AddEntry(DiagType.Info, header, message);

    //ENTRIES: GET
    public bool HasEntries(DiagStage stage)
    => _entries.ContainsKey(stage);
    public IEnumerable<GlobalDiagEntry> GetEntries(DiagStage stage)
    {
        if (_entries.TryGetValue(stage, out var list))
        {
            foreach (var entry in list)
                yield return entry;
        }
    }

    //>>>> ABORT
    public void Abort(string header, string message = "")
    {
        AddError(header, message);
        AbortException.Abort();
    }

    //>>>> FILE DIAGS
    private readonly Dictionary<DzFile, ProjectFile> _files = [];
    internal void InitFileDiags(DzFile file)
    => _files[file] = new(file);
    public FileDiags GetFileDiags(DzFile file)
    => _files[file];

    public class ProjectFile(DzFile file) : FileDiags
    {
        DzFile File = file;

        //>>>> STAGE
        private static bool IsStageFileOnly(DiagStage stage)
        => stage is DiagStage.Reader or DiagStage.Parser;
        public override bool IsStageValid(DiagStage stage)
        {
            if (IsStageFileOnly(stage))
                return File.Diags.IsStageValid(stage);
            
            return base.IsStageValid(stage);
        }

        //>>>> ENTRIES
        public override bool HasEntries(DiagStage stage)
        {
            if (IsStageFileOnly(stage))
                return File.Diags.HasEntries(stage);

            return base.HasEntries(stage);
        }
        public override IEnumerable<DiagEntry> GetEntries(DiagStage stage)
        {
            if (IsStageFileOnly(stage))
                return File.Diags.GetEntries(stage);

            return base.GetEntries(stage);
        }
    }
}