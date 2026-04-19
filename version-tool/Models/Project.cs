using System;
namespace VersionTool.Models;


public record ProjectFileResult(bool Success, List<string> Files);
public record ProjectVersion(string File, string Version, string Commit);
public record VersionLookupResult(bool Success, Dictionary<string, ProjectVersion> Versions);
