using System.CommandLine;

using VersionTool.Commands;

namespace VersionTool;

class Program
{
    static public Option<bool> DebugOption = new("--debug", ["-d"])
    {
        Description = "Enable debug output",
        DefaultValueFactory = parseResult => false,
    };
    static public Option<bool> QuietOption = new("--quiet", ["-q"])
    {
        Description = "Suppress error output",
        DefaultValueFactory = parseResult => false
    };

    static int Main(string[] args)
    {
        RootCommand rootCommand = new("VersionTool - finds merge commits for .NET project file versions");
        rootCommand.Options.Add(DebugOption);
        rootCommand.Options.Add(QuietOption);

        // Register subcommands
        rootCommand.Subcommands.Add(VersionTool.Commands.Version.Create(DebugOption, QuietOption));
        rootCommand.Subcommands.Add(VersionTool.Commands.ProjectList.Create(DebugOption, QuietOption));

        return rootCommand.Parse(args).Invoke();
    }
}