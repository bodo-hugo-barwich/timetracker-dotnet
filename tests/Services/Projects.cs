using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Xunit;

using TimeTracker.Services;
using TimeTracker.Models;

namespace TimeTracker.Tests.Services;

public class ProjectsTests : IDisposable
{
    private readonly string _testDir;
    private readonly string _trackerHome;
    private readonly Storage _storage;
    private readonly Projects _projectsService;

    public ProjectsTests()
    {
        // Create temporary directories for testing
        _testDir = Path.Combine(Path.GetTempPath(), $"ProjectsServiceTests_{Guid.NewGuid()}");
        _trackerHome = Path.Combine(_testDir, ".TimeTracker");

        Directory.CreateDirectory(_testDir);
        Directory.CreateDirectory(_trackerHome);

        // Set up storage with test directory
        _storage = new Storage(new DirectoryInfo(_trackerHome));
        _projectsService = new Projects(_storage);
    }

    public void Dispose()
    {
        // Clean up test directories
        if (Directory.Exists(_testDir))
        {
            Directory.Delete(_testDir, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    [Fact]
    public void InitializeProject_WithNoArgs_CreatesTrackerJsonWithDefaultProjectName()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "test-project");

        Directory.CreateDirectory(projectDir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(projectDir);

        // Act
        _projectsService.InitializeProject();

        // Assert
        var trackerFile = Path.Combine(projectDir, ".tracker.json");

        Assert.True(File.Exists(trackerFile), ".tracker.json should be created");

        var json = File.ReadAllText(trackerFile);
        var config = JsonSerializer.Deserialize<JsonElement>(json);
        var projectName = config.GetProperty("project").GetString();

        Assert.Equal("test-project", projectName);

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }

    [Fact]
    public void InitializeProject_WithCustomProjectName_CreatesTrackerJsonWithProvidedName()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "custom-project");

        Directory.CreateDirectory(projectDir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(projectDir);

        // Act
        _projectsService.InitializeProject(projectName: "MyCustomProject");

        // Assert
        var trackerFile = Path.Combine(projectDir, ".tracker.json");

        Assert.True(File.Exists(trackerFile));

        var json = File.ReadAllText(trackerFile);
        var config = JsonSerializer.Deserialize<JsonElement>(json);
        var projectName = config.GetProperty("project").GetString();

        Assert.Equal("MyCustomProject", projectName);

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }

    [Fact]
    public void InitializeProject_WithParentProject_CreatesTrackerJsonWithParentReference()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "ChildProject");

        Directory.CreateDirectory(projectDir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(projectDir);

        // Act
        _projectsService.InitializeProject(parentProject: "ParentProject", projectName: "ChildProject");

        // Assert
        var trackerFile = Path.Combine(projectDir, ".tracker.json");

        Assert.True(File.Exists(trackerFile));

        var json = File.ReadAllText(trackerFile);
        var config = JsonSerializer.Deserialize<JsonElement>(json);

        Assert.True(config.TryGetProperty("parent", out var parentElem));
        Assert.Equal("ParentProject", parentElem.GetString());

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }

