using System.Runtime.CompilerServices;
using DzSQL.Diagnostics;
using DzSQL.Model;

namespace DzSQL.Reader;

//>>>> CONTEXT
public interface SourcePatternCtx
{
    //>>>> IN
    //SOURCE
    public string SliceSource(int start);
    public string SliceSource(int start, int end);
    public string SliceSource(Slice slice);

    //SOURCE: AS STRING
    public string AsString(int length);
    public string AsString(int offset, int length);

    //SOURCE: AS SPAN
    public ReadOnlySpan<char> AsSpan();

    //CURSOR
    public int Cursor { get; }
    public int SetCursor(int cursor);

    //CURSOR: VALUE CHAR
    public char Char { get; }
    public bool TryChar(out char c);

    public char Next(int steps = 1);
    public bool TryNext(out char c, int steps = 1);
    public bool HasNext();

    //CURSOR: MOVE
    public int Skip(int steps = 1);
    public int Back(int steps = 1);

    //CURSOR: SOURCE
    public Slice Slice(int start);
    public Slice Slice(int start, int end);

    //>>>> OUT
    //TOKENS: SLOT
    public Tokens Slot { get; }
    public void EnterSlot();
    public Tokens ExitSlot();

    //TOKENS: STORE
    public void PushToken(TokenType type, int length);
    public void AddToken(TokenType type, int start);
    public void AddToken(TokenType type, int start, int end);

    public void PushToken<V>(TokenType type, V value, int length) where V : notnull;
    public void AddToken<V>(TokenType type, V value, int start) where V : notnull;
    public void AddToken<V>(TokenType type, V value, int start, int end) where V : notnull;

    //>>>> DIAGNOSTICS
    //ENTRIES
    public void AddError(Slice slice, string header, Action<DiagBuilder>? message = null, [CallerMemberName] string caller = "");
    public void AddWarning(Slice slice, string header, Action<DiagBuilder>? message = null, [CallerMemberName] string caller = "");
    public void AddInfo(Slice slice, string header, Action<DiagBuilder>? message = null, [CallerMemberName] string caller = "");

    //ABORT
    public void Abort(Slice slice, string header, Action<DiagBuilder>? message = null, [CallerMemberName] string caller = "");
    public void AbortIfError();

    //>>>> MATCH
    //MATCH
    public bool TryMatch(SourcePattern pattern);
    public bool TryMatch(params SourcePattern[] patterns);

    public bool TryMatchAll(bool newline = false);
    public void TryMatchAllOrSkip(bool newline = false);
}

//IMPLEMENT
partial class Reader : SourcePatternCtx
{
    //>>>> IN
    public void Init(string source)
    {
        _source = source + " ";
        _i = 0;
    }
    private string _source = "";
    private int _i;

    //SOURCE
    public string SliceSource(int start)
    => SliceSource(start, Cursor);
    public string SliceSource(int start, int end)
    => _source.Substring(start, end - start);
    public string SliceSource(Slice slice)
    => SliceSource(slice.Start, slice.Start + slice.Length);

    //SOURCE: AS STRING
    public string AsString(int length)
    => AsString(0, length);
    public string AsString(int offset, int length)
    => _source.Substring(_i + offset, length);

    //SOURCE: AS SPAN
    public ReadOnlySpan<char> AsSpan()
    => _source.AsSpan(_i);

    //CURSOR
    public int Cursor => _i;
    public int SetCursor(int cursor)
    {
        var save = Cursor;
        _i = cursor;

        return save;
    }

    //CURSOR: VALUE CHAR
    public char Char => _source[_i];
    public bool TryChar(out char c)
    {
        c = '\0';
        if (_source.Length <= _i)
            return false;

        c = _source[_i];
        return true;
    }

    public char Next(int steps = 1)
    => _source[_i += steps];
    public bool TryNext(out char c, int steps = 1)
    {
        c = '\0';
        if (_source.Length <= _i + steps)
            return false;

        c = _source[_i += steps];
        return true;
    }
    public bool HasNext()
    => _source.Length > _i;

    //CURSOR: MOVE
    public int Skip(int steps = 1)
    {
        var save = _i;
        _i += steps;

        return save;
    }
    public int Back(int steps = 1)
    {
        var save = _i;
        _i -= steps;

        return save;
    }

    //CURSOR: SOURCE
    public Slice Slice(int start)
    => Slice(start, Cursor);
    public Slice Slice(int start, int end)
    => new(start, end - start);

