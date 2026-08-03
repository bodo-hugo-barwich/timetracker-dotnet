using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using CsvHelper.Configuration.Attributes;

namespace TimeTracker.Models;

public class Task
{
    private string _relativePath = string.Empty;

    public required string Project { get; set; }
    public required DateTime Start { get; set; }
    public DateTime? Stop { get; set; }
    public List<string> Tags { get; set; } = new();
    public string? Description { get; set; }

    public TimeSpan? Duration => Stop.HasValue ? Stop.Value - Start : null;

    public bool IsRunning => !Stop.HasValue;

    /// <summary>
    /// Get the relative path of the task file in Perl-compatible format
    /// Uses Unix-style paths: YYYY/MM/YYYYMMDD-HHMMSS_PROJECTNAME.trc
    /// </summary>
    public string RelativePath
    {
        get
        {
            if (string.IsNullOrEmpty(_relativePath))
            {
                _relativePath = Path.Combine(Start.Year.ToString("D4"), Start.Month.ToString("D2")
                , $"{Start:yyyyMMdd-HHmmss}_{Project}.trc");
            }

            return _relativePath;
        }
    }

    public string GetDisplayName()
    {
        var display = Project;

        if (Tags.Count > 0)
        {
            display += " [" + string.Join(", ", Tags) + "]";
        }

        return display;
    }

    public ExportedTask ToExportedTask()
    {
        return new ExportedTask
        {
            Project = Project,
            Tags = Tags.Count > 0 ? string.Join(", ", Tags) : null,
            Duration = Duration,
            Start = Start,
            Stop = Stop
        };
    }
}

public class ExportedTask
{
    [Index(0)]
    [Name("Project")]
    public string Project { get; set; } = string.Empty;
    [Index(1)]
    [Name("Tags")]
    public string? Tags { get; set; }
    [Index(2)]
    [Name("Duration")]
    [Format(@"hh\:mm\:ss")]
    public TimeSpan? Duration { get; set; }
    [Index(3)]
    [Name("Start")]
    [Format("yyyy-MM-dd HH:mm:ss")]
    public DateTime Start { get; set; } = DateTime.Now;
    [Index(4)]
    [Name("Stop")]
    [Format("yyyy-MM-dd HH:mm:ss")]
    public DateTime? Stop { get; set; }
    [Index(5)]
    [Name("Hours")]
    [Format("F2")] // Displays exactly 2 decimal places (e.g., 1.84)
    public double? Hours => Duration?.TotalHours;

    // Factory method to create ExportedTask from Task
    public static ExportedTask FromTask(Task task)
    {
        return new ExportedTask
        {
            Project = task.Project,
            Tags = task.Tags.Count > 0 ? string.Join(", ", task.Tags) : null,
            Duration = task.Duration,
            Start = task.Start,
            Stop = task.Stop
        };
    }

    // Method to convert back to Task (partial round-trip)
    public Task ToTask()
    {
        return new Task
        {
            Project = Project,
            Start = Start,
            Stop = Stop,
            Tags = string.IsNullOrWhiteSpace(Tags)
                ? new List<string>()
                : new List<string>(Tags.Split(", ", StringSplitOptions.RemoveEmptyEntries)),
            // Description and RelativePath cannot be restored from ExportedTask
        };
    }
}

/// <summary>
/// Perl-compatible task format for JSON serialization
/// Matches the format from Perl App::TimeTracker::Data::Task
/// </summary>
public class PerlTaskFormat
{
    [JsonPropertyName("__CLASS__")]
    public string __CLASS__ { get; set; } = "App::TimeTracker::Data::Task-3.010";

    [JsonPropertyName("project")]
    public string project { get; set; } = "";

    [JsonPropertyName("start")]
    public string start { get; set; } = "";

    [JsonPropertyName("stop")]
    public string? stop { get; set; }

    [JsonPropertyName("duration")]
    public string? duration { get; set; }

    [JsonPropertyName("seconds")]
    public int? seconds { get; set; }

    [JsonPropertyName("tags")]
    public List<string>? tags { get; set; }

    [JsonPropertyName("description")]
    public string? description { get; set; }

    [JsonPropertyName("user")]
    public string? user { get; set; }

    /// <summary>
    /// Convert from Perl format to Task model
    /// </summary>
    public Task ToTask()
    {
        return new Task
        {
            Project = project,
            Start = DateTime.Parse(start),
            Stop = !string.IsNullOrEmpty(stop) ? DateTime.Parse(stop) : null,
            Tags = tags ?? new List<string>(),
            Description = description
        };
    }
}
