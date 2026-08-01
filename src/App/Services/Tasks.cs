using System;
using System.Collections.Generic;

using TimeTracker.Models;

namespace TimeTracker.Services;

public class Tasks
{
    private readonly IStorage _storage;
    private readonly Projects _projectService;

    public Tasks(IStorage storage, Projects projectService)
    {
        _storage = storage;
        _projectService = projectService;
    }

    public void StartTask(string? projectName, List<string>? tags = null, string? description = null, DateTime? at = null)
    {
        // Check for running task first
        var currentTask = _storage.LoadCurrentTask();

        if (currentTask != null)
            // Stop any running task first
            StopCurrentTask(at ?? DateTime.Now);

        // Check given project for validity
        var projectInfo = _projectService.GetProjectByName(projectName);

        if (projectInfo == null)
        {
            if (string.IsNullOrEmpty(projectName))
            {
                throw new InvalidOperationException(
                    "No project found in current directory.\n" +
                    "Run 'tracker init' in your project directory first, or use 'tracker start --project <name>'");
            }
            else
            {
                throw new InvalidOperationException($"Project '{projectName}': Project does not exist or is not registered!\n" +
                    $"Run 'tracker init' in your project directory first.");
            }
        }
        else
        {
            if (string.IsNullOrEmpty(projectName))
                projectName = projectInfo.Name;

        }

        var startTime = at ?? DateTime.Now;

        Console.WriteLine($"startTime: '{startTime.ToString("yyyy-MM-dd HH:mm")}'");

        var task = new Task
        {
            Project = projectName,
            Start = startTime,
            Tags = tags ?? new List<string>(),
            Description = description
        };

        Console.WriteLine($"Task.Start: '{task.Start.ToString("yyyy-MM-dd HH:mm")}'");

        // Save task file and current reference
        _storage.SaveTaskHistory(task);
        _storage.SaveCurrentTask(task);

        Console.WriteLine($"Started working on {task.GetDisplayName()} at {FormatTime(startTime)}");
    }

    public void StopCurrentTask(DateTime? at = null)
    {
        var currentTask = _storage.LoadCurrentTask();

        if (currentTask == null)
            throw new InvalidOperationException("No current task to stop");

        var stopTime = at ?? DateTime.Now;

        if (stopTime < currentTask.Start)
        {
            Console.WriteLine($"The stop time you specified ({FormatTime(stopTime)}) is earlier than the start time ({FormatTime(currentTask.Start)}).");
            Console.WriteLine("This makes no sense.");

            var whatYouMeant = currentTask.Start.AddDays(1);

            for (int i = 0; i < 5; i++)
            {
                whatYouMeant = whatYouMeant.AddDays(1);

                if (whatYouMeant > currentTask.Start)
                    break;
            }

            if (whatYouMeant.Date != currentTask.Start.Date)
            {
                Console.WriteLine($"Maybe you wanted to do:\ntracker stop --at '{whatYouMeant:yyyy-MM-dd HH:mm}'");
            }
            else
            {
                Console.WriteLine("Maybe it helps if you use the long format to specify the stop time ('2012-01-10 00:15')?");
            }

            throw new InvalidOperationException("Invalid stop time");
        }

        currentTask.Stop = stopTime;

        var duration = currentTask.Duration;

        // Save to history
        _storage.SaveTaskHistory(currentTask);

        // Move current to previous
        _storage.SavePreviousTask(currentTask);

        // Delete current
        _storage.DeleteCurrentTask();

        if (duration.HasValue)
        {
            Console.WriteLine($"Worked {FormatDuration(duration.Value)} on {currentTask.GetDisplayName()}");
        }
    }

    public void ShowCurrent()
    {
        var current = _storage.LoadCurrentTask();

        if (current != null)
        {
            var elapsed = DateTime.Now - current.Start;

            Console.WriteLine($"Working {FormatDuration(elapsed)} on {current.GetDisplayName()}");
            Console.WriteLine($"Started at {FormatDateTime(current.Start)}");
        }
        else
        {
            var prev = _storage.LoadPreviousTask();

            if (prev != null)
            {
                Console.WriteLine("Currently not working on anything, but the last thing you worked on was:");
                Console.WriteLine(prev.GetDisplayName());

                if (prev.Duration.HasValue && prev.Stop.HasValue)
                {
                    Console.WriteLine($"Worked {FormatDuration(prev.Duration.Value)} from {FormatDateTime(prev.Start)} till {FormatDateTime(prev.Stop.Value)}");
                }
            }
            else
            {
                Console.WriteLine("Currently not working on anything, and I have no idea what you worked on earlier ...");
            }
        }
    }

    public void AppendTask(string? project, List<string>? tags = null, string? description = null, DateTime? at = null)
    {
        var current = _storage.LoadCurrentTask();

        if (current != null)
        {
            throw new InvalidOperationException($"Cannot 'append', you're actually already working on: {current.GetDisplayName()}");
        }

        var previous = _storage.LoadPreviousTask();

        if (previous == null || !previous.Stop.HasValue)
        {
            throw new InvalidOperationException("Currently not working on anything and I have no idea what you've been doing.");
        }

        project ??= previous.Project;

        var startTime = at ?? previous.Stop.Value;
        var task = new Task
        {
            Project = project,
            Start = startTime,
            Tags = tags ?? new List<string>(),
            Description = description
        };

        _storage.SaveCurrentTask(task);
        Console.WriteLine($"Started working on {task.GetDisplayName()} at {FormatTime(startTime)}");
    }

    public void ContinueLastTask(List<string>? tags = null, string? description = null, DateTime? at = null)
    {
        var previous = _storage.LoadPreviousTask();

        if (previous == null)
        {
            throw new InvalidOperationException("No previous task to continue");
        }

        var startTime = at ?? DateTime.Now;
        var task = new Task
        {
            Project = previous.Project,
            Start = startTime,
            Tags = previous.Tags ?? new List<string>(),
            Description = description ?? previous.Description
        };

        // On continue, we want to keep the old tags and add new ones, instead of replacing them
        task.Tags.AddRange(tags ?? new List<string>());

        _storage.SaveTaskHistory(task);
        _storage.SaveCurrentTask(task);
        Console.WriteLine($"Continued working on {task.GetDisplayName()} at {FormatTime(startTime)}");
    }

    private string FormatDuration(TimeSpan duration)
    {
        return $"{(int)duration.TotalHours:D2}:{duration.Minutes:D2}:{duration.Seconds:D2}";
    }

    private string FormatTime(DateTime time)
    {
        return time.ToString("HH:mm:ss");
    }

    private string FormatDateTime(DateTime time)
    {
        return time.ToString("yyyy-MM-dd HH:mm:ss");
    }
}
