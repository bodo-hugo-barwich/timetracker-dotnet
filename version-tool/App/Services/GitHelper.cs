using LibGit2Sharp;
using System.Globalization;
using System.Text.RegularExpressions;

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
    public static string FindVersionCommit(Repository repo, string filepath, string version, bool quiet = false)
    {
        if (string.IsNullOrEmpty(version)) return "";

        try
        {
            var repoRoot = repo.Info.WorkingDirectory;
            var relativePath = Path.GetRelativePath(repoRoot, filepath).Replace('\\', '/');

            var blame = repo.Blame(relativePath);

            var pattern = new Regex($"<Version>{Regex.Escape(version)}<\\/Version>", RegexOptions.IgnoreCase);

            foreach (var hunk in blame)
            {
                if (pattern.IsMatch(hunk.FinalCommit?.Message ?? ""))
                    return hunk.FinalCommit?.Sha ?? "";
            }

            // Fallback: search in file content
            var content = File.ReadAllText(filepath);
            var match = pattern.Match(content);

            if (match.Success)
            {
                var line = content.Substring(0, match.Index).Count(c => c == '\n') + 1;
                var commit = blame.FirstOrDefault(h => h.FinalCommit != null && h.FinalStartLineNumber == line)?.FinalCommit?.Sha;
                if (!string.IsNullOrEmpty(commit))
                    return commit;
            }

            return "";
        }
        catch (Exception ex)
        {
            if (!quiet)
                Console.Error.WriteLine($"Git Blame '{filepath}': Git Blame failed with Exception! Message: {ex.Message}");

            return "";
        }
    }

    public static HistoryResult GetHistory(Repository repo, int limit = 50, bool debug = false, bool quiet = false)
    {
        var result = new HistoryResult();

        Console.WriteLine("GetHistory() - prms: limit={0}, debug={1}, quiet={2} ...", limit, debug, quiet);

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
