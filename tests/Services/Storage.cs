using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

using TimeTracker.Models;
using TimeTracker.Services;

namespace TimeTracker.Tests.Services;

public class StorageTests : IDisposable
{
    private readonly DirectoryInfo _testDir;
    private readonly Storage _storage;

    public StorageTests()
    {
        _testDir = new DirectoryInfo(Path.Combine(Path.GetTempPath(), $"timetracker-test-{Guid.NewGuid()}"));
        _testDir.Create();
        _storage = new Storage(_testDir);
    }

    public void Dispose()
    {
        if (_testDir.Exists)
            _testDir.Delete(recursive: true);
    }

    #region Global Config Tests

    [Fact]
    public void LoadGlobalConfig_FileDoesNotExist_ReturnsDefaultConfig()
    {
        var config = _storage.LoadGlobalConfig();

        Assert.NotNull(config);
        Assert.IsType<TrackerConfig>(config);
    }

    [Fact]
    public void LoadGlobalConfig_FileExists_ReturnsDeserializedConfig()
    {
        var originalConfig = new TrackerConfig { };
        _storage.SaveGlobalConfig(originalConfig);

        var loadedConfig = _storage.LoadGlobalConfig();

        Assert.NotNull(loadedConfig);
    }

    [Fact]
    public void SaveGlobalConfig_CreatesFile()
    {
        var config = new TrackerConfig();
        _storage.SaveGlobalConfig(config);

        var globalConfigFile = new FileInfo(Path.Combine(_testDir.FullName, "tracker.json"));
        Assert.True(globalConfigFile.Exists);
    }

    #endregion

    #region Projects Config Tests

    [Fact]
    public void LoadProjectsConfig_FileDoesNotExist_ReturnsEmptyDictionary()
    {
        var projects = _storage.LoadProjectsConfig();

        Assert.NotNull(projects);
        Assert.Empty(projects);
    }

    [Fact]
    public void LoadProjectsConfig_FileExists_ReturnsProjectsDictionary()
    {
        var originalProjects = new Dictionary<string, string>
        {
            { "project1", "path1" },
            { "project2", "path2" }
        };
        _storage.SaveProjectsConfig(originalProjects);

        var loadedProjects = _storage.LoadProjectsConfig();

        Assert.Equal(2, loadedProjects.Count);
        Assert.Equal("path1", loadedProjects["project1"]);
        Assert.Equal("path2", loadedProjects["project2"]);
    }

    [Fact]
    public void SaveProjectsConfig_CreatesFile()
    {
        var projects = new Dictionary<string, string> { { "test", "path" } };
        _storage.SaveProjectsConfig(projects);

        var projectsConfigFile = new FileInfo(Path.Combine(_testDir.FullName, "projects.json"));
        Assert.True(projectsConfigFile.Exists);
    }

    #endregion

    #region Current Task Tests

    [Fact]
    public void SaveCurrentTask_WritesTaskPath()
    {
        var task = new TimeTracker.Models.Task
        {
            Project = "TestProject",
            Start = new DateTime(2025, 1, 15, 10, 30, 0),
            Description = "Test task"
        };

        _storage.SaveCurrentTask(task);

        var currentTaskFile = new FileInfo(Path.Combine(_testDir.FullName, "current"));
        Assert.True(currentTaskFile.Exists);

        var content = File.ReadAllText(currentTaskFile.FullName);
        Assert.NotEmpty(content);
    }

    [Fact]
    public void LoadCurrentTask_FileDoesNotExist_ReturnsNull()
    {
        var task = _storage.LoadCurrentTask();

        Assert.Null(task);
    }

    [Fact]
    public void LoadCurrentTask_FileIsEmpty_ReturnsNull()
    {
        var currentTaskFile = new FileInfo(Path.Combine(_testDir.FullName, "current"));
        File.WriteAllText(currentTaskFile.FullName, "");

        var task = _storage.LoadCurrentTask();

        Assert.Null(task);
    }

