using System.IO;
using VersionTool.Services;

namespace VersionTool.Commands;

/// <summary>
/// Holds runtime-discovered data for command execution
/// </summary>
public class CommandContext
{
    /// <summary>
    /// The name of the Application, used for logging and error messages
    /// </summary>
    public string ModuleName { get; set; } = "version-tool";

    /// <summary>
    /// The root directory of the solution
    /// </summary>
    public string SolutionDirectory { get; set; } = string.Empty;

    /// <summary>
    /// The root directory of the repository
    /// </summary>
    public string RepositoryDirectory { get; set; } = string.Empty;

    /// <summary>
    /// The .git directory path
    /// </summary>
    public string GitDirectory { get; set; } = string.Empty;

    public static CommandContext Initialize()
    {
        var context = new CommandContext
        {
            // --- Step 1: Find solution root ---
            SolutionDirectory = ProjectFiles.FindSolutionDirectory(),
        };

        // Environment.CurrentDirectory
        context.RepositoryDirectory = context.SolutionDirectory;
        context.GitDirectory = Path.Combine(context.SolutionDirectory, ".git");

        return context;
    }
}
