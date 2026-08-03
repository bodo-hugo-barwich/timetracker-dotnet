using System;
using System.Collections.Generic;
using System.IO;
//using System.Linq;
//using System.Text.Json;
using Xunit;

using TimeTracker.Models;
using TimeTracker.Services;

namespace TimeTracker.Tests.Services;

public class StorageTests : IDisposable
{
    private readonly string _originalWorkingDir;
    private readonly DirectoryInfo _testDir;
    private readonly Storage _storage;

    public StorageTests()
    {
        _testDir = new DirectoryInfo(Path.Combine(Path.GetTempPath(), $"timetracker-StorageTests-{Guid.NewGuid()}"));

        _testDir.Create();

        _originalWorkingDir = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(_testDir.FullName);

        _storage = new Storage(_testDir);
    }

    public void Dispose()
    {
        if (Path.Exists(_originalWorkingDir))
            Directory.SetCurrentDirectory(_originalWorkingDir);

        if (_testDir.Exists)
            _testDir.Delete(recursive: true);
    }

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

    #region Detect Project Tests

    [Fact]
    public void FindDirectoryProject_NoProjectFile()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir.FullName, "NoTrackerFile");

        Directory.CreateDirectory(projectDir);
        Directory.SetCurrentDirectory(projectDir);

        // Act
        var result = _storage.FindDirectoryProject();

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void FindDirectoryProject_WithProjectFile()
    {
        // Arrange
        var findableProject = new Project(name: "FindableProject");
        var projectDir = Path.Combine(_testDir.FullName, "FindableProject");

        Directory.CreateDirectory(projectDir);
        Directory.SetCurrentDirectory(projectDir);

        _storage.SaveProjectConfig(ref findableProject);

        // Act
        var result = _storage.FindDirectoryProject();

        // Assert
        Assert.NotNull(result);
        Assert.Equal("FindableProject", result!.Name);
        Assert.Equal(Path.Combine(projectDir, IStorage.PROJECT_CONFIG_FILENAME), result!.FullPath);
        Assert.Null(result!.Parent);
    }

    [Fact]
    public void FindDirectoryProject_ProjectInParentDirectory()
    {
        // Arrange
        var parentProject = new Project(name: "RootProject");
        var projectDir = Path.Combine(_testDir.FullName, "ParentDir");
        var childDir = Path.Combine(projectDir, "child", "nested");

        Directory.CreateDirectory(childDir);
        Directory.SetCurrentDirectory(projectDir);

        _storage.SaveProjectConfig(ref parentProject);

        Directory.SetCurrentDirectory(childDir);

        // Act
        var result = _storage.FindDirectoryProject();

        // Assert
        Assert.NotNull(result);
        Assert.Equal("RootProject", result!.Name);
        Assert.Equal(Path.Combine(projectDir, IStorage.PROJECT_CONFIG_FILENAME), result!.FullPath);
        Assert.Null(result!.Parent);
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
            Description = "Task 1",
            Start = DateTime.Now.AddMinutes(-36),
            Stop = DateTime.Now.AddMinutes(-29)
        };
        var task2 = new TimeTracker.Models.Task
        {
            Project = "Project2",
            Description = "Task 2.1",
            Start = DateTime.Now.AddMinutes(-26),
            Stop = DateTime.Now.AddMinutes(-23)
        };
        var task3 = new TimeTracker.Models.Task
        {
            Project = "Project2",
            Description = "Task 2.2",
            Start = DateTime.Now.AddMinutes(-16),
            Stop = DateTime.Now.AddMinutes(-11),
        };

        _storage.SaveTaskHistory(task1);
        _storage.SaveTaskHistory(task2);
        _storage.SaveTaskHistory(task3);

        var tasks = _storage.LoadTaskHistory();

        Assert.Equal(3, tasks.Count);
    }

    [Fact]
    public void LoadTaskHistory_MultipleDirectories()
    {
        DateTime lastYearStart = new DateTime(2024, 12, 31, 11, 23, 0);
        DateTime nextYearStart = new DateTime(2025, 1, 17, 7, 21, 0);
        DateTime nextMonthStart = new DateTime(2025, 2, 11, 13, 37, 0);
        var task1 = new TimeTracker.Models.Task
        {
            Project = "TestProject",
            Description = "Test Task - Last Year",
            Tags = ["last year"],
            Start = lastYearStart,
            Stop = lastYearStart.AddMinutes(11)
        };
        var task2 = new TimeTracker.Models.Task
        {
            Project = "Project1",
            Description = "Test Task - Next Year",
            Tags = ["next year"],
            Start = nextYearStart,
            Stop = nextYearStart.AddMinutes(29)
        };
        var task3 = new TimeTracker.Models.Task
        {
            Project = "Project2",
            Description = "Test Task - Next Month",
            Tags = ["next year", "next month"],
            Start = nextMonthStart,
            Stop = nextMonthStart.AddMinutes(17)
        };
        var task4 = new TimeTracker.Models.Task
        {
            Project = "Project2",
            Description = "Test Task - Next Month",
            Tags = ["last year", "next month", "next day"],
            Start = nextMonthStart.AddDays(1),
            Stop = nextMonthStart.AddDays(1).AddMinutes(11),
        };

        _storage.SaveTaskHistory(task1);
        _storage.SaveTaskHistory(task2);
        _storage.SaveTaskHistory(task3);
        _storage.SaveTaskHistory(task4);

        var tasks = _storage.LoadTaskHistory(
            from: new DateTime(2024, 12, 15),
            to: new DateTime(2025, 2, 11)
        );

        // Assert
        // Searches 3 directories but matching on the dates returns only 3 tasks
        Assert.Equal(2, tasks.Count);
    }

    [Fact]
    public void LoadTaskHistory_FilterByProject_ReturnsOnlyMatchingTasks()
    {
        var task1 = new TimeTracker.Models.Task
        {
            Project = "Project1",
            Start = DateTime.Now.AddMinutes(-37),
            Stop = DateTime.Now.AddMinutes(-31)
        };
        var task2 = new TimeTracker.Models.Task
        {
            Project = "Project2",
            Start = DateTime.Now.AddMinutes(-27),
            Stop = DateTime.Now.AddMinutes(-23),
        };
        var task3 = new TimeTracker.Models.Task
        {
            Project = "Project2",
            Start = DateTime.Now.AddMinutes(-17),
            Stop = DateTime.Now.AddMinutes(-11),
        };

        _storage.SaveTaskHistory(task1);
        _storage.SaveTaskHistory(task2);
        _storage.SaveTaskHistory(task3);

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
            Start = DateTime.Now.AddMinutes(-11)
        };
        _storage.SaveTaskHistory(validTask);

        // Create an invalid .trc file
        var taskDirName = Path.Combine(_testDir.FullName, DateTime.Today.Year.ToString(), DateTime.Today.Month.ToString());

        Directory.CreateDirectory(taskDirName);

        File.WriteAllText(Path.Combine(taskDirName, "invalid.trc"), "{ invalid json }");

        var tasks = _storage.LoadTaskHistory();

        // Should still load the valid task and skip the invalid one
        Assert.Single(tasks);
        Assert.Equal("ValidProject", tasks[0].Project);
    }

    #endregion
}