    [Fact]
    public void LoadCurrentTask_FileContainsValidTaskPath_ReturnsTask()
    {
        var originalTask = new TimeTracker.Models.Task
        {
            Project = "TestProject",
            Start = new DateTime(2025, 1, 15, 10, 30, 0),
            Description = "Test task"
        };
        _storage.SaveTaskHistory(originalTask);
        _storage.SaveCurrentTask(originalTask);

        var loadedTask = _storage.LoadCurrentTask();

        Assert.NotNull(loadedTask);
        Assert.Equal("TestProject", loadedTask.Project);
        Assert.Equal(new DateTime(2025, 1, 15, 10, 30, 0), loadedTask.Start);
    }

    [Fact]
    public void LoadCurrentTask_FileContainsInvalidPath_ReturnsNull()
    {
        var currentTaskFile = new FileInfo(Path.Combine(_testDir.FullName, "current"));
        File.WriteAllText(currentTaskFile.FullName, "/nonexistent/path/file.trc");

        var task = _storage.LoadCurrentTask();

        Assert.Null(task);
    }

    [Fact]
    public void DeleteCurrentTask_FileExists_DeletesFile()
    {
        var task = new TimeTracker.Models.Task
        {
            Project = "TestProject",
            Start = new DateTime(2025, 1, 15, 10, 30, 0),
        };
        _storage.SaveCurrentTask(task);

        _storage.DeleteCurrentTask();

        var currentTaskFile = new FileInfo(Path.Combine(_testDir.FullName, "current"));
        Assert.False(currentTaskFile.Exists);
    }

    #endregion

    #region Previous Task Tests

    [Fact]
    public void LoadPreviousTask_FileDoesNotExist_ReturnsNull()
    {
        var task = _storage.LoadPreviousTask();

        Assert.Null(task);
    }

    [Fact]
    public void LoadPreviousTask_FileIsEmpty_ReturnsNull()
    {
        var previousTaskFile = new FileInfo(Path.Combine(_testDir.FullName, "previous"));
        File.WriteAllText(previousTaskFile.FullName, "");

        var task = _storage.LoadPreviousTask();

        Assert.Null(task);
    }

    [Fact]
    public void LoadPreviousTask_FileContainsValidTaskPath_ReturnsTask()
    {
        var originalTask = new TimeTracker.Models.Task
        {
            Project = "PreviousProject",
            Start = new DateTime(2025, 1, 14, 14, 0, 0),
            Description = "Previous task"
        };
        _storage.SaveTaskHistory(originalTask);
        _storage.SavePreviousTask(originalTask);

        var loadedTask = _storage.LoadPreviousTask();

        Assert.NotNull(loadedTask);
        Assert.Equal("PreviousProject", loadedTask.Project);
    }

    #endregion

    #region Task History Tests

    [Fact]
    public void SaveTaskHistory_CreatesFileInCorrectDirectory()
    {
        var task = new TimeTracker.Models.Task
        {
            Project = "TestProject",
            Start = new DateTime(2025, 1, 15, 10, 30, 0),
            Stop = new DateTime(2025, 1, 15, 11, 30, 0),
            Description = "Test task"
        };

        _storage.SaveTaskHistory(task);

        var historyDir = new DirectoryInfo(Path.Combine(_testDir.FullName, "2025/01"));
        Assert.True(historyDir.Exists);

        var files = historyDir.GetFiles("*.trc");
        Assert.Single(files);
    }

    [Fact]
    public void SaveTaskHistory_TaskWithNullStop_SavesCorrectly()
    {
        var task = new TimeTracker.Models.Task
        {
            Project = "TestProject",
            Start = new DateTime(2025, 1, 15, 10, 30, 0),
            Stop = null,
            Description = "Ongoing Test Task"
        };

        _storage.SaveTaskHistory(task);

        var historyDir = new DirectoryInfo(Path.Combine(_testDir.FullName, "2025/01"));
        var files = historyDir.GetFiles("*.trc");

        Assert.Single(files);

        var content = File.ReadAllText(files[0].FullName);

        Assert.DoesNotContain("\"stop\":", content);
    }

