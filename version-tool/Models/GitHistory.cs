using System;
using System.Collections.Generic;
using System.Text;

namespace VersionTool.Models;

public class AuthorInfo
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
}

public class MergeInfo
{
    public string Dest { get; set; } = "";
    public string Origin { get; set; } = "";
}

public class CommitInfo
{
    public string Hash { get; set; } = "";
    public string HashShort => Hash.Length >= 7 ? Hash[..7] : Hash;
    public int Index { get; set; }
    public AuthorInfo? Author { get; set; }
    public MergeInfo? Merge { get; set; }
    public string? Date { get; set; }
    public string? Message { get; set; }
}

public class HistoryResult
{
    public bool Success { get; set; } = true;
    public List<CommitInfo> Commits { get; set; } = new();
}