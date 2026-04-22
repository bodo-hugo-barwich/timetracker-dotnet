using System.CommandLine;
using System.CommandLine.Invocation;

using VersionTool.Commands;
using VersionTool.Services;

namespace VersionTool;

class Program
{
    /// <summary>
    /// Current command context accessible to all commands
    /// </summary>
    public static CommandContext CurrentContext { get; private set; } = new();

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

        // Create and initialize context
        // Store context as static for access by commands
        CurrentContext = CommandContext.Initialize();

        // Register subcommands
        rootCommand.Subcommands.Add(VersionTool.Commands.Version.Create());
        rootCommand.Subcommands.Add(VersionTool.Commands.ProjectList.Create());
        rootCommand.Subcommands.Add(VersionTool.Commands.MergeCommit.Create());
        rootCommand.Subcommands.Add(VersionTool.Commands.History.Create());

        return rootCommand.Parse(args).Invoke();
    }
}