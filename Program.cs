using DzSQL;

string name = "";
if (args.Length > 0)
    name = args[0];

var console = CompilerConsole.Start();
var project = Compiler.Compile(Environment.CurrentDirectory, name);

await console;
Compiler.Debug(project);