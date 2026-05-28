using System;
using System.Collections.Generic;
using System.CommandLine;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using CsvHelper;
using TimeTracker.Models;
using TimeTracker.Services;

namespace TimeTracker.Commands;

public class CommandFactory
{
    private readonly Storage _storage;
    private readonly Projects _projectService;
    private readonly Tasks _taskService;

    public CommandFactory(Storage storage, Projects projectService, Tasks taskService)
    {
        _storage = storage;
        _projectService = projectService;
        _taskService = taskService;
    }

    public RootCommand BuildRootCommand()
    {
        var root = new RootCommand("Time tracking for impatient and lazy command line lovers");

        root.Subcommands.Add(BuildInitCommand());
        root.Subcommands.Add(BuildStartCommand());
        root.Subcommands.Add(BuildStopCommand());
        root.Subcommands.Add(BuildCurrentCommand());
        root.Subcommands.Add(BuildAppendCommand());
        root.Subcommands.Add(BuildContinueCommand());
        root.Subcommands.Add(BuildStatusCommand());
        root.Subcommands.Add(BuildListCommand());
        root.Subcommands.Add(BuildReportCommand());
        root.Subcommands.Add(BuildExportCommand());

        return root;
    }

    private Command BuildInitCommand()
    {
        var command = new Command("init", "Initialize tracker for the current project directory");

        var projectArg = new Argument<string?>("project")
        {
            Description = "Name of the project to initialize",
            CustomParser = ArgumentCleaner.CreateStringParser()
        };

        command.Arguments.Add(projectArg);

        command.SetAction(parseResult =>
        {
            var project = parseResult.GetValue(projectArg);

            _projectService.InitializeProject(projectName: project);
        });

        return command;
    }

    private Command BuildStartCommand()
    {
        var command = new Command("start", "Start tracking time on a task");

        var projectOption = new Option<string?>("--project", ["-p"])
        {
            Description = "Project name",
            CustomParser = ArgumentCleaner.CreateStringParser()
        };
        var tagsOption = new Option<string[]>("--tag", ["-t"])
        {
            Description = "Tags for the task",
            DefaultValueFactory = parseResult => [],
            Arity = ArgumentArity.ZeroOrMore,
            CustomParser = ArgumentCleaner.CreateStringArrayParser()
        };
        var descriptionOption = new Option<string?>("--description", ["-d"])
        {
            Description = "Task description",
            CustomParser = ArgumentCleaner.CreateStringParser()
        };
        var atOption = new Option<string?>("--at")
        {
            Description = "Start time (format: yyyy-MM-dd HH:mm)"
        };

        command.Options.Add(projectOption);
        command.Options.Add(tagsOption);
        command.Options.Add(descriptionOption);
        command.Options.Add(atOption);

        command.SetAction(parseResult =>
        {
            var project = parseResult.GetValue(projectOption);
            var tags = parseResult.GetValue(tagsOption);
            var description = parseResult.GetValue(descriptionOption);
            var at = parseResult.GetValue(atOption);

            DateTime? startTime = null;

            tags ??= [];   

            if (!string.IsNullOrEmpty(at) && DateTime.TryParse(at, out var dt))
            {
                startTime = dt;
            }

            _taskService.StartTask(project, [.. tags], description, startTime);
        });

        return command;
    }

    private Command BuildStopCommand()
    {
        var command = new Command("stop", "Stop tracking current task");

        var atOption = new Option<string?>("--at")
        {
            Description = "Stop time (format: yyyy-MM-dd HH:mm)"
        };

        command.Options.Add(atOption);

        command.SetAction(parseResult =>
        {
            var at = parseResult.GetValue(atOption);

            try
            {
                DateTime? stopTime = null;

                if (!string.IsNullOrEmpty(at) && DateTime.TryParse(at, out var dt))
                {
                    stopTime = dt;
                }

                _taskService.StopCurrentTask(stopTime);
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                Environment.Exit(1);
            }
        });

        return command;
    }

    private Command BuildCurrentCommand()
    {
        var command = new Command("current", "Show currently running task");

        command.SetAction(parseResult => _taskService.ShowCurrent());

        return command;
    }

