using System.Text;

namespace DzSQL.Diagnostics;

//>>>> DEBUGGER: GRAPH
partial class Debugger
{
    const string GRAPH_TAB = " │  ";
    const string GRAPH_TAB_CONN = " ├─ ";
    const string GRAPH_EMPTY = "    ";
    const string GRAPH_EMPTY_CONN = " └─ ";

    private readonly List<int> _tabs = [];
    private bool _connTab = false;

    private void InitGraph()
    {
        _graphNewline = false;

        _tabs.Clear();
        _connTab = false;
    }
    private void InitNode()
    {
        _tabs[^1]--;
        _connTab = true;
    }

    private void Enter(int nodeCount)
    => _tabs.Add(nodeCount);
    private void Exit()
    {
        GraphNode();
        _tabs.RemoveLast();
    }

    bool _graphNewline = false;
    private void GraphNode()
    {
        if (_graphNewline)
            return;

        _graphNewline = true;
        GraphLine("");
    }
    private void GraphNode(string source)
    {
        _graphNewline = false;
        foreach (var line in source.Split('\n'))
            GraphLine(line);
    }
    private void GraphLine(string line)
    {
        StringBuilder builder = new();
        for (int i = 0; i < _tabs.Count; i++)
        {
            var isConn = _connTab && i + 1 == _tabs.Count;

            if (_tabs[i] > 0)
                builder.Append(Expr.If(isConn, GRAPH_TAB_CONN, GRAPH_TAB));
            else
                builder.Append(Expr.If(isConn, GRAPH_EMPTY_CONN, GRAPH_EMPTY));
        }

        builder.Append(line);
        Line(builder.ToString());

        _connTab = false;
    }
}