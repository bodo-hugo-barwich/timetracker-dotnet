using System.IO;

using VersionTool.Models;

namespace VersionTool.Services;

public static class ProjectFiles
{
    /// <summary>
    /// Finds the solution root directory (where .sln or .slnx exists)
    /// </summary>
    public static string FindSolutionDirectory(string startDir = ".")
    {
        var current = Path.GetFullPath(startDir);

        while (current != Path.GetPathRoot(current))
        {
            if (Directory.GetFiles(current, "*.sln").Any() ||
                Directory.GetFiles(current, "*.slnx").Any())
                return current;

            current = Path.GetDirectoryName(current) ?? "";
        }

        return Path.GetFullPath(startDir); // fallback
    }

    /// <summary>
    /// Recursively scans a directory for .csproj or .vbproj files
    /// </summary>
    public static ProjectFileResult ListProjectFiles(string directory)
    {
        var files = new List<string>();
        bool success = true;

        try
        {
            foreach (var file in Directory.EnumerateFiles(directory, "*.*", SearchOption.AllDirectories))
            {
                var ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext == ".csproj" || ext == ".vbproj")
                    files.Add(file);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error listing project files in {directory}: {ex.Message}");

            success = false;
        }

        return new ProjectFileResult(success, files);
    }

    /// <summary>
    /// Extract project name from file path (directory name)
    /// </summary>
    public static string GetProjectName(string filepath)
    {
        return Path.GetFileNameWithoutExtension(filepath);
    }
}