    [Fact]
    public void LoadTaskHistory_NoTrcFiles_ReturnsEmptyList()
    {
        var tasks = _storage.LoadTaskHistory();

        Assert.NotNull(tasks);
        Assert.Empty(tasks);
    }

    [Fact]
    public void LoadTaskHistory_MultipleTasks_ReturnsAllTasks()
    {
        var task1 = new TimeTracker.Models.Task
        {
            Project = "Project1",
            Start = new DateTime(2025, 1, 15, 10, 0, 0),
            Description = "Task 1"
        };
        var task2 = new TimeTracker.Models.Task
        {
            Project = "Project2",
            Start = new DateTime(2025, 1, 15, 14, 0, 0),
            Description = "Task 2"
        };

        _storage.SaveTaskHistory(task1);
        _storage.SaveTaskHistory(task2);

        var tasks = _storage.LoadTaskHistory();

        Assert.Equal(2, tasks.Count);
    }

    [Fact]
    public void LoadTaskHistory_FilterByProject_ReturnsOnlyMatchingTasks()
    {
        var task1 = new TimeTracker.Models.Task
        {
            Project = "Project1",
            Start = new DateTime(2025, 1, 15, 10, 0, 0)
        };
        var task2 = new TimeTracker.Models.Task
        {
            Project = "Project2",
            Start = new DateTime(2025, 1, 15, 14, 0, 0)
        };

        _storage.SaveTaskHistory(task1);
        _storage.SaveTaskHistory(task2);

        var tasks = _storage.LoadTaskHistory(project: "Project1");

        Assert.Single(tasks);
        Assert.Equal("Project1", tasks[0].Project);
    }

    [Fact]
    public void LoadTaskHistory_FilterByDateRange_ReturnsMatchingTasks()
    {
        var task1 = new TimeTracker.Models.Task
        {
            Project = "Project1",
            Start = new DateTime(2025, 1, 14, 10, 0, 0)
        };
        var task2 = new TimeTracker.Models.Task
        {
            Project = "Project2",
            Start = new DateTime(2025, 1, 15, 10, 0, 0)
        };

        _storage.SaveTaskHistory(task1);
        _storage.SaveTaskHistory(task2);

        var tasks = _storage.LoadTaskHistory(
            from: new DateTime(2025, 1, 15),
            to: new DateTime(2025, 1, 16)
        );

        Assert.Single(tasks);
        Assert.Equal("Project2", tasks[0].Project);
    }

    [Fact]
    public void LoadTaskHistory_SkipsInvalidFiles()
    {
        var validTask = new TimeTracker.Models.Task
        {
            Project = "ValidProject",
            Start = new DateTime(2025, 1, 15, 10, 0, 0)
        };
        _storage.SaveTaskHistory(validTask);

        // Create an invalid .trc file
        var historyDir = new DirectoryInfo(Path.Combine(_testDir.FullName, "2025/01"));
        Directory.CreateDirectory(historyDir.FullName);
        File.WriteAllText(Path.Combine(historyDir.FullName, "invalid.trc"), "{ invalid json }");

        var tasks = _storage.LoadTaskHistory();

        // Should still load the valid task and skip the invalid one
        Assert.Single(tasks);
        Assert.Equal("ValidProject", tasks[0].Project);
    }

    #endregion

    #region Home Directory Tests

    [Fact]
    public void Constructor_CreatesHomeDirectoryIfNotExists()
    {
        var newDir = new DirectoryInfo(Path.Combine(Path.GetTempPath(), $"timetracker-new-{Guid.NewGuid()}"));
        Assert.False(newDir.Exists);

        var storage = new Storage(newDir);

        Assert.True(newDir.Exists);
        newDir.Delete(recursive: true);
    }

    [Fact]
    public void HomeDirectory_ReturnsCorrectDirectory()
    {
        Assert.Equal(_testDir.FullName, _storage.HomeDirectory.FullName);
    }

    #endregion
}