    private Command BuildAppendCommand()
    {
        var command = new Command("append", "Continue from the last task");

        var projectOption = new Option<string?>("--project", ["-p"])
        {
            Description = "Project name"
        };
        var tagsOption = new Option<string[]>("--tag", ["-t"])
        {
            Description = "Tags for the task",
            DefaultValueFactory = parseResult => Array.Empty<string>(),
            Arity = ArgumentArity.ZeroOrMore
        };
        var descriptionOption = new Option<string?>("--description", ["-d"])
        {
            Description = "Task description"
        };
        var atOption = new Option<string?>("--at", ["-a"])
        {
            Description = "Start time (format: yyyy-MM-dd HH:mm)"
        };

        command.Options.Add(projectOption);
        command.Options.Add(tagsOption);
        command.Options.Add(descriptionOption);
        command.Options.Add(atOption);

        command.SetAction(parseResult =>
        {
            var project = parseResult.GetValue(projectOption);
            var tags = parseResult.GetValue(tagsOption);
            var description = parseResult.GetValue(descriptionOption);
            var at = parseResult.GetValue(atOption);

            tags ??= [];

            try
            {
                DateTime? startTime = null;

                if (!string.IsNullOrEmpty(at) && DateTime.TryParse(at, out var dt))
                {
                    startTime = dt;
                }

                _taskService.AppendTask(project, [.. tags], description, startTime);
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"Error: {ex.Message}");

                Environment.Exit(1);
            }
        });

