using System.Text;
using System.Text.RegularExpressions;
using DzSQL.Model;
using DzSQL.Project;

namespace DzSQL.Diagnostics;

//>>>> DEBUGGER
public static class DebuggerManager
{
    public static Debugger BuildDebugger(this DzProject project)
    => new(project);
    public static void Debug(this DzProject project, string path)
    => project.BuildDebugger().Render(path);
}

//DEBUGGER
public sealed partial class Debugger(DzProject project)
{
    public void Render(string path)
    {
        RenderProject();

        foreach (var file in Project.GetFiles())
        {
            File = file;
            FileDiags = Diags.GetFileDiags(file);
            
            FileSource = new SourceDebugger(file.Source.Content);

            RenderFile();
            RenderDocModel();
        }

        //WRITE
        System.IO.File.WriteAllText(path, _stream.ToString());
    }

    //>>>> DEBUG: PROJECT
    //PROJECT
    private readonly DzProject Project = project;
    private readonly ProjectDiags Diags = project.Diags;

    private void RenderProject()
    {
        RenderProjectHeader();
        RenderProjectDiags();
    }
    private void RenderProjectHeader()
    {
        Header("DzSQL PROJECT" + $" {Project.Name}".If(Project.Name != ""));
        Value("Path", Path.GetFullPath(Project.Path));
        Value("Main", Expr.If(!string.IsNullOrWhiteSpace(Project.Main), Project.Main, "<NOT FOUND>"));
        Line();
    }
    private void RenderProjectDiags()
    {
        foreach (var stage in Enum.GetValues<DiagStage>())
        {
            if (!Diags.HasEntries(stage))
                continue;

            SubHeader($"{stage.ToString().ToUpper()} DIAGNOSTICS");

            foreach (var entry in Diags.GetEntries(stage))
            {
                Line($"\t[{entry.Type}] {entry.Header}");
                Message(entry);
            }
            Line();
        }
    }
    private void Message(GlobalDiagEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Message))
            return;

        foreach (var line in entry.Message.Split('\n'))
            Line($"\t{line}");
    }

    //>>>> DEBUG: FILE
    //FILE
    private DzFile File = null!;
    private FileDiags FileDiags = null!;
    private SourceDebugger FileSource = null!;

    private void RenderFile()
    {
        RenderFileHeader();
        RenderFileDiags();
    }
    private void RenderFileHeader()
    {
        Header($"DzSQL FILE", '/');
        Value("Path", Path.GetFullPath(File.Path));
        Line();
    }
    private void RenderFileDiags()
    {
        foreach (var stage in Enum.GetValues<DiagStage>())
        {
            if (!FileDiags.HasEntries(stage))
                continue;

            SubHeader($"{stage.ToString().ToUpper()} DIAGNOSTICS");

            foreach (var entry in FileDiags.GetEntries(stage))
            {
                Line($"\t[{entry.Type}] {Expr.If(entry.Type == DiagType.Unexpected, stage switch
                {
                    DiagStage.Reader => "Unexpected Characters",
                    DiagStage.Parser => "Unexpected Tokens",
                    _ => "Unexpected"
                }, entry.Header)}");
                Message(entry);
                Source(entry);
            }
            Line();
        }
    }
    private void Message(DiagEntry entry)
    {
        foreach (var block in entry.Message.Blocks)
        {
            if (block is DiagParagraph p)
            {
                if (string.IsNullOrWhiteSpace(p.Paragraph))
                    continue;

                foreach (var line in p.Paragraph.Split('\n'))
                    Line($"\t{line}");
            }
            else if (block is DiagNewline)
                Line();
        }
    }
    private void Source(DiagEntry entry)
    => FileSource.Render(this, entry.Source);

    //>>>> DEBUG: MODELS
    //DOCMODEL
    private void RenderDocModel()
    {
        SubHeader($"DOCUMENT MODEL");

        InitGraph();
        RenderDocElements(File.Document.Elements);
    }
    private void RenderDocElements(List<DocElement> elements)
    {
        Enter(elements.Count);
        foreach (var elem in elements)
        {
            if (elem.Pragmas.Count > 0)
            {
                GraphNode();
                RenderDocPragmas(elem.Pragmas);
            }

            InitNode();
            var isValid = elem.IsValid;

            if (elem is DocSection section)
                GraphNode($"[SECTION{" ✘".If(!isValid)}] {section.Name}");
            else if (elem is DocNode node)
                GraphNode($"[NODE{" ✘".If(!isValid)}] {RenderTokens(new(), node.Tokens)}");

            if (elem.Children.Count > 0)
                RenderDocElements(elem.Children);
        }
        Exit();
    }
    private void RenderDocPragmas(List<DocPragma> pragmas)
    {
        foreach (var pragma in pragmas)
        {
            var isValid = pragma.IsValid;
            var prefix = pragma.Type switch
            {
                PragmaType.DIRECTIVE => "$",
                PragmaType.ANNOTATION => "@",
                _ => "/"
            };
            var args = $"({RenderArgs(new(), pragma.Args)})".If(pragma.Args.Count > 0);

            GraphNode($"{prefix}{pragma.Header}{" ✘".If(!isValid)} {args}");
        }
    }
    private StringBuilder RenderTokens(StringBuilder builder, Tokens tokens, int tabs = 0)
    {
        builder.Append('<');
        bool isStart = true;
        foreach (var token in tokens)
        {
            if (!isStart)
                builder.Append(", ");

            isStart = false;

            //TYPE
            builder.Append(token.Type switch
            {
                TokenType.KEYWORD => "Keyword",
                TokenType.DIRECT_KEYWORD => "$Keyword",
                TokenType.ANNO_KEYWORD => "@Keyword",
                TokenType.HASH_KEYWORD => "#Keyword",
                TokenType.OPERATOR => "Operator",
                TokenType.PAREN_GROUP => "ParenGroup",
                TokenType.BRACK_GROUP => "BrackGroup",
                TokenType.BRACE_GROUP => "BraceGroup",
                TokenType.STRING_LIT => "StringLit",
                TokenType.NUMBER_LIT => "NumberLit",
                TokenType.BOOL_LIT => "BoolLit",
                TokenType.DATE_LIT => "DateLit",
                _ => "NONE"
            });
            builder.Append(' ');

            //VALUE
            if (token is Token<string> strToken)
                builder.Append($"\"{WhitespaceRegex().Replace(strToken.Value, " ")}\"");
            else if (token is Token<double> numToken)
                builder.Append($"{numToken.Value}");
            else if (token is Token<bool> boolToken)
                builder.Append($"{Expr.If(boolToken.Value, "true", "false")}");
            else if (token is Token<DateTime> dateToken)
            {
                var date = dateToken.Value;
                builder.Append($"/{date.Year}-{date.Month}-{date.Day}/");
            }
            else if (token is Token<List<Tokens>> groupToken)
            {
                builder.Append(token.Type switch
                {
                    TokenType.PAREN_GROUP => '(',
                    TokenType.BRACK_GROUP => '[',
                    _ => '{'
                });
                RenderArgs(builder, groupToken.Value, tabs);
                builder.Append(token.Type switch
                {
                    TokenType.PAREN_GROUP => ')',
                    TokenType.BRACK_GROUP => ']',
                    _ => '}'
                });
            }
        }
        builder.Append('>');

        return builder;
    }
    private StringBuilder RenderArgs(StringBuilder builder, List<Tokens> args, int tabs = 0)
    {
        if (args.Count <= 0 || args[0].Count <= 0)
            return builder;

        //ARGS
        bool isStart = true;
        foreach (var tokens in args)
        {
            if (!isStart)
                builder.Append(',');

            isStart = false;

            //TOKENS
            if (tokens.Count <= 0)
                continue;

            builder.Append('\n' + '\t'.Repeat(tabs + 1));
            RenderTokens(builder, tokens, tabs + 1);
        }
        builder.Append('\n' + '\t'.Repeat(tabs));

        return builder;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}