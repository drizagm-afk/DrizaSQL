using System.Text;

namespace DzSQL.Diagnostics;

//>>>> DEBUGGER: TOOLS
partial class Debugger
{
    StringBuilder _stream = new();

    //BASIC
    public void Line(string? line = null)
    => _stream.AppendLine(line);

    //LAYOUT
    private const int HeaderWidth = 78;
    private void Header(string title, char fill = '=')
    {
        title = $" {title} ";
        var pad = Math.Max(0, HeaderWidth - title.Length);
        var left = pad / 2;
        var right = pad - left;

        Line(fill.Repeat(left) + title + fill.Repeat(right));
    }
    private void SubHeader(string title, char fill = '-')
    {
        title = $"{title} ";
        var pad = Math.Max(0, HeaderWidth - title.Length);

        Line(title + fill.Repeat(pad));
    }
    private void Splitter(char fill = '/')
    => Line(fill.Repeat(HeaderWidth));

    private const int NameWidth = 8;
    private void Value(string name, string value)
    => Line(name.PadRight(NameWidth) + $": {value}");
}