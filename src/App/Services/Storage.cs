using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

using TimeTracker.Models;

namespace TimeTracker.Services;

public class Storage : IStorage
{
    private readonly DirectoryInfo _homeDir;
    private readonly FileInfo _globalConfigFile;
    private readonly FileInfo _projectsConfigFile;
    private readonly FileInfo _currentTaskFile;
    private readonly FileInfo _previousTaskFile;

    public Storage(DirectoryInfo? homeDir = null)
    {
        // Check TRACKER_HOME environment variable first (Perl version compatibility)
        var homeEnv = Environment.GetEnvironmentVariable("TRACKER_HOME");

        if (homeDir != null)
        {
            _homeDir = homeDir;
        }
        else if (!string.IsNullOrEmpty(homeEnv))
        {
            _homeDir = new DirectoryInfo(homeEnv);
        }
        else
        {
            _homeDir = new DirectoryInfo(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".TimeTracker")
            );
        }

        if (!_homeDir.Exists)
        {
            _homeDir.Create();
        }

        _globalConfigFile = new FileInfo(Path.Combine(_homeDir.FullName, "tracker.json"));
        _projectsConfigFile = new FileInfo(Path.Combine(_homeDir.FullName, "projects.json"));
        _currentTaskFile = new FileInfo(Path.Combine(_homeDir.FullName, "current"));
        _previousTaskFile = new FileInfo(Path.Combine(_homeDir.FullName, "previous"));

        // Initialize config files if they don't exist
        if (!_globalConfigFile.Exists)
        {
            SaveGlobalConfig(new TrackerConfig());
        }

