using System.Text.Json.Serialization;
using System.Diagnostics.CodeAnalysis;

namespace TimeTracker.Models;

public class Project
{
    [JsonPropertyName("project")]
    public required string Name { get; set; } = string.Empty;

    [JsonPropertyName("parent")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Parent { get; set; } = null;

    [JsonIgnore]
    public required string FullPath { get; set; } = string.Empty;

    [SetsRequiredMembers]
    public Project(string? name = null, string? fullPath = null, string? parent = null)
    {
        Name = name ?? string.Empty;
        FullPath = fullPath ?? string.Empty;

        if (!string.IsNullOrEmpty(parent))
            Parent = parent;

    }
}