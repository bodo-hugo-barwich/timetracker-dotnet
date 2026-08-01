using System;
using System.Collections.Generic;

using TimeTracker.Services;
using TimeTracker.Models;

namespace TimeTracker.Tests.Mocks;

public class MockStorage : IStorage
{
    private readonly Dictionary<string, TrackerConfig> _globalConfigs = new();
    private readonly Dictionary<string, Dictionary<string, string>> _projectsConfigs = new();
    private readonly Dictionary<string, Dictionary<string, Project>> _projectsInfos = new();
    private readonly Dictionary<string, Models.Task> _currentTasks = new();
    private readonly Dictionary<string, Models.Task> _previousTasks = new();
    private readonly List<Models.Task> _history = new();

    private readonly Dictionary<string, string> _currentDirectory = new();
    public DirectoryInfo? HomeDirectory { get; set; }

    private string? _contextId = null;

    // Allows multiple test contexts to coexist
    public string ContextId
    {
        get => _contextId ?? "default";
        set => _contextId = value;
    }

    public string CurrentDirectory
    {
        get => _currentDirectory[ContextId] ?? string.Empty;
        set => _currentDirectory[ContextId] = value;
    }

    public TrackerConfig LoadGlobalConfig()
    {
        return _globalConfigs.TryGetValue(ContextId, out var config)
            ? config
            : new TrackerConfig();
    }

    public void SaveGlobalConfig(TrackerConfig config)
    {
        _globalConfigs[ContextId] = config;
    }

    public Dictionary<string, string> LoadProjectsConfig()
    {
        if (_projectsConfigs.TryGetValue(ContextId, out var config))
            return new Dictionary<string, string>(config);

        return new Dictionary<string, string>();
    }

    public void SaveProjectsConfig(Dictionary<string, string> projects)
    {
        _projectsConfigs[ContextId] = new Dictionary<string, string>(projects);
    }

    public string SaveProjectConfig(ref Project projectConfig)
    {
        if (string.IsNullOrEmpty(projectConfig.FullPath))
            projectConfig.FullPath = Path.Combine(CurrentDirectory, IStorage.PROJECT_CONFIG_FILENAME);

        if (string.IsNullOrEmpty(projectConfig.FullPath))
        {
            var directoryName = projectConfig.Name.Replace(' ', '-').Replace('.', '_');

            projectConfig.FullPath = Path.Combine("path", "to", directoryName, IStorage.PROJECT_CONFIG_FILENAME);
        }

        if (!_projectsInfos.ContainsKey(ContextId))
        {
            Console.WriteLine($"prj new: '{projectConfig.Name}@{projectConfig.FullPath}'");

            _projectsInfos[ContextId] = new Dictionary<string, Project> { { projectConfig.FullPath, projectConfig } };
        }
        else
        {
            Console.WriteLine($"prj add: '{projectConfig.Name}@{projectConfig.FullPath}'");

            _projectsInfos[ContextId].Add(projectConfig.FullPath, projectConfig);
        }

        return projectConfig.FullPath;
    }

    public Project? LoadProjectConfig(string fullPath)
    {
        if (!_projectsInfos.ContainsKey(ContextId))
            return null;

        return _projectsInfos[ContextId][fullPath];
    }

    public Project? FindDirectoryProject(string? currentDirectory = null)
    {
        currentDirectory ??= CurrentDirectory;

        var directoryParts = currentDirectory.Split(Path.DirectorySeparatorChar);
        Project? foundProject = null;

        Console.WriteLine($"prj srh: '{string.Join('|', directoryParts)}'");

        for (int idxDir = directoryParts.Length - 1; foundProject == null && idxDir >= 0; idxDir--)
        {
            var projectFile = Path.Combine(string.Join(Path.DirectorySeparatorChar, directoryParts.AsSpan(0, idxDir + 1)), IStorage.PROJECT_CONFIG_FILENAME);

            Console.WriteLine($"prj fl: '{projectFile}'");

            if (_projectsInfos[ContextId].ContainsKey(projectFile))
            {
                foundProject = _projectsInfos[ContextId][projectFile];

                Console.WriteLine($"prj match: '{foundProject.Name}'");

                foundProject?.FullPath = projectFile;
            }
        }

        return foundProject;
    }

    public void SaveCurrentTask(Models.Task task)
    {
        _currentTasks[ContextId] = task;

        // Optionally save to history as well (matching real behavior)
        _history.Add(task);
    }

    public Models.Task? LoadCurrentTask()
    {
        return _currentTasks.TryGetValue(ContextId, out var task) ? task : null;
    }

    public void SavePreviousTask(Models.Task task)
    {
        _previousTasks[ContextId] = task;
    }

    public Models.Task? LoadPreviousTask()
    {
        return _previousTasks.TryGetValue(ContextId, out var task) ? task : null;
    }

    public void DeleteCurrentTask()
    {
        _currentTasks.Remove(ContextId);
    }

    public void SaveTaskHistory(Models.Task task)
    {
        _history.Add(task);
    }

    public List<Models.Task> LoadTaskHistory(DateTime? from = null, DateTime? to = null, string? project = null)
    {
        var filtered = _history.AsEnumerable();

        if (from.HasValue)
            filtered = filtered.Where(t => t.Start >= from.Value);

        if (to.HasValue)
            filtered = filtered.Where(t => t.Start <= to.Value);

        if (!string.IsNullOrEmpty(project))
            filtered = filtered.Where(t => t.Project == project);

        return filtered.OrderBy(t => t.Start).ToList();
    }

    public void Clear()
    {
        _globalConfigs.Clear();
        _projectsConfigs.Clear();
        _currentTasks.Clear();
        _previousTasks.Clear();
        _history.Clear();
    }
}