using System.CommandLine;
using System.IO;
using LibGit2Sharp;
using System.Text.Json;

using VersionTool.Services;
using VersionTool.Models;

namespace VersionTool.Commands;

public class Version
{
    public static Command Create(Option<bool> debugOption, Option<bool> quietOption)
    {
        var outputOption = new Option<string>("--output", ["-o"])
        {
            Description = "Output format: plain | json",
            DefaultValueFactory = parseResult => "plain",
        };

        var searchArg = new Argument<string[]>("projects")
        {
            Description = "Project names to search for (e.g. MyProject) - defaults to all if none given",
            Arity = ArgumentArity.OneOrMore
        };

        var cmd = new Command("version", "Find the merge commit for .NET project file versions")
        {
            outputOption,
            searchArg
        };

        cmd.SetAction(parseResult =>
        {
            var moduleName = "version-tool";
            var moduleRes = 0;

            var searches = parseResult.GetValue(searchArg) ?? Array.Empty<string>();
            var output = parseResult.GetValue(outputOption);
            bool debug = parseResult.GetValue(Program.DebugOption);
            bool quiet = parseResult.GetValue(Program.QuietOption);

            // --- Step 1: Find solution root ---
            var solutionDirectory = ProjectFiles.FindSolutionDirectory();

            if (debug && !quiet)
                Console.WriteLine($"Using solution root: {solutionDirectory}");

            // --- Step 2: List all .csproj/.vbproj files ---
            var fileResult = ProjectFiles.ListProjectFiles(solutionDirectory);

            if (debug && !quiet)
            {
                Console.WriteLine($"Project Files: '{fileResult.Files.Count}' Files found:\n{String.Join("\n", fileResult.Files)}");
            }

            var gitDirectory = Path.Combine(solutionDirectory, ".git");

            if (!Directory.Exists(gitDirectory))
            {
                if(!quiet)
                    Console.Error.WriteLine($"Git Directory '{gitDirectory}': Directory does not exist!");

                Environment.Exit(1);
            }

            // --- Step 3: Open git repo ---
            using var repo = GitBlame.OpenRepository(gitDirectory, quiet);

            if (repo == null)
            {
                if (!quiet)
                    Console.Error.WriteLine($"Git Repository '{gitDirectory}': Open Repository failed!");

                Environment.Exit(1);
            }

            // --- Step 4: Process each project ---
            var versionsRes = new Dictionary<string, ProjectVersion>();

            foreach (var file in fileResult.Files)
            {
                var projectName = ProjectFiles.GetProjectName(file);
                var project = ProjectParser.Parse(solutionDirectory, file, quiet);

                if (debug && !quiet)
                    Console.WriteLine($"Project '{projectName}': Version found: '{project?.ToString() ?? "null"}'");

                // If user specified projects, skip others
                if (searches.Length > 0 && !searches.Contains(projectName))
                    continue;

                if (project == null)
                {
                    if (!quiet)
                        Console.Error.WriteLine($"Project File '{file}': No version found!");

                    moduleRes = 1;

                    // Add an empty project to the results to indicate the file was processed but no version was found
                    versionsRes[projectName] = new ProjectVersion
                    {
                        Name = projectName,
                        File = file,
                        Version = "",
                        Commit = ""
                    };

                    // Do not add the empty project to the result
                    continue;
                }                

                project.Commit = project != null
                    ? GitBlame.FindVersionCommit(repo, file, project.Version, debug) 
                    : "";

                versionsRes[projectName] = project!;
            }

            // --- Step 5: Print results ---
            PrintResults(moduleName, versionsRes, output, debug, ref moduleRes);

            Environment.Exit(moduleRes);
        });

        return cmd;
    }

    private static void PrintResults(
        string moduleName,
        Dictionary<string, ProjectVersion> versionsRes,
        string? output,
        bool debug,
        ref int moduleRes)
    {
        if (output == null)
            output = "plain";

        switch (output.ToLowerInvariant())
        {
            case "plain":
                Console.WriteLine($"script '{moduleName}' - Project Versions:");

                foreach (var (project, v) in versionsRes)
                {
                    if (v.Version != "")
                        Console.WriteLine($"{project}@{v.File}={v.Version}@{v.Commit}");
                    else
                    {
                        Console.WriteLine($"Project File '{v.File}': No version found!");
                        moduleRes = 1;
                    }
                }
                break;

            case "json":
                Console.WriteLine(JsonSerializer.Serialize(versionsRes, new JsonSerializerOptions
                {
                    WriteIndented = true
                }));
                break;

            default:
                Console.WriteLine($"script '{moduleName}' - Project Versions:\n{JsonSerializer.Serialize(versionsRes)}");
                break;
        }
    }
}
