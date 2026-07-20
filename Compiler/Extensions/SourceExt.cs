using DzSQL.Model;

public static class TokenExt
{
    //SOURCE
    public static Slice Source(this Tokens tokens)
    {
        var str = tokens[0].Source.Start;
        var len = tokens[^1].Source.Start + tokens[^1].Source.Length - str;

        return new(str, len);
    }
}