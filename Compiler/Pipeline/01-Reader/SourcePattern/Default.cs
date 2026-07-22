using System.Linq.Expressions;
using System.Text;
using DzSQL.Model;

namespace DzSQL.Reader;

//>>>> DEFAULT
public static partial class SourcePatterns
{
    public static readonly SourcePattern[] All = [
        Reader.Comment, Keyword, Operator, Group,
        StringLit, NumberLit, BoolLit, DateLit
    ];
}

//>>>> DEFAULT: BASIC
partial class SourcePatterns
{
    public static bool Keyword(SourcePatternCtx ctx)
    {
        //PREFIX
        if (!ctx.TryChar(out var c))
            return false;

        var srt = ctx.Cursor;
        var type = c switch
        {
            '$' => TokenType.DIRECT_KEYWORD,
            '@' => TokenType.ANNO_KEYWORD,
            '#' => TokenType.HASH_KEYWORD,
            _ => TokenType.KEYWORD
        };
        bool hasPrefix = type != TokenType.KEYWORD;

        //KEYWORD
        if (!hasPrefix)
            ctx.Back();
        while (ctx.TryNext(out c))
        {
            if (!char.IsLetter(c) && c != '_')
                break;
        }
        if (srt >= ctx.Cursor)
            return false;

        //BUILD
        ctx.AddToken(type, ctx.SliceSource(srt + Expr.If(hasPrefix, 1, 0), ctx.Cursor), srt);
        return true;
    }
    public static bool Operator(SourcePatternCtx ctx)
    {
        var span = ctx.AsSpan();

        //BI-OPERATORS
        if (span.StartsWith("&&")
        || span.StartsWith("||")
        || span.StartsWith("==")
        || span.StartsWith("<=")
        || span.StartsWith(">=")
        || span.StartsWith(".."))
            ctx.PushToken(TokenType.OPERATOR, 2);
        //MONO-OPERATORS
        else if (span.StartsWith('>')
        || span.StartsWith('<')
        || span.StartsWith('-')
        || span.StartsWith('?')
        || span.StartsWith('.')
        || span.StartsWith(':')
        || span.StartsWith('='))
            ctx.PushToken(TokenType.OPERATOR, 1);
        else
            return false;

        return true;
    }
    public static bool Group(SourcePatternCtx ctx)
    {
        //PREFIX
        if (!ctx.TryChar(out var srtChar) || srtChar is not ('(' or '[' or '{'))
            return false;

        var srt = ctx.Cursor;
        var endChar = srtChar switch
        {
            '(' => ')',
            '[' => ']',
            _ => '}',
        };
        var type = srtChar switch
        {
            '(' => TokenType.PAREN_GROUP,
            '[' => TokenType.BRACK_GROUP,
            _ => TokenType.BRACE_GROUP,
        };

        //ARGUMENTS
        List<Tokens> args = [];
        var matches = false;
        
        ctx.Skip();
        ctx.EnterSlot();
        while (ctx.TryChar(out var c))
        {
            if (c == endChar)
            {
                ctx.Skip();
                matches = true;
                break;
            }
            if (c is ')' or '}' or ']')
            {
                ctx.Skip();
                break;
            }
            if (c == ',')
            {
                args.Add(ctx.ExitSlot());
                ctx.EnterSlot();

                ctx.Skip();
                continue;
            }

            ctx.TryMatchAllOrSkip(newline: true);
        }
        args.Add(ctx.ExitSlot());

        if (!matches)
            return false;

        //BUILD
        ctx.AddToken(type, args, srt);
        return true;
    }
}