    [Fact]
    public void InitializeProject_RegistersProjectInGlobalConfig()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "RegisteredProject");

        Directory.CreateDirectory(projectDir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(projectDir);

        // Act
        _projectsService.InitializeProject(projectName: "RegisteredProject");

        // Assert
        var projects = _storage.LoadProjectsConfig();

        Assert.True(projects.ContainsKey("RegisteredProject"));

        var trackerPath = projects["RegisteredProject"];

        Assert.True(File.Exists(trackerPath), "Path to .tracker.json should exist and be registered");

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }

    [Fact]
    public void GetAllProjects_ReturnsEmptyDictionaryWhenNoProjectsRegistered()
    {
        // Act
        var projects = _projectsService.GetAllProjects();

        // Assert
        Assert.NotNull(projects);
        Assert.Empty(projects);
    }

    [Fact]
    public void GetAllProjects_ReturnsAllRegisteredProjects()
    {
        // Arrange
        var project1Dir = Path.Combine(_testDir, "Project1");
        var project2Dir = Path.Combine(_testDir, "Project2");

        Directory.CreateDirectory(project1Dir);
        Directory.CreateDirectory(project2Dir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(project1Dir);
        _projectsService.InitializeProject(projectName: "Project1");

        Directory.SetCurrentDirectory(project2Dir);
        _projectsService.InitializeProject(projectName: "Project2");

        // Act
        var projects = _projectsService.GetAllProjects();

        // Assert
        Assert.Equal(2, projects.Count);
        Assert.True(projects.ContainsKey("Project1"));
        Assert.True(projects.ContainsKey("Project2"));

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }

    [Fact]
    public void RemoveProject_RemovesProjectFromRegistry()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "ProjectToRemove");

        Directory.CreateDirectory(projectDir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(projectDir);

        _projectsService.InitializeProject(projectName: "ProjectToRemove");

        var projectsBefore = _projectsService.GetAllProjects();

        Assert.Single(projectsBefore);

        // Act
        _projectsService.RemoveProject("ProjectToRemove");

        // Assert
        var projectsAfter = _projectsService.GetAllProjects();

        Assert.Empty(projectsAfter);
        Assert.False(projectsAfter.ContainsKey("ProjectToRemove"));

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }

    [Fact]
    public void GetParentProjectForTask_ReturnsNullWhenTaskProjectNotFound()
    {
        // Arrange
        Models.Task task = new() { Project = "NonExistentProject", Start = DateTime.UtcNow };

        // Act
        var parentProject = _projectsService.GetParentProjectForTask(task);

        // Assert
        Assert.Null(parentProject);
    }

    [Fact]
    public void GetParentProjectForTask_ReturnsParentProjectWhenDefined()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "ChildProjectWithParent");

        Directory.CreateDirectory(projectDir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(projectDir);

        _projectsService.InitializeProject(parentProject: "MainProject", projectName: "ChildProjectWithParent");

        Models.Task task = new() { Project = "ChildProjectWithParent", Start = DateTime.UtcNow };

        // Act
        var parentProject = _projectsService.GetParentProjectForTask(task);

        // Assert
        Assert.Equal("MainProject", parentProject);

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }

    [Fact]
    public void GetParentProjectForTask_ReturnsNullWhenNoParentDefined()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "ProjectWithoutParent");

        Directory.CreateDirectory(projectDir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(projectDir);

        _projectsService.InitializeProject(projectName: "ProjectWithoutParent");

        Models.Task task = new() { Project = "ProjectWithoutParent", Start = DateTime.UtcNow };

        // Act
        var parentProject = _projectsService.GetParentProjectForTask(task);

        // Assert
        Assert.Null(parentProject);

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }

    [Fact]
    public void FindCurrentProject_ReturnsNullWhenNoTrackerFileFound()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "NoTrackerFile");

        Directory.CreateDirectory(projectDir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(projectDir);

        // Act
        var result = Projects.FindDirectoryProject();

        // Assert
        Assert.Null(result);

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }

    [Fact]
    public void FindCurrentProject_ReturnsProjectInfoWhenTrackerFileFound()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "FindableProject");

        Directory.CreateDirectory(projectDir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(projectDir);

        _projectsService.InitializeProject(projectName: "FindableProject");

        // Act
        var result = Projects.FindDirectoryProject();

        // Assert
        Assert.NotNull(result);
        Assert.Equal("FindableProject", result.Value.ProjectName);
        Assert.Equal(projectDir, result.Value.ProjectPath);
        Assert.Null(result.Value.ParentProject);

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }

    [Fact]
    public void FindCurrentProject_SearchesUpwardsInDirectoryTree()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "ParentDir");
        var childDir = Path.Combine(projectDir, "child", "nested");

        Directory.CreateDirectory(childDir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(projectDir);

        _projectsService.InitializeProject(projectName: "RootProject");

        Directory.SetCurrentDirectory(childDir);

        // Act
        var result = Projects.FindDirectoryProject();

        // Assert
        Assert.NotNull(result);
        Assert.Equal("RootProject", result.Value.ProjectName);
        Assert.Equal(projectDir, result.Value.ProjectPath);

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }

    [Fact]
    public void GetProjectName_ReturnsProjectNameFromCurrentDirectory()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "NameTest");

        Directory.CreateDirectory(projectDir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(projectDir);

        _projectsService.InitializeProject(projectName: "NameTest");

        // Act
        var projectName = Projects.GetDirectoryProjectName();

        // Assert
        Assert.Equal("NameTest", projectName);

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }

    [Fact]
    public void GetProjectPath_ReturnsProjectPathFromCurrentDirectory()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "PathTest");

        Directory.CreateDirectory(projectDir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(projectDir);

        _projectsService.InitializeProject(projectName: "PathTest");

        // Act
        var projectPath = Projects.GetProjectPath();

        // Assert
        Assert.Equal(projectDir, projectPath);

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }

    [Fact]
    public void GetParentProject_ReturnsParentProjectFromCurrentDirectory()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "ChildWithParentStatic");

        Directory.CreateDirectory(projectDir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(projectDir);

        _projectsService.InitializeProject(parentProject: "StaticParent", projectName: "ChildWithParentStatic");

        // Act
        var parentProject = Projects.GetParentProject();

        // Assert
        Assert.Equal("StaticParent", parentProject);

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }

    [Fact]
    public void InitializeProject_WithEmptyParentProjectString_DoesNotAddParentToConfig()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "NoEmptyParent");

        Directory.CreateDirectory(projectDir);

        var originalCwd = Directory.GetCurrentDirectory();

        Directory.SetCurrentDirectory(projectDir);

        // Act
        _projectsService.InitializeProject(parentProject: "", projectName: "NoEmptyParent");

        // Assert
        var trackerFile = Path.Combine(projectDir, ".tracker.json");
        var json = File.ReadAllText(trackerFile);
        var config = JsonSerializer.Deserialize<JsonElement>(json);
        Assert.False(config.TryGetProperty("parent", out _));

        // Cleanup
        Directory.SetCurrentDirectory(originalCwd);
    }
}
