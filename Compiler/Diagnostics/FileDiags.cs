using DzSQL.Model;

namespace DzSQL.Diagnostics;

//>>>> FILE DIAGNOSTICS
public class FileDiags
{
    //>>>> STAGE
    private DiagStage _stage;
    internal void StartStage(DiagStage stage)
    {
        _stage = stage;
        SetStageValidity(true);
    }

    //STAGE: VALIDITY
    private bool[] _isValid = DiagStageManager.ValidityArray();
    private void SetStageValidity(bool isValid)
    => _isValid[(int)_stage] = isValid;
    public virtual bool IsStageValid(DiagStage stage)
    => _isValid[(int)stage];

    //>>>> ENTRIES
    internal readonly Dictionary<DiagStage, List<DiagEntry>> _entries = [];
    private void AddEntry(DiagType type, Slice slice, string caller, string header, Action<DiagBuilder>? builder = null)
    {
        DiagBuilder message = new();
        builder?.Invoke(message);

        //SLICE TO SLICETREE...
        var stage = _stage;
        if (!_entries.TryGetValue(stage, out var list))
            list = _entries[stage] = [];

        list.Add(new(_stage, type, slice, caller, header, message));
    }

    public void AddUnexpected(Slice slice)
    {
        TrackError();
        AddEntry(DiagType.Unexpected, slice, "", "", null);
    }
    public void AddError(Slice slice, string caller, string header, Action<DiagBuilder>? message = null)
    {
        TrackError();
        AddEntry(DiagType.Error, slice, caller, header, message);
    }
    public void AddWarning(Slice slice, string caller, string header, Action<DiagBuilder>? message = null)
    => AddEntry(DiagType.Warning, slice, caller, header, message);
    public void AddInfo(Slice slice, string caller, string header, Action<DiagBuilder>? message = null)
    => AddEntry(DiagType.Warning, slice, caller, header, message);

    //ENTRIES: GET
    public virtual bool HasEntries(DiagStage stage)
    => _entries.ContainsKey(stage);
    public virtual IEnumerable<DiagEntry> GetEntries(DiagStage stage)
    {
        if (_entries.TryGetValue(stage, out var list))
        {
            foreach (var entry in list)
                yield return entry;
        }
    }

    //ENTRIES: TRACK
    private readonly List<bool> _errors = [];

    public bool HasTrackedErrors
    {
        get
        {
            if (_errors.Count > 0)
                return _errors[^1];

            return false;
        }
    }
    public int StartTracker()
    {
        _errors.Add(false);
        return _errors.Count - 1;
    }
    public void StopTracker(int track)
    => _errors.RemoveAfter(track - 1);

    private void TrackError()
    {
        if (_errors.Count > 0)
            _errors[^1] = true;
        
        SetStageValidity(false);
    }

    //>>>> ABORT
    public void Abort(Slice slice, string caller, string header, Action<DiagBuilder>? message = null)
    {
        AddError(slice, caller, header, message);
        AbortException.Abort();
    }
    public void AbortIfError()
    {
        if (!HasTrackedErrors)
            return;

        AbortException.Abort();
    }
}