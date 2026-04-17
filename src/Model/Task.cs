using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace TimeTracker.Models;

public class Task
{
    public required string Project { get; set; }
    public required DateTime Start { get; set; }
    public DateTime? Stop { get; set; }
    public List<string> Tags { get; set; } = new();
    public string? Description { get; set; }

    public TimeSpan? Duration => Stop.HasValue ? Stop.Value - Start : null;

    public bool IsRunning => !Stop.HasValue;

    public string GetDisplayName()
    {
        var display = Project;
        if (Tags.Count > 0)
        {
            display += " [" + string.Join(", ", Tags) + "]";
        }
        return display;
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
}
