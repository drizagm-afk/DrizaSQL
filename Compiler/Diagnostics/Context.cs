using System.Runtime.ExceptionServices;

namespace DzSQL.Diagnostics;

//>>>> DIAG TYPE
public enum DiagType
{ Unexpected, Error, Warning, Info }

//>>>> DIAG STAGE
public static class DiagStageManager
{
    public static readonly DiagStage[] Stages = Enum.GetValues<DiagStage>();

    private static readonly int MaxStage = Stages.Cast<int>().Max();
    public static bool[] ValidityArray()
    {
        var array = new bool[MaxStage];
        Array.Fill(array, true);

        return array;
    }
}

//DIAG STAGE
public enum DiagStage
{ Load, Reader, Parser, Analyzer, Writer }

//>>>> ABORT
public sealed class AbortException : Exception
{
    private AbortException() { }

    public static void Abort()
    {
        AbortException e = new();

        ExceptionDispatchInfo.SetRemoteStackTrace(e, string.Empty);
        throw e;
    }
}