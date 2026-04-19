using System.CommandLine;

using VersionTool.Services;

namespace VersionTool.Commands;

public class ProjectList
{
    public static Command Create(Option<bool> debugOption, Option<bool> quietOption)
    {
        var cmd = new Command("list-projects", "List all .csproj/.vbproj files in the solution");

        cmd.SetAction(parseResult =>
		{
			bool debug = parseResult.GetValue(Program.DebugOption);
			bool quiet = parseResult.GetValue(Program.QuietOption);

			var solutionRoot = ProjectFiles.FindSolutionDirectory();
            var result = ProjectFiles.ListProjectFiles(solutionRoot);

            foreach (var file in result.Files)
                Console.WriteLine(file);
        });

        return cmd;
    }
}
