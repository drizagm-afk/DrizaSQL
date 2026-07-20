namespace DzSQL.Model;

//>>>> ELEMENT
public sealed partial class DocModel
{
    public readonly List<DocElement> Elements = [];

    private void InitElement(DocElement elem, Slice source, bool isValid)
    {
        elem.Pragmas = _pragmas;
        _pragmas = [];

        elem.Source = source;
        elem.IsValid = isValid;
    }
}

//ELEMENT
public abstract class DocElement
{
    public DocElement? Parent { get; internal set; } = null;
    public readonly List<DocElement> Children = [];

    //INJECTED
    public List<DocPragma> Pragmas { get; internal set; } = null!;
    public Slice Source { get; internal set; }
    public bool IsValid { get; internal set; }
}

//>>>> ELEMENT: SECTION
partial class DocModel
{
    private readonly Stack<(int tab, DocSection section)> _sectionStack = [];
    internal int LastSectionTab()
    {
        if (_sectionStack.TryPeek(out var o))
            return o.tab;
        
        return 0;
    }

    public void AddSection(int sectionTab, Slice source, string name, bool isValid)
    {
        DocSection section = new(name);
        InitElement(section, source, isValid);

        //HIERARCHY
        _nodeStack.Clear();

        while (_sectionStack.TryPeek(out var o))
        {
            if (o.tab < sectionTab)
            {
                o.section.Children.Add(section);
                section.Parent = o.section;
                break;
            }

            _sectionStack.Pop();
        }
        if (_sectionStack.Count == 0)
            Elements.Add(section);

        _sectionStack.Push((sectionTab, section));
    }
}

//SECTION
public sealed class DocSection(string name) : DocElement
{
    public string Name => name;

    public DocSection? SuperSection => Parent as DocSection;
}

//>>>> ELEMENT: NODE
partial class DocModel
{
    private readonly Stack<(int tab, DocNode node)> _nodeStack = [];

    public void AddNode(int tab, Slice source, Tokens tokens, bool isValid)
    {
        DocNode node = new(tokens);
        InitElement(node, source, isValid);

        //HIERARCHY
        if (_sectionStack.TryPeek(out var s))
            node.Section = s.section;

        while (_nodeStack.TryPeek(out var o))
        {
            if (o.tab < tab)
            {
                o.node.Children.Add(node);
                node.Parent = o.node;
                break;
            }

            _nodeStack.Pop();
        }
        if (_nodeStack.Count == 0)
        {
            if (node.Section != null)
            {
                node.Section.Children.Add(node);
                node.Parent = node.Section;
            }
            else
                Elements.Add(node);
        }

        _nodeStack.Push((tab, node));
    }
}

//NODE
public sealed class DocNode(Tokens tokens) : DocElement
{
    public Tokens Tokens => tokens;

    public DocSection? Section;
    public DocNode? SuperNode => Parent as DocNode;
}