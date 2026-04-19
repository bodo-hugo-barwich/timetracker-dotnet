using LibGit2Sharp;
using System.Text.RegularExpressions;

using VersionTool.Models;

namespace VersionTool.Services;

public static class GitBlame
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
                Console.Error.WriteLine($"Git Repositorz '{path}': Open Repository failed with Exception! Message: {ex.Message}"); 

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
}
