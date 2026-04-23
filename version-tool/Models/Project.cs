using System;
namespace VersionTool.Models;

public record ProjectVersion
{
    public string Name { get; set; } = "";
    public string File { get; set; } = "";
    public string Version { get; set; } = "";
    public string Commit { get; set; } = "";
}

public record ProjectFileResult(bool Success, List<string> Files);
public record VersionLookupResult(bool Success, Dictionary<string, ProjectVersion> Versions);
