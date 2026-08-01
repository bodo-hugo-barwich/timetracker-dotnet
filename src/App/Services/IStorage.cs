using System;
using System.Collections.Generic;
using System.IO;

using TimeTracker.Models;

namespace TimeTracker.Services;

public interface IStorage
{
    public const string PROJECT_CONFIG_FILENAME = ".tracker.json";

    // Configuration
    TrackerConfig LoadGlobalConfig();
    void SaveGlobalConfig(TrackerConfig config);
    Dictionary<string, string> LoadProjectsConfig();
    void SaveProjectsConfig(Dictionary<string, string> projects);
    public string SaveProjectConfig(ref Project projectConfig);
    public Project? LoadProjectConfig(string fullPath);
    public Project? FindDirectoryProject(string? currentDirectory = null);

    // Current/Previous task state
    void SaveCurrentTask(Models.Task task);
    Models.Task? LoadCurrentTask();
    void SavePreviousTask(Models.Task task);
    Models.Task? LoadPreviousTask();
    void DeleteCurrentTask();

    // History operations
    void SaveTaskHistory(Models.Task task);
    List<Models.Task> LoadTaskHistory(DateTime? from = null, DateTime? to = null, string? project = null);

    // Optional: expose home directory for tests (you might not need this in production)
    DirectoryInfo? HomeDirectory { get; }
}