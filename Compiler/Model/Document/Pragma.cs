using System.Text;

namespace DzSQL.Model;

//>>>> PRAGMA
public partial class DocModel
{
    private List<DocPragma> _pragmas = [];

    public void AddPragma(Slice source, PragmaType type, DocPragmaHeader header, List<Tokens> args, bool isValid)
    {
        DocPragma pragma = new(type, header, args)
        {
            Source = source,
            IsValid = isValid
        };

        _pragmas.Add(pragma);
    }
}

//NSPACE
public class Nspace(List<string> value)
{
    public string this[int i] => value[i];
    public int Count => value.Count;

    public bool IsAssignableFrom(Nspace other)
    {
        if (Count > other.Count)
            return false;

        for (int i = 0; i < Count; i++)
        {
            if (this[i] != other[i])
                return false;
        }
        return true;
    }
    public static implicit operator Nspace(List<string> nspace)
    => new(nspace);

    //TO STRING
    public override string ToString()
    => string.Join('-', value);
}

//PRAGMA
public readonly struct DocPragmaHeader(
    Slice nspaceSource, Nspace nspace,
    Slice nameSource, string name
)
{
    public Slice NspaceSource => nspaceSource;
    public Nspace Nspace => nspace;

    public Slice NameSource => nameSource;
    public string Name => name;

    //TO STRING
    public override string ToString()
    {
        if (Nspace.Count > 0)
            return $"{Nspace}:{Name}";
        
        return Name;
    }
}
public sealed class DocPragma(PragmaType type, DocPragmaHeader header, List<Tokens> args)
{
    public PragmaType Type => type;
    public DocPragmaHeader Header => header;
    public List<Tokens> Args => args;

    //INJECTED
    public Slice Source { get; internal set; }
    public bool IsValid { get; internal set; }
}

public enum PragmaType
{ DIRECTIVE, ANNOTATION, COMMENT }