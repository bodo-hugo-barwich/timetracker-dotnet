using System;
using System.Collections.Generic;
using System.CommandLine;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

using VersionTool.Services;

namespace VersionTool.Commands;

public class History
{
    public static Command Create()
    {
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

        var historyCommand = new Command("history", "Print recent commit history")
        {
            limitOption,
            outputOption
        };

        historyCommand.SetAction(parseResult =>
        {
            var context = Program.CurrentContext;
            // var moduleRes = 0;

            var limit = parseResult.GetValue(limitOption);
            var output = parseResult.GetValue(outputOption);
            bool debug = parseResult.GetValue(Program.DebugOption);
            bool quiet = parseResult.GetValue(Program.QuietOption);

            // --- Step 3: Open git repo ---
            using var repo = GitHelper.OpenRepository(context.GitDirectory, quiet);

            if (repo == null)
            {
                if (!quiet)
                    Console.Error.WriteLine($"Git Repository '{context.GitDirectory}': Open Repository failed!");

                Environment.Exit(1);
            }

            var history = GitHelper.GetHistory(repo, limit, debug, quiet);

            if (history.Success == false)
            {
                if (!quiet)
                    Console.Error.WriteLine($"Git Repository '{context.GitDirectory}': Read History failed!");

                Environment.Exit(1);
            }

            if (output == "json")
            {
                var opts = new JsonSerializerOptions { WriteIndented = true };

                Console.WriteLine(JsonSerializer.Serialize(history.Commits, opts));
            }
            else
            {
                foreach (var c in history.Commits)
                {
                    var mergeTag = c.Merge != null ? $"[MERGE: {c.Merge.Dest} <- {c.Merge.Origin}] " : "";

                    Console.WriteLine($"{c.HashShort} {c.Author?.Name,-20} {mergeTag}{c.Message}");
                }
            }
        });

        return historyCommand;
    }
}
