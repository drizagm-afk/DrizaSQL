using DzSQL.Model;

namespace DzSQL.Diagnostics;

//>>>> DEBUGGER: SOURCE
public sealed class SourceDebugger
{
    private readonly string _source;
    private readonly List<int> _lines = [0];

    public SourceDebugger(string source)
    {
        _source = source;

        for (int i = 0; i < source.Length; i++)
        {
            if (source[i] == '\n')
                _lines.Add(i + 1);
        }
    }

    public void Render(Debugger debug, Slice slice)
    {
        foreach (var line in Lines(slice))
        {
            string lineNumber = line.Number.ToString().PadRight((_lines.Count - 1).ToString().Length);
            debug.Line($"\t{lineNumber} | {line.Source}");

            if (line.MarkerLen > 0)
            {
                var marker = ' '.Repeat(line.MarkerSrt)
                    + '^' + '~'.Repeat(line.MarkerLen - 1);

                debug.Line($"\t{' '.Repeat(lineNumber.Length)} | {marker}");
            }
        }
    }
    private IEnumerable<SourceLine> Lines(Slice slice)
    {
        int srt = slice.Start;
        int end = srt + slice.Length;

        int line = 0;
        while (line < _lines.Count)
        {
            if (line + 1 < _lines.Count && _lines[line + 1] <= slice.Start)
            {
                line++;
                continue;
            }
            else if (line > 0 && slice.Start + slice.Length <= _lines[line - 1])
                break;

            //YIELD LINE
            var lineSrt = _lines[line];
            var lineEnd = line + 1 < _lines.Count ? _lines[line + 1] : _source.Length;

            var source = _source[lineSrt..lineEnd];
            source = source.Replace("\n", "").Replace("\r", "");

            var markerSrt = Math.Max(srt - lineSrt, 0);
            var markerEnd = Math.Clamp(end - lineSrt, 0, lineEnd);

            yield return new(line, source, markerSrt, markerEnd - markerSrt);
            line++;
        }
    }

    private readonly struct SourceLine(int number, string source, int markerSrt, int markerLen)
    {
        public int Number => number;
        public string Source => source;
        public int MarkerSrt => markerSrt;
        public int MarkerLen => markerLen;
    }
}