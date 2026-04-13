using System.Collections.Generic;

namespace TimeTracker.Models;

public class TrackerConfig
{
    public Dictionary<string, string> ProjectPaths { get; set; } = new();
    public Dictionary<string, object> GlobalSettings { get; set; } = new();
}
