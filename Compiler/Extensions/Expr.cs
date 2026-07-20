//>>>> EXPR
public static partial class Expr { }

//>>>> EXPR: IF
partial class Expr
{
    public static T If<T>(bool cond, T onTrue, T onFalse)
    {
        if (cond)
            return onTrue;

        return onFalse;
    }
    public static string If(this string onTrue, bool cond)
    {
        if (cond)
            return onTrue;

        return "";
    }
}