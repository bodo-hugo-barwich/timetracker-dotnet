using System;
using System.Collections.Generic;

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