//>>>> DEFAULT: LITERALS
partial class SourcePatterns
{
    public static bool StringLit(SourcePatternCtx ctx)
    {
        if (!ctx.TryChar(out var srtChar) || srtChar is not ('\"' or '\''))
            return false;

        var srt = ctx.Cursor;

        //CONTENT
        var matches = false;
        while (ctx.TryNext(out var c))
        {
            if (c == srtChar)
            {
                ctx.Skip();
                matches = true;
                break;
            }
        }
        if (!matches)
            ctx.Abort(ctx.Slice(srt), "Invalid String Literal", m => m
                .AddParagraph("A String must end with \' or \"")
            );

        //BUILD
        var value = ctx.SliceSource(srt + 1, ctx.Cursor - 1);
        ctx.AddToken(TokenType.STRING_LIT, value, srt);
        return true;
    }
    public static bool NumberLit(SourcePatternCtx ctx)
    {
        var srt = ctx.Cursor;

        //CONTENT
        ctx.Back();
        var hasDot = false;
        while (ctx.TryNext(out var c))
        {
            if (char.IsDigit(c))
                continue;
            if (!hasDot && srt < ctx.Cursor && c == '.')
                hasDot = true;
            else
                break;
        }
        if (srt >= ctx.Cursor)
            return false;

        //BUILD
        if (!double.TryParse(ctx.SliceSource(srt), out var value))
            ctx.Abort(ctx.Slice(srt), "Invalid Number Literal", m => m
                .AddParagraph($"Number '{ctx.SliceSource(srt)}' out of bounds"));

        ctx.AddToken(TokenType.NUMBER_LIT, value, srt);
        return true;
    }
    public static bool BoolLit(SourcePatternCtx ctx)
    {
        var span = ctx.AsSpan();
        if (span.StartsWith("true", StringComparison.OrdinalIgnoreCase))
            ctx.PushToken(TokenType.BOOL_LIT, true, 4);
        else if (span.StartsWith("false", StringComparison.OrdinalIgnoreCase))
            ctx.PushToken(TokenType.BOOL_LIT, false, 5);
        else
            return false;

        return true;
    }
    public static bool DateLit(SourcePatternCtx ctx)
    {
        if (!ctx.TryChar(out var srtChar) || srtChar is not '/')
            return false;

        bool isNext(char ec)
        {
            if (!ctx.TryChar(out var c) || c != ec)
                return false;
            
            ctx.Skip();
            return true;
        }
        bool tryNextNumber(out string num, out Slice slice)
        {
            num = null!;
            slice = new();

            int srt = ctx.Cursor;

            //NUMBER
            ctx.Back();
            while (ctx.TryNext(out var c))
            {
                if (!char.IsDigit(c))
                    break;
            }

            if (srt >= ctx.Cursor)
                return false;

            num = ctx.SliceSource(srt);
            slice = ctx.Slice(srt);
            return true;
        }

        var srt = ctx.Cursor;
        ctx.Skip();

        //>>>> CONTENT: YEAR-MONTH-DAY
        //YEAR
        if (!tryNextNumber(out var yearNum, out var yearSlice))
            return false;

        if (!isNext('-'))
            return false;

        //MONTH
        if (!tryNextNumber(out var monthNum, out var monthSlice))
            return false;

        if (!isNext('-'))
            return false;

        //DAY
        if (!tryNextNumber(out var dayNum, out var daySlice))
            return false;

        if (!isNext('/'))
            return false;

        //>>>> BUILD
        //YEAR VALIDITY
        if (!int.TryParse(yearNum, out var year) || year == 0 || year > 9999)
        {
            year = 0;
            ctx.AddError(yearSlice, "Invalid Date Literal", m => m
                .AddParagraph($"Year '{yearNum}' out of bounds, must be between 1 and 9999")
            );
        }

        //MONTH VALIDITY
        if (!int.TryParse(monthNum, out var month) || month == 0 || month > 12)
        {
            month = 0;
            ctx.AddError(monthSlice, "Invalid Date Literal", m => m
                .AddParagraph($"Month '{monthNum}' out of bounds, must be between 1 and 12")
            );
        }

        //DAY VALIDITY
        int maxDay = int.MaxValue;
        if (year > 0 && month > 0)
            maxDay = DateTime.DaysInMonth(year, month);

        if (!int.TryParse(dayNum, out var day) || day == 0 || day > maxDay)
        {
            day = 0;
            ctx.AddError(daySlice, "Invalid Date Literal", m => m
                .AddParagraph($"Day '{dayNum}' out of bounds, must be {Expr.If(
                    month > 0, $"between 1 and {maxDay}", "greater than 1"
                )}")
            );
        }

        ctx.AbortIfError();

        ctx.AddToken(TokenType.DATE_LIT, new DateTime(year, month, day), srt);
        return true;
    }
}

