using LibGit2Sharp;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Text.Json;

using VersionTool.Models;

namespace VersionTool.Services;

public static class GitHelper
{
    public static Repository? OpenRepository(string path, bool quiet = false)
    {
        try
        {
            return new Repository(path);
        }
        catch (Exception ex)
        {
            if (!quiet)
                Console.Error.WriteLine($"Git Repository '{path}': Open Repository failed with Exception! Message: {ex.Message}");

            return null;
        }
    }

    /// <summary>
    /// Finds the Git commit that last modified the <Version> tag in a project file
    /// </summary>
    public static string FindVersionCommit(Repository repo, string filepath, string version, bool debug = false, bool quiet = false)
    {
        if (string.IsNullOrEmpty(version)) return "";

        var relativePath = filepath.Replace('\\', '/');

        try
        {
            if (Path.IsPathRooted(filepath))
            {
                var repoRoot = repo.Info.WorkingDirectory;
                
                relativePath = Path.GetRelativePath(repoRoot, filepath).Replace('\\', '/');
            }

            // Read the file content to find the version line
            var content = File.ReadAllText(filepath);
            var pattern = new Regex($"<Version>{Regex.Escape(version)}<\\/Version>", RegexOptions.IgnoreCase);
            var match = pattern.Match(content);

            if (!match.Success)
            {
                if (!quiet)
                    Console.Error.WriteLine($"Git Blame '{relativePath}': Version Tag '<Version>{version}</Version>' not found!");

                return "";
            }

            // Find which line contains the version tag
            var lineNumber = content.Substring(0, match.Index).Count(c => c == '\n') + 1;

            if (debug)
            {
                Console.WriteLine($"Git Blame '{relativePath}': Match '{match.Value}' at position {match.Index}.");
                Console.WriteLine($"Git Blame '{relativePath}': Version tag found on line {lineNumber}.");
            }

            // Get blame info for this file
            var blame = repo.Blame(relativePath);
            var hunk = blame.FirstOrDefault(h =>
                h.FinalStartLineNumber <= lineNumber &&
                lineNumber < h.FinalStartLineNumber + h.LineCount);

            if (hunk?.FinalCommit != null)
            {
                if (debug)
                    Console.WriteLine($"Git Blame '{relativePath}': Commit '{version} @ {hunk.FinalCommit.Sha}': '{hunk.FinalStartLineNumber}) {hunk.FinalCommit.MessageShort}'");

                return hunk.FinalCommit.Sha;
            }

            if (!quiet)
                Console.Error.WriteLine($"Git Blame '{relativePath}': Could not determine commit for version '{version}'");

            return "";
        }
        catch (Exception ex)
        {
            if (!quiet)
                Console.Error.WriteLine($"Git Blame '{relativePath}': Git Blame failed with Exception! Message: {ex.Message}");

            return "";
        }
    }

    public static HistoryResult GetHistory(Repository repo, int limit = 50, bool debug = false, bool quiet = false)
    {
        var result = new HistoryResult();

        try
        {
            var commits = repo.Commits.Take(limit).ToList();

            for (int i = 0; i < commits.Count; i++)
            {
                var c = commits[i];

                if (c == null)
                    continue;

                if (debug)
                {
                    Console.WriteLine(string.Format("Commit  {0}", c.Id));

                    if (c.Parents.Count() > 1)
                    {
                        Console.WriteLine("Merge: {0}",
                            string.Join(" ", c.Parents.Select(p => p.Id.Sha[..7]).ToArray()));
                    }

                    Console.WriteLine(string.Format("Author: {0} <{1}>", c.Author.Name, c.Author.Email));
                    Console.WriteLine("Date:   {0}", c.Author.When.ToString("R"));
                    Console.WriteLine();
                    Console.WriteLine(c.Message);
                    Console.WriteLine();
                }

                var info = new CommitInfo
                {
                    Hash = c.Sha,
                    Index = i,
                    Author = new AuthorInfo
                    {
                        Name = c.Author.Name,
                        Email = c.Author.Email
                    },
                    Date = c.Author.When.ToString("R"),
                    Message = c.MessageShort
                };

                // A merge commit has more than one parent [2]
                if (c.Parents.Count() > 1)
                {
                    var parents = c.Parents.ToList();

                    info.Merge = new MergeInfo
                    {
                        Dest = parents[0].Sha[..7],
                        Origin = parents[1].Sha[..7]
                    };
                }

                if (debug)
                    Console.Error.WriteLine($"[debug] commit: {info.HashShort} merge={info.Merge != null}");

                result.Commits.Add(info);
            }
        }
        catch (Exception ex)
        {
            if (!quiet)
                Console.Error.WriteLine($"Git History: Read History failed with Exception! Message: {ex.Message}");

            result.Success = false;
        }

        return result;
    }

    /// <summary>
    /// Walks backwards from the given commit's index to find the nearest merge commit.
    /// Mirrors the Python find_merge_commit() logic.
    /// </summary>
    public static CommitInfo? FindMergeCommit(List<CommitInfo> history, CommitInfo commit)
    {
        int idx = commit.Index;

        while (idx >= 0)
        {
            var candidate = history[idx];

            if (candidate.Merge != null)
                return candidate;

            idx--;
        }

        return null;
    }
}