        return command;
    }

    private Command BuildContinueCommand()
    {
        var command = new Command("continue", "Continue the last task");

        var tagsOption = new Option<string[]>("--tag", ["-t"])
        {
            Description = "Additional tags for the task",
            DefaultValueFactory = parseResult => Array.Empty<string>(),
            Arity = ArgumentArity.ZeroOrMore
        };
        var descriptionOption = new Option<string?>("--description", ["-d"])
        {
            Description = "Task description"
        };
        var atOption = new Option<string?>("--at", ["-a"])
        {
            Description = "Start time (format: yyyy-MM-dd HH:mm)"
        };

        command.Options.Add(tagsOption);
        command.Options.Add(descriptionOption);
        command.Options.Add(atOption);

        command.SetAction(parseResult =>
        {
            var tags = parseResult.GetValue(tagsOption);
            var description = parseResult.GetValue(descriptionOption);
            var at = parseResult.GetValue(atOption);

            tags ??= [];

            try
            {
                DateTime? startTime = null;

                if (!string.IsNullOrEmpty(at) && DateTime.TryParse(at, out var dt))
                {
                    startTime = dt;
                }

                if (String.IsNullOrEmpty(description))
                {
                    _taskService.ContinueLastTask([.. tags], null, startTime);
                }
                else
                {
                    _taskService.ContinueLastTask([.. tags], description, startTime);
                }
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                Environment.Exit(1);
            }
        });

        return command;
    }

    private Command BuildStatusCommand()
    {
        var command = new Command("status", "Show project status");

        command.SetAction(parseResult =>
        {
            var projects = _projectService.GetAllProjects();

            if (projects.Count == 0)
            {
                Console.WriteLine("No projects registered");
            }
            else
            {
                Console.WriteLine("Registered projects:");

                foreach (var (name, path) in projects)
                {
                    Console.WriteLine($"  {name}: {path}");
                }
            }
        });

        return command;
    }

    private Command BuildListCommand()
    {
        var command = new Command("list", "List tracked tasks");

        var projectOption = new Option<string?>("--project", ["-p"])
        {
            Description = "Filter by project"
        };
        var fromOption = new Option<string?>("--from", ["-f"])
        {
            Description = "From date"
        };
        var toOption = new Option<string?>("--to", ["-t"])
        {
            Description = "To date"
        };

        command.Options.Add(projectOption);
        command.Options.Add(fromOption);
        command.Options.Add(toOption);

        command.SetAction(parseResult =>
        {
            var project = parseResult.GetValue(projectOption);
            var from = parseResult.GetValue(fromOption);
            var to = parseResult.GetValue(toOption);

            DateTime? fromDate = null;
            DateTime? toDate = null;

            if (!string.IsNullOrEmpty(from) && DateTime.TryParse(from, out var f))
                fromDate = f;

            if (!string.IsNullOrEmpty(to) && DateTime.TryParse(to, out var t))
                toDate = t;

            var tasks = _storage.LoadTaskHistory(fromDate, toDate, project);

            if (tasks.Count == 0)
            {
                Console.WriteLine("No tasks found");
            }
            else
            {
                var totalDuration = TimeSpan.Zero;

                foreach (var task in tasks)
                {
                    var duration = task.Duration ?? TimeSpan.Zero;
                    totalDuration += duration;

                    var durationStr = FormatDuration(duration);
                    var startStr = task.Start.ToString("yyyy-MM-dd HH:mm:ss");
                    Console.WriteLine($"{startStr} {durationStr} {task.GetDisplayName()}");
                }
                Console.WriteLine($"\nTotal: {FormatDuration(totalDuration)}");
            }
        });

        return command;
    }

    private Command BuildReportCommand()
    {
        var command = new Command("report", "Generate a time report grouped by project");

        var projectOption = new Option<string?>("--project", ["-p"])
        {
            Description = "Filter by project"
        };
        var thisOption = new Option<string?>("--this")
        {
            Description = "Time period: day, week, month, or 'YYYY-MM-DD' for specific date"
        };
        var fromOption = new Option<string?>("--from", ["-f"])
        {
            Description = "From date"
        };
        var toOption = new Option<string?>("--to", ["-t"])
        {
            Description = "To date"
        };

        command.Options.Add(projectOption);
        command.Options.Add(thisOption);
        command.Options.Add(fromOption);
        command.Options.Add(toOption);

        command.SetAction(parseResult =>
        {
            var project = parseResult.GetValue(projectOption);
            var thisPeriod = parseResult.GetValue(thisOption);
            string? from = parseResult.GetValue(fromOption);
            string? to = parseResult.GetValue(toOption);

            DateTime? fromDate = null;
            DateTime? toDate = null;

            if (!string.IsNullOrEmpty(from) && DateTime.TryParse(from, out var f))
                fromDate = f;

            if (!string.IsNullOrEmpty(to) && DateTime.TryParse(to, out var t))
                toDate = t;

            // Parse time period
            if (!string.IsNullOrEmpty(thisPeriod))
            {
                var now = DateTime.Now;
                switch (thisPeriod.ToLower())
                {
                    case "day":
                        fromDate ??= now.Date;
                        toDate ??= now.Date.AddDays(1).AddSeconds(-1);
                        break;
                    case "week":
                        var dayOfWeek = (int)now.DayOfWeek;
                        var daysToMonday = dayOfWeek == 0 ? 6 : dayOfWeek - 1;
                        fromDate ??= now.Date.AddDays(-daysToMonday);
                        toDate ??= fromDate.Value.AddDays(7).AddSeconds(-1);
                        break;
                    case "month":
                        fromDate ??= new DateTime(now.Year, now.Month, 1);
                        toDate ??= fromDate.Value.AddMonths(1).AddSeconds(-1);
                        break;
                    default:
                        // Try parsing as a specific date
                        if (DateTime.TryParse(thisPeriod, out var specificDate))
                        {
                            fromDate ??= specificDate.Date;
                            toDate ??= specificDate.Date.AddDays(1).AddSeconds(-1);
                        }
                        break;
                }
            }

            var tasks = _storage.LoadTaskHistory(fromDate, toDate, null);

            if (tasks.Count == 0)
            {
                Console.WriteLine("No tasks found");

                return;
            }

            // Group tasks by parent project, then by sub-project
            var projectGroups = new Dictionary<string, (TimeSpan total, Dictionary<string, TimeSpan> subprojects)>();
            var totalDuration = TimeSpan.Zero;

            foreach (var task in tasks)
            {
                var duration = task.Duration ?? TimeSpan.Zero;
                totalDuration += duration;

                // Get parent project (if any)
                var parentProject = _projectService.GetParentProjectForTask(task);
                var projectName = task.Project;

                if (!string.IsNullOrEmpty(parentProject) && parentProject != projectName)
                {
                    // This is a sub-project
                    if (!projectGroups.ContainsKey(parentProject))
                    {
                        projectGroups[parentProject] = (TimeSpan.Zero, new Dictionary<string, TimeSpan>());
                    }

                    var (parentTotal, subprojects) = projectGroups[parentProject];

                    projectGroups[parentProject] = (parentTotal + duration, subprojects);

                    if (!subprojects.ContainsKey(projectName))
                    {
                        subprojects[projectName] = TimeSpan.Zero;
                    }

                    subprojects[projectName] += duration;
                }
                else
                {
                    // This is a parent project or standalone
                    if (!projectGroups.ContainsKey(projectName))
                    {
                        projectGroups[projectName] = (TimeSpan.Zero, new Dictionary<string, TimeSpan>());
                    }

                    var (parentTotal, subprojects) = projectGroups[projectName];

                    projectGroups[projectName] = (parentTotal + duration, subprojects);
                }
            }

            // Print report
            foreach (var (projectName, (parentTotal, subprojects)) in projectGroups.OrderByDescending(x => x.Value.total))
            {
                Console.WriteLine($"{projectName,-24} {FormatDuration(parentTotal)}");

                // Print sub-projects
                foreach (var (subprojName, subprojDuration) in subprojects.OrderByDescending(x => x.Value))
                {
                    Console.WriteLine($"   {subprojName,-21} {FormatDuration(subprojDuration)}");
                }
            }

            Console.WriteLine($"{"total",-24} {FormatDuration(totalDuration)}");
        });

        return command;
    }

    private static string FormatDuration(TimeSpan duration)
    {
        return $"{(int)duration.TotalHours:D2}:{duration.Minutes:D2}:{duration.Seconds:D2}";
    }

    private Command BuildExportCommand()
    {
        var command = new Command("export", "Export tasks to CSV file");

        var fileOption = new Option<string>("--file", ["-f"])
        {
            Description = "Output CSV file path (required)",
            Required = true
        };
        var projectOption = new Option<string?>("--project", ["-p"])
        {
            Description = "Filter by project"
        };
        var fromOption = new Option<string?>("--from", ["-f"])
        {
            Description = "Start date (format: yyyy-MM-dd or yyyy-MM-dd HH:mm)"
        };
        var toOption = new Option<string?>("--to", ["-t"])
        {
            Description = "End date (format: yyyy-MM-dd or yyyy-MM-dd HH:mm)"
        };

        command.Options.Add(fileOption);
        command.Options.Add(projectOption);
        command.Options.Add(fromOption);
        command.Options.Add(toOption);

        command.SetAction(parseResult =>
        {
            var file = parseResult.GetValue(fileOption);
            var project = parseResult.GetValue(projectOption);
            var from = parseResult.GetValue(fromOption);
            var to = parseResult.GetValue(toOption);

            if (file == null)
            {
                Console.Error.WriteLine("Error: Output file path is required");

                Environment.Exit(1);
            }

            try
            {
                DateTime? fromDate = null;
                DateTime? toDate = null;

                if (!string.IsNullOrEmpty(from) && DateTime.TryParse(from, out var f))
                    fromDate = f;

                if (!string.IsNullOrEmpty(to) && DateTime.TryParse(to, out var t))
                    toDate = t;

                var tasks = _storage.LoadTaskHistory(fromDate, toDate, project);

                if (tasks.Count == 0)
                {
                    Console.WriteLine("No tasks found to export");
                    return;
                }

                // Export to CSV using CsvHelper
                using (var stream = new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream, System.Text.Encoding.UTF8))
                using (var csv = new CsvWriter(writer, CultureInfo.InvariantCulture))
                {
                    // Write header
                    csv.WriteField("Project");
                    csv.WriteField("Tags");
                    csv.WriteField("Duration");
                    csv.WriteField("Start");
                    csv.WriteField("Stop");
                    csv.NextRecord();

                    // Write task records
                    foreach (var task in tasks.OrderBy(t => t.Start))
                    {
                        var duration = task.Duration ?? TimeSpan.Zero;
                        var durationStr = FormatDuration(duration);
                        var startStr = task.Start.ToString("dd.MM.yyyy HH:mm:ss");
                        var stopStr = task.Stop?.ToString("dd.MM.yyyy HH:mm:ss") ?? "";
                        var tagsStr = task.Tags != null && task.Tags.Count > 0
                            ? string.Join(", ", task.Tags)
                            : "";

                        csv.WriteField(task.Project);
                        csv.WriteField(tagsStr);
                        csv.WriteField(durationStr);
                        csv.WriteField(startStr);
                        csv.WriteField(stopStr);
                        csv.NextRecord();
                    }
                }

                Console.WriteLine($"Exported {tasks.Count} tasks to {Path.GetFullPath(file)}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                Environment.Exit(1);
            }
        });

        return command;
    }
}