        if (!_projectsConfigFile.Exists)
        {
            SaveProjectsConfig(new Dictionary<string, string>());
        }
    }

    public DirectoryInfo HomeDirectory => _homeDir;

    public TrackerConfig LoadGlobalConfig()
    {
        try
        {
            if (!_globalConfigFile.Exists)
                return new TrackerConfig();

            var json = File.ReadAllText(_globalConfigFile.FullName);

            return JsonSerializer.Deserialize<TrackerConfig>(json) ?? new TrackerConfig();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Configuration File '{_globalConfigFile.FullName}': Read Configuration failed with Exception! Message: {ex.Message}");

            return new TrackerConfig();
        }
    }

    public void SaveGlobalConfig(TrackerConfig config)
    {
        var json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });

        File.WriteAllText(_globalConfigFile.FullName, json);
    }

    public Dictionary<string, string> LoadProjectsConfig()
    {
        try
        {
            if (!_projectsConfigFile.Exists)
                return new Dictionary<string, string>();

            var json = File.ReadAllText(_projectsConfigFile.FullName);

            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Configuration File '{_projectsConfigFile.FullName}': Read Configuration failed with Exception! Message: {ex.Message}");

            return new Dictionary<string, string>();
        }
    }

    public void SaveProjectsConfig(Dictionary<string, string> projects)
    {
        var json = JsonSerializer.Serialize(projects, new JsonSerializerOptions { WriteIndented = true });

        File.WriteAllText(_projectsConfigFile.FullName, json);

        // Refresh FileInfo cache
        _projectsConfigFile.Refresh();
    }

    public string SaveProjectConfig(ref Project projectConfig)
    {
        var cwd = Directory.GetCurrentDirectory();

        if (string.IsNullOrEmpty(projectConfig.Name))
            projectConfig.Name = new DirectoryInfo(cwd).Name;

        // Create .tracker.json in current directory
        var json = JsonSerializer.Serialize(projectConfig, new JsonSerializerOptions { WriteIndented = true });

        projectConfig.FullPath = Path.Combine(cwd, IStorage.PROJECT_CONFIG_FILENAME);

        File.WriteAllText(projectConfig.FullPath, json);

        return projectConfig.FullPath;
    }

    /// <summary>
    /// Builds a Project instance from a given project file path
    /// </summary>
	public Project? LoadProjectConfig(string fullPath)
    {
        Project? foundProject = null;

        if (Path.Exists(fullPath))
        {
            var json = File.ReadAllText(fullPath);

            foundProject = JsonSerializer.Deserialize<Project>(json);
        }

        return foundProject;
    }

    /// <summary>
    /// Find the current project by looking for .tracker.json in current or parent directories
    /// </summary>
    public Project? FindDirectoryProject(string? currentDirectory = null)
    {
        currentDirectory ??= Directory.GetCurrentDirectory();

        var directoryParts = currentDirectory.Split(Path.DirectorySeparatorChar);
        Project? foundProject = null;

        for (int idxDir = directoryParts.Length - 1; foundProject == null && idxDir >= 0; idxDir--)
        {
            var projectFile = Path.Combine(string.Join(Path.DirectorySeparatorChar, directoryParts.AsSpan(0, idxDir + 1)), IStorage.PROJECT_CONFIG_FILENAME);

            if (Path.Exists(projectFile))
            {
                var json = File.ReadAllText(projectFile);

                foundProject = JsonSerializer.Deserialize<Project>(json);

                foundProject?.FullPath = projectFile;
            }
        }

        return foundProject;
    }

    /// <summary>
    /// Save current task - store absolute path to task file
    /// </summary>
    public void SaveCurrentTask(Task task)
    {
        var absPath = GetAbsoluteTaskPath(task);

        File.WriteAllText(_currentTaskFile.FullName, absPath);

        _currentTaskFile.Refresh();
    }

    /// <summary>
    /// Load current task - reads absolute path and loads the task file
    /// </summary>
    public Task? LoadCurrentTask()
    {
        try
        {
            if (!_currentTaskFile.Exists)
                return null;

            var absPath = File.ReadAllText(_currentTaskFile.FullName).Trim();

            if (string.IsNullOrEmpty(absPath))
                return null;

            return LoadTaskFromFile(absPath);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Save previous task - store absolute path to task file
    /// </summary>
    public void SavePreviousTask(Task task)
    {
        var absPath = GetAbsoluteTaskPath(task);

        File.WriteAllText(_previousTaskFile.FullName, absPath);

        _previousTaskFile.Refresh();
    }

    /// <summary>
    /// Load previous task - reads absolute path and loads the task file
    /// </summary>
    public Task? LoadPreviousTask()
    {
        try
        {
            if (!_previousTaskFile.Exists)
                return null;

            var absPath = File.ReadAllText(_previousTaskFile.FullName).Trim();

            if (string.IsNullOrEmpty(absPath))
                return null;

            return LoadTaskFromFile(absPath);
        }
        catch
        {
            return null;
        }
    }

    public void DeleteCurrentTask()
    {
        if (_currentTaskFile.Exists)
            _currentTaskFile.Delete();
    }

    /// <summary>
    /// Save task to history in Perl-compatible format
    /// Format: YYYY/MM/YYYYMMDD-HHMMSS_PROJECTNAME.trc
    /// </summary>
    public void SaveTaskHistory(Task task)
    {
        var filePath = Path.Combine(_homeDir.FullName, task.RelativePath);
        var dirPath = Path.GetDirectoryName(filePath);

        Directory.CreateDirectory(dirPath!);

        // Convert to Perl-compatible format
        var perlTask = new PerlTaskFormat
        {
            __CLASS__ = "App::TimeTracker::Data::Task-3.010",
            project = task.Project,
            start = task.Start.ToString("yyyy-MM-ddTHH:mm:ss"),
            stop = task.Stop?.ToString("yyyy-MM-ddTHH:mm:ss"),
            duration = task.Duration?.ToString(@"hh\:mm\:ss"),
            seconds = task.Duration.HasValue ? (int)task.Duration.Value.TotalSeconds : 0,
            tags = task.Tags,
            description = task.Description,
            user = Environment.UserName
        };

        var json = JsonSerializer.Serialize(perlTask, new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        });

        File.WriteAllText(filePath, json);
    }

    /// <summary>
    /// Load task history from Perl-compatible format
    /// Supports both YYYY/MM/YYYYMMDD-HHMMSS_PROJECTNAME.trc and other formats
    /// </summary>
    public List<Task> LoadTaskHistory(DateTime? from = null, DateTime? to = null, string? project = null)
    {
        var tasks = new List<Task>();

        // Recursively search for .trc files
        if (!_homeDir.Exists)
            return tasks;

        var searchDirectories = BuildSearchDirectories(from, to);

        foreach (var search in searchDirectories)
        {
            var directoryName = Path.Combine(_homeDir.FullName, search);

            if (Directory.Exists(directoryName))
            {
                DirectoryInfo taskDirectory = new DirectoryInfo(directoryName);

                foreach (var file in taskDirectory.GetFiles("*.trc", SearchOption.AllDirectories).OrderBy(f => f.Name))
                {
                    try
                    {
                        var task = LoadTaskFromFile(file.FullName);

                        if (task == null)
                            continue;

                        // Filter by date range
                        if (from.HasValue && task.Start < from)
                            continue;

                        if (to.HasValue && task.Start > to)
                            continue;

                        // Filter by project
                        if (!string.IsNullOrEmpty(project) && task.Project != project)
                            continue;

                        tasks.Add(task);
                    }
                    catch
                    {
                        // Skip invalid entries
                    }
                }
            }
        }

        return tasks;
    }

    /// <summary>
    /// Builds the list of directories to be searched for tasks from the given
    /// time range.
    /// </summary>
    private List<String> BuildSearchDirectories(DateTime? from = null, DateTime? to = null)
    {
        var inputFrom = (from ?? DateTime.Today).Date; // take Today if missing
        var inputTo = (to ?? DateTime.Today).Date;

        if (inputTo < inputFrom) throw new ArgumentException("to must be >= from");

        DateTime cursor = new DateTime(inputFrom.Year, inputFrom.Month, 1);
        DateTime end = new DateTime(inputTo.Year, inputTo.Month, 1);
        var directories = new List<String>();

        directories.Add(Path.Combine(cursor.Year.ToString("D4"), cursor.Month.ToString("D2")));

        while (cursor < end)
        {
            cursor = cursor.AddMonths(1);

            directories.Add(Path.Combine(cursor.Year.ToString("D4"), cursor.Month.ToString("D2")));
        }

        return directories;
    }

    /// <summary>
    /// Load task from a full file path
    /// </summary>
    private Task? LoadTaskFromFile(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
                return null;

            var json = File.ReadAllText(filePath);
            var perlTask = JsonSerializer.Deserialize<PerlTaskFormat>(json);

            if (perlTask == null)
                return null;

            return perlTask.ToTask();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Task File '{filePath}': Read Task failed with Exception! Message: {ex.Message}");

            return null;
        }
    }

    /// <summary>
    /// Load task from a path (handles both absolute and relative paths)
    /// </summary>
    private Task? LoadTaskFromPath(string path)
    {
        // If it's already an absolute path, use it directly
        if (Path.IsPathRooted(path))
        {
            return LoadTaskFromFile(path);
        }

        // Otherwise, treat it as relative to home directory
        // Convert Unix paths to Windows if needed
        var normalizedPath = path.Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(_homeDir.FullName, normalizedPath);

        return LoadTaskFromFile(fullPath);
    }

    /// <summary>
    /// Get the absolute task file path
    /// </summary>
    private string GetAbsoluteTaskPath(Task task)
    {
        return Path.Combine(_homeDir.FullName, task.RelativePath);
    }
}