//>>>> DEFAULT: PRAGMAS
partial class Reader
{
    private static DocPragmaHeader PragmaHeader(SourcePatternCtx ctx)
    {
        char c;

        //NSPACE
        var srtNspace = ctx.Cursor;
        List<string> nspaceList = [""];

        ctx.Back();
        while (ctx.TryNext(out c))
        {
            if (char.IsLetter(c) || c == '_')
                nspaceList[^1] += c;
            else if (c == '-')
                nspaceList.Add("");
            else
                break;
        }
        var nspaceSlice = ctx.Slice(srtNspace);

        if (c != ':')
        {
            nspaceList.Clear();
            nspaceSlice = new();

            ctx.SetCursor(srtNspace);
        }
        else
            ctx.Skip();

        //NAME
        var srtName = ctx.Cursor;
        string name = "";

        ctx.Back();
        while (ctx.TryNext(out c))
        {
            if (char.IsLetter(c) || c == '_')
                name += c;
            else
                break;
        }
        var nameSlice = ctx.Slice(srtName);

        //BUILD
        foreach (var ns in nspaceList)
        {
            if (string.IsNullOrWhiteSpace(ns))
            {
                ctx.AddError(nspaceSlice, "Invalid Pragma", m => m
                    .AddParagraph($"Nspace '{string.Join('-', nspaceList)}' cannot have blank names")
                );
                break;
            }
        }
        if (string.IsNullOrWhiteSpace(name))
            ctx.AddError(nameSlice, "Invalid Pragma", m => m
                .AddParagraph($"Name '{name}' cannot be blank")
            );

        return new(
            nspaceSlice, nspaceList,
            nameSlice, name
        );
    }

    public static bool Pragma(SourcePatternCtx ctx)
    {
        //PREFIX
        if (!ctx.TryChar(out var c) || c is not ('$' or '@'))
            return false;

        var srt = ctx.Cursor;
        var type = c switch
        {
            '$' => PragmaType.DIRECTIVE,
            _ => PragmaType.ANNOTATION
        };
        ctx.Skip();

        //HEADER
        var header = PragmaHeader(ctx);

        //ARGS
        List<Tokens>? args = null;

        ctx.EnterSlot();
        if (ctx.TryMatch(SourcePatterns.Group))
            args = ctx.Slot.RemoveLast().ReadValue<List<Tokens>>();

        ctx.ExitSlot();

        //BUILD
        var reader = (ctx as Reader)!;
        reader.Document.AddPragma(ctx.Slice(srt), type, header, args ?? [], !reader.Diags.HasTrackedErrors);

        return true;
    }
    public static bool Comment(SourcePatternCtx ctx)
    {
        bool isMultiline;

        var span = ctx.AsSpan();
        if (span.StartsWith("//"))
        {
            isMultiline = false;
            ctx.Skip(2);
        }
        else if (span.StartsWith("/*"))
        {
            isMultiline = true;
            ctx.Skip(2);
        }
        else
            return false;

        var reader = (ctx as Reader)!;
        var isSlotValid = reader.IsSlotValid;

        //PRAGMAS
        List<(bool, int, DocPragmaHeader, int, StringBuilder builder)> pragmas = [];

        ctx.Back();
        while (ctx.TryNext(out char c))
        {
            if (!isMultiline && c == '\n')
            {
                ctx.Skip();
                break;
            }
            else if (isMultiline && ctx.AsSpan().StartsWith("*/"))
            {
                ctx.Skip(2);
                break;
            }

            if (c == '<')
            {
                var srt = ctx.Cursor;
                ctx.Skip();

                //HEADER
                var track = reader.Diags.StartTracker();

                var header = PragmaHeader(ctx);
                bool isValid = ctx.Char == '>' && !reader.Diags.HasTrackedErrors;
                reader.Diags.StopTracker(track);
                ctx.Skip();

                //SNAPSHOT
                pragmas.Add((isValid, srt, header, ctx.Cursor, new()));
            }
            else if (pragmas.Count > 0)
                pragmas[^1].builder.Append(c);
        }

        //BUILD
        foreach (var (isValid, srt, header, srtContent, builder) in pragmas)
        {
            var content = builder.ToString();
            Slice contentSlice = new(srtContent, content.Length);

            reader.Document.AddPragma(
                new(srt, srtContent + content.Length - srt), PragmaType.COMMENT, header,
                [[new Token<string>(contentSlice, TokenType.STRING_LIT, content.Trim())]], isValid
            );
        }

        reader.SetSlotValidity(isSlotValid);
        return true;
    }
}