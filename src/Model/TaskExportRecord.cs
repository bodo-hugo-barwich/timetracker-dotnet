using System;
using System.Collections.Generic;

namespace TimeTracker.Models;

/// <summary>
/// CSV export record for task data
/// </summary>
public class TaskExportRecord
{
    public string Project { get; set; } = "";
    public string Tags { get; set; } = "";
    public string Duration { get; set; } = "";
    public string Start { get; set; } = "";
    public string Stop { get; set; } = "";
}