    //>>>> OUT
    //TOKENS: SLOT
    private readonly List<(Tokens tokens, bool isValid)> _tokenSlots = [];

    public Tokens Slot => _tokenSlots[^1].tokens;
    public void EnterSlot()
    => _tokenSlots.Add(([], true));
    public Tokens ExitSlot()
    => ExitSlot(out _);
    private Tokens ExitSlot(out bool isValid)
    {
        (var tokens, isValid) = _tokenSlots.RemoveLast();
        if (_tokenSlots.Count > 0)
            _tokenSlots[^1] = (Slot, _tokenSlots[^1].isValid && isValid);

        return tokens;
    }

    private bool IsSlotValid
    {
        get
        {
            if (_tokenSlots.Count > 0)
                return _tokenSlots[^1].isValid;

            return true;
        }
    }
    private void InvalidateSlot()
    => SetSlotValidity(false);
    private void SetSlotValidity(bool isValid)
    {
        if (_tokenSlots.Count > 0)
            _tokenSlots[^1] = (Slot, isValid);
    }

    //TOKENS: STORE
    public void PushToken(TokenType type, int length)
    => AddToken(type, Skip(length));
    public void AddToken(TokenType type, int start)
    => AddToken(type, start, Cursor);
    public void AddToken(TokenType type, int start, int end)
    => AddToken(type, SliceSource(start, end), start, end);

    public void PushToken<V>(TokenType type, V value, int length) where V : notnull
    => AddToken(type, value, Skip(length));
    public void AddToken<V>(TokenType type, V value, int start) where V : notnull
    => AddToken(type, value, start, Cursor);
    public void AddToken<V>(TokenType type, V value, int start, int end) where V : notnull
    => Slot.Add(new Token<V>(Slice(start, end), type, value));

    //>>>> DIAGNOSTICS
    //ENTRIES
    public void AddError(Slice slice, string header, Action<DiagBuilder>? message = null, [CallerMemberName] string caller = "")
    {
        InvalidateSlot();
        Diags.AddError(slice, caller, header, message);
    }
    public void AddWarning(Slice slice, string header, Action<DiagBuilder>? message = null, [CallerMemberName] string caller = "")
    => Diags.AddWarning(slice, caller, header, message);
    public void AddInfo(Slice slice, string header, Action<DiagBuilder>? message = null, [CallerMemberName] string caller = "")
    => Diags.AddInfo(slice, caller, header, message);

    //ABORT
    public void Abort(Slice slice, string header, Action<DiagBuilder>? message = null, [CallerMemberName] string caller = "")
    {
        InvalidateSlot();
        Diags.Abort(slice, caller, header, message);
    }
    public void AbortIfError()
    => Diags.AbortIfError();

    //>>>> MATCH
    //MATCH
    public bool TryMatch(SourcePattern pattern)
    {
        var save = Cursor;
        var track = Diags.TrackErrors();
        try
        {
            if (!pattern(this))
            {
                SetCursor(save);
                Diags.EndTrack(track);
                return false;
            }
        }
        catch (AbortException) { }

        Diags.EndTrack(track);
        return true;
    }
    public bool TryMatch(SourcePattern[] patterns)
    {
        for (int i = patterns.Length - 1; i >= 0; i--)
        {
            if (TryMatch(patterns[i]))
                return true;
        }
        return false;
    }

    public bool TryMatchAll(bool newline = false)
    {
        if (TryWhitespace())
            return true;

        if (newline && TryNewline())
            return true;

        if (TryMatch(SourcePatterns.All))
            return true;

        return false;
    }
    public void TryMatchAllOrSkip(bool newline = false)
    {
        if (TryMatchAll(newline))
            return;

        InvalidateSlot();
        Diags.AddUnexpected(Slice(Skip()));
    }

    //MATCH: WHITESPACE
    private static bool Whitespace(SourcePatternCtx ctx)
    {
        var srt = ctx.Cursor;

        ctx.Back();
        while (ctx.TryNext(out var c) && c is ' ' or '\t') { }

        if (ctx.Char is ' ' or '\t')
            ctx.Skip();

        return srt < ctx.Cursor;
    }
    public bool TryWhitespace()
    => TryMatch(Whitespace);

    //MATCH: WHITESPACE
    private static bool Newline(SourcePatternCtx ctx)
    {
        var srt = ctx.Cursor;

        ctx.Back();
        while (ctx.TryNext(out var c) && c is '\n' or '\r') { }

        return srt < ctx.Cursor;
    }
    public bool TryNewline()
    => TryMatch(Newline);
}