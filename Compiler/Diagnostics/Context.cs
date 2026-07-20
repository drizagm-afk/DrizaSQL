using System.Runtime.ExceptionServices;

namespace DzSQL.Diagnostics;

//DIAGNOSTIC ENUMS
public enum DiagType
{ Unexpected, Error, Warning, Info }
public enum DiagStage
{ Load, Reader, Parser, Analyzer, Writer }

//ABORT
public sealed class AbortException : Exception
{
    private AbortException(string header, Action<DiagBuilder>? message)
    {
        Header = header;
        Message = message;
    }

    public readonly string Header;
    public readonly new Action<DiagBuilder>? Message;

    public static void Abort()
    => Abort("");
    public static void Abort(string header, Action<DiagBuilder>? message = null)
    {
        AbortException e = new(header, message);

        ExceptionDispatchInfo.SetRemoteStackTrace(e, string.Empty);
        throw e;
    }
}