using DzSQL.Model;

namespace DzSQL.Diagnostics;

//>>>> GLOBAL ENTRY
public sealed class GlobalDiagEntry
(DiagStage stage, DiagType type, string header, string message)
{
    public DiagStage Stage => stage;
    public DiagType Type => type;

    public string Header => header;
    public string Message => message;
}

//>>>> LOCAL ENTRY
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

//BLOCK
public interface DiagBlock { }
public sealed class DiagParagraph(string paragraph) : DiagBlock
{
    public string Paragraph => paragraph;
}
public sealed class DiagCode(Tokens tokens) : DiagBlock
{
    public Tokens Tokens => tokens;
}
public sealed class DiagNewline : DiagBlock { }
public sealed class DiagSplitter : DiagBlock { }