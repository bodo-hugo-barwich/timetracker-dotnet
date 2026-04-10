using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using TimeTracker.Models;

namespace TimeTracker.Services;

public class StorageService
{
    private readonly DirectoryInfo _homeDir;
    private readonly FileInfo _globalConfigFile;
    private readonly FileInfo _projectsConfigFile;
    private readonly FileInfo _currentTaskFile;
    private readonly FileInfo _previousTaskFile;

    public StorageService(DirectoryInfo? homeDir = null)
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
        catch
        {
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
        catch
        {
            return new Dictionary<string, string>();
        }
    }

    public void SaveProjectsConfig(Dictionary<string, string> projects)
    {
        var json = JsonSerializer.Serialize(projects, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_projectsConfigFile.FullName, json);
    }

    /// <summary>
    /// Save current task - store absolute path to task file
    /// </summary>
    public void SaveCurrentTask(Task task)
    {
        var absPath = GetAbsoluteTaskPath(task);
        File.WriteAllText(_currentTaskFile.FullName, absPath);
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
        var fileName = $"{task.Start:yyyyMMdd-HHmmss}_{task.Project}.trc";
        var dirName = task.Start.ToString("yyyy/MM");
        var dirPath = Path.Combine(_homeDir.FullName, dirName);

        Directory.CreateDirectory(dirPath);

        var filePath = Path.Combine(dirPath, fileName);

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

        foreach (var file in _homeDir.GetFiles("*.trc", SearchOption.AllDirectories).OrderBy(f => f.Name))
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

        return tasks;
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

            return ConvertFromPerlFormat(perlTask);
        }
        catch
        {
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
        var fileName = $"{task.Start:yyyyMMdd-HHmmss}_{task.Project}.trc";
        var dirName = task.Start.ToString("yyyy/MM");
        var dirPath = Path.Combine(_homeDir.FullName, dirName);
        var filePath = Path.Combine(dirPath, fileName);

        return filePath;
    }

    /// <summary>
    /// Get the relative task path in Perl-compatible format
    /// Uses Unix-style paths: YYYY/MM/YYYYMMDD-HHMMSS_PROJECTNAME.trc
    /// </summary>
    private string GetRelativeTaskPath(Task task)
    {
        var fileName = $"{task.Start:yyyyMMdd-HHmmss}_{task.Project}.trc";
        var dirName = task.Start.ToString("yyyy/MM");

        // Always use forward slashes for consistency with Perl version
        return $"{dirName}/{fileName}";
    }

    /// <summary>
    /// Convert from Perl format to Task model
    /// </summary>
    private Task ConvertFromPerlFormat(PerlTaskFormat perlTask)
    {
        return new Task
        {
            Project = perlTask.project,
            Start = DateTime.Parse(perlTask.start),
            Stop = !string.IsNullOrEmpty(perlTask.stop) ? DateTime.Parse(perlTask.stop) : null,
            Tags = perlTask.tags ?? new List<string>(),
            Description = perlTask.description
        };
    }
}

/// <summary>
/// Perl-compatible task format for JSON serialization
/// Matches the format from Perl App::TimeTracker::Data::Task
/// </summary>
internal class PerlTaskFormat
{
    [JsonPropertyName("__CLASS__")]
    public string __CLASS__ { get; set; } = "App::TimeTracker::Data::Task-3.010";

    [JsonPropertyName("project")]
    public string project { get; set; } = "";

    [JsonPropertyName("start")]
    public string start { get; set; } = "";

    [JsonPropertyName("stop")]
    public string? stop { get; set; }

    [JsonPropertyName("duration")]
    public string? duration { get; set; }

    [JsonPropertyName("seconds")]
    public int seconds { get; set; }

    [JsonPropertyName("tags")]
    public List<string>? tags { get; set; }

    [JsonPropertyName("description")]
    public string? description { get; set; }

    [JsonPropertyName("user")]
    public string? user { get; set; }
}
