using System;
using System.Collections.Generic;
using System.CommandLine;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

using VersionTool.Services;
using VersionTool.Models;

namespace VersionTool.Commands;

public class MergeCommit
{
    public static Command Create()
    {
        var hashesArg = new Argument<string[]>("hashes")
        {
            Description = "One or more short or full commit hashes to search for",
            Arity = ArgumentArity.OneOrMore
        };

        var limitOption = new Option<int>("--limit", ["-l"])
        {
            Description = "Max number of commits to scan",
            DefaultValueFactory = parseResult => 50
        };
        var outputOption = new Option<string>("--output", ["-o"])
        {
            Description = "Output format: plain | json",
            DefaultValueFactory = parseResult => "plain",
        };

        var cmd = new Command("merge-commit", "Find the merge commit for .NET project file versions")
        {
            limitOption,
            outputOption,
            hashesArg
        };

        cmd.SetAction(parseResult =>
        {
            var context = Program.CurrentContext;

            var hashes = parseResult.GetValue(hashesArg) ?? Array.Empty<string>();
            var limit = parseResult.GetValue(limitOption);
            var output = parseResult.GetValue(outputOption);
            bool debug = parseResult.GetValue(Program.DebugOption);
            bool quiet = parseResult.GetValue(Program.QuietOption);

            if (debug && !quiet)
                Console.WriteLine($"Using solution root: {context.SolutionDirectory}");

            // Strip leading '^' (common in git range syntax)
            var searches = hashes
                .Select(h => h.TrimStart('^'))
                .Select(h => h.Length > 7 ? h[..7] : h)
                .ToList();

            if (searches.Count == 0)
            {
                if (!quiet)
                    Console.Error.WriteLine($"Application '{context.ModuleName}' - No commit hashes provided.");

                Environment.Exit(3);
            }

            if (debug && !quiet)
                Console.Error.WriteLine($"Application '{context.ModuleName}' - [debug] Searching for: '{string.Join(", ", searches)}'");

            // --- Step 3: Open git repo ---
            using var repo = GitHelper.OpenRepository(context.GitDirectory, quiet);

            if (repo == null)
            {
                if (!quiet)
                    Console.Error.WriteLine($"Git Repository '{context.GitDirectory}': Open Repository failed!");

                Environment.Exit(1);
            }

            Console.WriteLine("GetHistory() - do ...");

            var history = GitHelper.GetHistory(repo, limit, debug, quiet);

            if (!history.Success)
            {
                if (!quiet)
                    Console.Error.WriteLine($"Git Repository '{context.GitDirectory}': Read History failed!");

                Environment.Exit(1);
            }

            if (debug && !quiet)
                Console.WriteLine($"Git History: {history.Commits.Count} Commits fetched.");

            // Build a lookup dictionary by short hash
            var commitMap = history.Commits
                .Where(c => !string.IsNullOrEmpty(c.HashShort))
                .ToDictionary(c => c.HashShort);

            var results = new Dictionary<string, object?>();
            int exitCode = 0;

            foreach (var search in searches)
            {
                if (!commitMap.TryGetValue(search, out var found))
                {
                    results[search] = null;
                    exitCode = 1;
                    continue;
                }

                var merge = GitHelper.FindMergeCommit(history.Commits, found);

                Console.WriteLine(string.Format("Merge Commit Data:"));

                var opts = new JsonSerializerOptions { WriteIndented = true };

                Console.WriteLine(JsonSerializer.Serialize(merge, opts));

                results[search] = new { origin = found, merge };
            }

            // --- Step 5: Print results ---
            if (output == "json")
            {
                var opts = new JsonSerializerOptions { WriteIndented = true };

                Console.WriteLine(JsonSerializer.Serialize(results, opts));
            }
            else
            {
                Console.WriteLine($"Application '{context.ModuleName}' - Version Commits:");

                foreach (var (search, value) in results)
                {
                    if (value is null)
                    {
                        Console.WriteLine($"{search} - no entry found");
                        continue;
                    }

                    // Use reflection-friendly dynamic to unpack anonymous type
                    dynamic entry = value;
                    CommitInfo? merge = entry.merge;
                    CommitInfo origin = entry.origin;

                    if (merge is not null && merge.Author is not null)
                    {
                        Console.WriteLine(
                            $"{merge.HashShort}/{merge.Hash} by '{merge.Author.Name}/{merge.Author.Email}'");
                    }
                    else if (origin.Author is not null)
                    {
                        Console.WriteLine(
                            $"{origin.HashShort}/{origin.Hash} by '{origin.Author.Name}/{origin.Author.Email}'");
                    }
                }
            }

            Environment.Exit(exitCode);
        });

        return cmd;
    }
}
