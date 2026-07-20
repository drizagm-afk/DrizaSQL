namespace DzSQL.Model;

//>>>> SOURCE
public partial class Source(string content)
{
    public string Content => content;

    public string Slice(Slice slice)
    => Slice(slice.Start, slice.Length);
    public string Slice(int start, int length)
    => content.Substring(start, length);

    //SPAN
    public ReadOnlySpan<char> Span => content.AsSpan();

    public ReadOnlySpan<char> AsSpan(Slice slice)
    => AsSpan(slice.Start, slice.Length);
    public ReadOnlySpan<char> AsSpan(int start, int length)
    => Span.Slice(start, length);
}

//SLICE
public readonly struct Slice(int start, int length)
{
    public int Start => start;
    public int Length => length;

    public bool IsValid => Length > 0;

    public static Slice operator +(Slice srt, Slice end)
    => new(srt.Start, end.Start + end.Length - srt.Start);
}

//>>>> TOKEN
public partial class Source
{
    private Token[] _tokens = [];
    private int _tokenCount = 0;

    public ReadOnlySpan<Token> Tokens => _tokens.AsSpan(0, _tokenCount);
    public void AddToken(Token token)
    {
        if (_tokenCount + 1 == _tokens.Length)
            Array.Resize(ref _tokens, _tokens.Length * 2);

        _tokens[_tokenCount++] = token;
    }
}

//TOKEN
public abstract class Token(Slice source, TokenType type)
{
    public Slice Source => source;
    public TokenType Type => type;

    public abstract object ReadValue();
    public V ReadValue<V>() where V : notnull
    {
        if (this is Token<V> token)
            return token.Value;
        else if (typeof(V) == typeof(object))
            return (V)ReadValue();

        return default!;
    }
}
public sealed class Token<V>(Slice source, TokenType type, V value) : Token(source, type) where V : notnull
{
    public V Value => value;
    public override object ReadValue() => Value;
}

//TOKEN TYPE
public enum TokenType
{
    //>>>> BASIC
    KEYWORD, DIRECT_KEYWORD, ANNO_KEYWORD, HASH_KEYWORD,
    OPERATOR,
    PAREN_GROUP, BRACK_GROUP, BRACE_GROUP,

    //>>>> LITERAL
    STRING_LIT, NUMBER_LIT, BOOL_LIT, DATE_LIT
}