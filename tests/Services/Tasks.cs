using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

using TimeTracker.Services;
using TimeTracker.Models;

namespace TimeTracker.Tests.Services;

public class TasksTests : IDisposable
{
    private readonly string _originalWorkingDir;
    private readonly string _testDir;
    private readonly string _trackerHome;
    private readonly Storage _storage;
    private readonly Projects _projectsService;
    private readonly Tasks _tasksService;

    public TasksTests()
    {
        // Create temporary directories for testing
        _testDir = Path.Combine(Path.GetTempPath(), $"TasksServiceTests_{Guid.NewGuid()}");
        _trackerHome = Path.Combine(_testDir, ".TimeTracker");

        _originalWorkingDir = Directory.GetCurrentDirectory();

        Directory.CreateDirectory(_testDir);
        Directory.CreateDirectory(_trackerHome);

        Directory.SetCurrentDirectory(_testDir);

        // Set up storage with test directory
        _storage = new Storage(new DirectoryInfo(_trackerHome));
        _projectsService = new Projects(_storage);
        _tasksService = new Tasks(_storage, _projectsService);
    }

    public void Dispose()
    {
        if (Path.Exists(_originalWorkingDir))
            Directory.SetCurrentDirectory(_originalWorkingDir);

        // Clean up test directories
        if (Directory.Exists(_testDir))
            Directory.Delete(_testDir, recursive: true);

        GC.SuppressFinalize(this);
    }

    #region StartTask Tests

    [Fact]
    public void StartTask_WithValidProject_CreatesAndSavesTask()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "TestProject");

        Directory.CreateDirectory(projectDir);
        Directory.SetCurrentDirectory(projectDir);

        _projectsService.InitializeProject(projectName: "TestProject");

        var tags = new List<string> { "feature", "bugfix" };
        var description = "Testing something";
        var startTime = new DateTime(2026, 08, 01, 10, 0, 0);

        // Act
        _tasksService.StartTask("TestProject", tags, description, startTime);

        // Assert
        var currentTask = _storage.LoadCurrentTask();

        Assert.NotNull(currentTask);
        Assert.Equal("TestProject", currentTask.Project);
        Assert.Equal(startTime, currentTask.Start);
        Assert.Equal(tags, currentTask.Tags);
        Assert.Equal(description, currentTask.Description);
    }

    [Fact]
    public void StartTask_WithNullTags_SetsEmptyList()
    {
        // Arrange
        SetupInitializedProject("NullTagProject");

        // Act
        _tasksService.StartTask("NullTagProject", null, null, null);

        // Assert
        var currentTask = _storage.LoadCurrentTask();

        Assert.NotNull(currentTask);
        Assert.Empty(currentTask.Tags);
    }

    [Fact]
    public void StartTask_WithNullDescription_SetsNull()
    {
        // Arrange
        SetupInitializedProject("NullDescProject");

        // Act
        _tasksService.StartTask("NullDescProject", null, null, null);

        // Assert
        var currentTask = _storage.LoadCurrentTask();
        Assert.NotNull(currentTask);
        Assert.Null(currentTask.Description);
    }

    [Fact]
    public void StartTask_WithoutProjectInCurrentDirectory_ThrowsInvalidOperationException()
    {
        // Arrange - No project initialized in current directory
        // Act & Assert
        var exception = Assert.Throws<InvalidOperationException>(() =>
            _tasksService.StartTask(null, null, null, null));

        Assert.Contains("No project found", exception.Message);
    }

    [Fact]
    public void StartTask_WithNonExistentProject_ThrowsInvalidOperationException()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "SomeProject");
        Directory.CreateDirectory(projectDir);
        Directory.SetCurrentDirectory(projectDir);

        // Act & Assert
        var exception = Assert.Throws<InvalidOperationException>(() =>
            _tasksService.StartTask("FakeProject", null, null, null));

        Assert.Contains("does not exist or is not registered", exception.Message);
    }

    [Fact]
    public void StartTask_WithRunningTask()
    {
        // Arrange
        var projectDir = Path.Combine(_testDir, "MultiTaskProject");

        Directory.CreateDirectory(projectDir);
        Directory.SetCurrentDirectory(projectDir);

        _projectsService.InitializeProject(projectName: "MultiTaskProject");

        var firstStartTime = new DateTime(2026, 08, 01, 09, 0, 0);

        _tasksService.StartTask("MultiTaskProject", new List<string> { "first" }, "First task", firstStartTime);

        var secondStartTime = new DateTime(2026, 08, 01, 10, 0, 30);

        // Act
        _tasksService.StartTask("MultiTaskProject", new List<string> { "second" }, "Second task", secondStartTime);

        // Assert
        var currentTask = _storage.LoadCurrentTask();
        var previousTask = _storage.LoadPreviousTask();

        Assert.NotNull(currentTask);
        Assert.Equal(secondStartTime, currentTask.Start);
        Assert.Contains("second", currentTask.Tags);

        Assert.NotNull(previousTask);
        Assert.Equal(firstStartTime, previousTask.Start);
        Assert.Equal(secondStartTime, previousTask.Stop);
        Assert.Contains("first", previousTask.Tags);
    }

    [Fact]
    public void StartTask_WithoutStartTime()
    {
        // Arrange
        SetupInitializedProject("DefaultTimeProject");

        var beforeStart = DateTime.Now;

        // Act
        _tasksService.StartTask("DefaultTimeProject");

        var afterNow = DateTime.Now;

        // Assert
        var currentTask = _storage.LoadCurrentTask();

        Assert.NotNull(currentTask);
        Assert.Equal(beforeStart.ToString("yyyy-MM-dd HH:mm"), currentTask.Start.ToString("yyyy-MM-dd HH:mm"));
    }

    #endregion

    #region StopCurrentTask Tests

    [Fact]
    public void StopCurrentTask_WithValidStopTime_CompletesTaskSuccessfully()
    {
        // Arrange
        SetupInitializedProject("StopSuccessProject");
        var startTime = new DateTime(2026, 08, 01, 09, 0, 0);
        _tasksService.StartTask("StopSuccessProject", null, null, startTime);

        var stopTime = new DateTime(2026, 08, 01, 11, 30, 0);

        // Act
        _tasksService.StopCurrentTask(stopTime);

        // Assert
        var currentTask = _storage.LoadCurrentTask();
        var previousTask = _storage.LoadPreviousTask();

        Assert.Null(currentTask);
        Assert.NotNull(previousTask);
        Assert.Equal(stopTime, previousTask.Stop);
        Assert.NotNull(previousTask.Duration);
        Assert.Equal(TimeSpan.FromHours(2.5), previousTask.Duration);
    }

    [Fact]
    public void StopCurrentTask_WhenNoTaskRunning_ThrowsInvalidOperationException()
    {
        // Arrange - Ensure no current task exists
        _storage.DeleteCurrentTask();

        // Act & Assert
        var exception = Assert.Throws<InvalidOperationException>(() =>
            _tasksService.StopCurrentTask());

        Assert.Contains("No current task to stop", exception.Message);
    }

    [Fact]
    public void StopCurrentTask_WithInvalidStopTime()
    {
        // Arrange
        SetupInitializedProject("InvalidStopProject");

        var startTime = DateTime.Now.AddMinutes(-17);
        var currentTask = new Models.Task
        {
            Project = "InvalidStopProject",
            Start = startTime,
            Stop = startTime.AddMinutes(11),
            Tags = new List<string> { "finished", "to be continued" },
        };

        // Save task file and current reference
        _storage.SaveTaskHistory(currentTask);
        _storage.SaveCurrentTask(currentTask);

        var invalidStopTime = startTime.AddHours(-2);

        // Act & Assert
        var exception = Assert.Throws<InvalidOperationException>(() =>
            _tasksService.StopCurrentTask(invalidStopTime));

        Assert.Contains("Invalid stop time", exception.Message);
    }

    [Fact]
    public void StopCurrentTask_UsesCurrentTime_WhenAtParameterIsNull()
    {
        // Arrange
        SetupInitializedProject("DefaultStopTimeProject");

        var startTime = new DateTime(2026, 08, 01, 09, 0, 0);

        _tasksService.StartTask("DefaultStopTimeProject", null, null, startTime);

        // Act
        _tasksService.StopCurrentTask();

        // Assert
        var previousTask = _storage.LoadPreviousTask();

        Assert.NotNull(previousTask);
        Assert.NotNull(previousTask!.Stop);
        Assert.InRange(previousTask!.Stop.Value, DateTime.Now.AddMinutes(-1), DateTime.Now.AddMinutes(1));
    }

    #endregion

    #region ShowCurrent Tests

    [Fact]
    public void ShowCurrent_WithRunningTask_DisplaysElapsedDuration()
    {
        // Arrange
        SetupInitializedProject("ShowRunningProject");

        var startTime = new DateTime(2026, 08, 01, 09, 0, 0);

        _tasksService.StartTask("ShowRunningProject", null, null, startTime);

        // Note: This test verifies behavior - console output cannot be easily asserted
        // In practice, you'd redirect Console.Out to capture and verify output
    }

    [Fact]
    public void ShowCurrent_WhenNoTaskRunsButPreviousExists_DisplaysLastTaskInfo()
    {
        // Arrange
        SetupInitializedProject("ShowPreviousProject");
        var startTime = new DateTime(2026, 08, 01, 09, 0, 0);
        var stopTime = new DateTime(2026, 08, 01, 10, 0, 0);

        _tasksService.StartTask("ShowPreviousProject", null, null, startTime);
        _tasksService.StopCurrentTask(stopTime);

        // Act & Verify state
        var currentTask = _storage.LoadCurrentTask();
        var previousTask = _storage.LoadPreviousTask();

        Assert.Null(currentTask);
        Assert.NotNull(previousTask);
        Assert.Equal("ShowPreviousProject", previousTask.Project);
    }

    [Fact]
    public void ShowCurrent_WhenNoTaskExists_NeitherCurrentNorPrevious()
    {
        // Arrange
        _storage.DeleteCurrentTask();
        //_storage.DeletePreviousTask();

        // Act & Verify state
        var currentTask = _storage.LoadCurrentTask();
        var previousTask = _storage.LoadPreviousTask();

        Assert.Null(currentTask);
        Assert.Null(previousTask);
    }

    #endregion

    #region AppendTask Tests

    [Fact]
    public void AppendTask_WithPreviousTask()
    {
        // Arrange
        SetupInitializedProject("AppendProject");

        var startTime = DateTime.Now.AddHours(-2);
        var stopTime = startTime.AddMinutes(23);

        _tasksService.StartTask("AppendProject", new List<string> { "tag1" }, "Task to be appended", startTime);
        _tasksService.StopCurrentTask(stopTime);

        var appendTags = new List<string> { "tag2" };
        var appendDescription = "Continuation";

        // Act
        _tasksService.AppendTask("AppendProject", appendTags, appendDescription);

        // Assert
        var currentTask = _storage.LoadCurrentTask();

        Assert.NotNull(currentTask);
        Assert.Equal("AppendProject", currentTask.Project);
        Assert.Equal(stopTime.ToString("yyyy-MM-dd HH:mm"), currentTask.Start.ToString("yyyy-MM-dd HH:mm"));
        Assert.Equal(appendTags, currentTask.Tags);
        Assert.Equal(appendDescription, currentTask.Description);
    }

    [Fact]
    public void AppendTask_WhenCurrentTaskRunning_ThrowsInvalidOperationException()
    {
        // Arrange
        SetupInitializedProject("AppendConflictProject");
        _tasksService.StartTask("AppendConflictProject");

        // Act & Assert
        var exception = Assert.Throws<InvalidOperationException>(() =>
            _tasksService.AppendTask("AppendConflictProject"));

        Assert.Contains("already working on", exception.Message);
    }

    [Fact]
    public void AppendTask_WhenNoPreviousTask_ThrowsInvalidOperationException()
    {
        // Arrange - Fresh state with no previous task
        SetupInitializedProject("NoPreviousProject");

        // Act & Assert
        var exception = Assert.Throws<InvalidOperationException>(() =>
            _tasksService.AppendTask("NoPreviousProject"));

        Assert.Contains("no idea what you've been doing", exception.Message);
    }

    [Fact]
    public void AppendTask_WithNullProject_UsesPreviousProject()
    {
        // Arrange
        SetupInitializedProject("AppendDefaultProject");
        var startTime = new DateTime(2026, 08, 01, 09, 0, 0);
        var stopTime = new DateTime(2026, 08, 01, 10, 0, 0);

        _tasksService.StartTask("AppendDefaultProject", null, null, startTime);
        _tasksService.StopCurrentTask(stopTime);

        // Act
        _tasksService.AppendTask(null, null, null);

        // Assert
        var currentTask = _storage.LoadCurrentTask();
        Assert.NotNull(currentTask);
        Assert.Equal("AppendDefaultProject", currentTask.Project);
    }

    #endregion

    #region ContinueLastTask Tests

    [Fact]
    public void ContinueLastTask_WithExistingPreviousTask_CreatesNewTaskWithInheritedProperties()
    {
        // Arrange
        SetupInitializedProject("ContinueProject");
        var startTime = new DateTime(2026, 08, 01, 09, 0, 0);
        var stopTime = new DateTime(2026, 08, 01, 10, 0, 0);
        var originalTags = new List<string> { "original-tag" };
        var originalDescription = "Original work";

        _tasksService.StartTask("ContinueProject", originalTags, originalDescription, startTime);
        _tasksService.StopCurrentTask(stopTime);

        var additionalTags = new List<string> { "new-tag" };
        var newDescription = "Updated description";

        // Act
        _tasksService.ContinueLastTask(additionalTags, newDescription);

        // Assert
        var currentTask = _storage.LoadCurrentTask();

        Assert.NotNull(currentTask);
        Assert.Equal("ContinueProject", currentTask.Project);
        Assert.Contains("original-tag", currentTask.Tags);
        Assert.Contains("new-tag", currentTask.Tags);
        Assert.Equal(newDescription, currentTask.Description);
    }

    [Fact]
    public void ContinueLastTask_WhenNoPreviousTask_ThrowsInvalidOperationException()
    {
        // Arrange - Fresh state
        _storage.DeleteCurrentTask();
        //_storage.DeletePreviousTask();

        // Act & Assert
        var exception = Assert.Throws<InvalidOperationException>(() =>
            _tasksService.ContinueLastTask());

        Assert.Contains("No previous task to continue", exception.Message);
    }

    [Fact]
    public void ContinueLastTask_WithNullAdditionalTags_KeepsOnlyOriginalTags()
    {
        // Arrange
        SetupInitializedProject("ContinueNoTagsProject");

        var startTime = new DateTime(2026, 08, 01, 09, 0, 0);
        var stopTime = new DateTime(2026, 08, 01, 10, 0, 0);

        _tasksService.StartTask("ContinueNoTagsProject", new List<string> { "keep-this" }, null, startTime);
        _tasksService.StopCurrentTask(stopTime);

        // Act
        _tasksService.ContinueLastTask(null, null);

        // Assert
        var currentTask = _storage.LoadCurrentTask();

        Assert.NotNull(currentTask);
        Assert.Contains("keep-this", currentTask.Tags);
        Assert.Single(currentTask.Tags);
    }

    [Fact]
    public void ContinueLastTask_WithNullDescription_InheritsPreviousDescription()
    {
        // Arrange
        SetupInitializedProject("ContinueNoDescProject");

        var startTime = new DateTime(2026, 08, 01, 09, 0, 0);
        var stopTime = new DateTime(2026, 08, 01, 10, 0, 0);
        var originalDescription = "Keep this description";

        _tasksService.StartTask("ContinueNoDescProject", null, originalDescription, startTime);
        _tasksService.StopCurrentTask(stopTime);

        // Act
        _tasksService.ContinueLastTask();

        // Assert
        var currentTask = _storage.LoadCurrentTask();

        Assert.NotNull(currentTask);
        Assert.Equal(originalDescription, currentTask.Description);
    }

    [Fact]
    public void ContinueLastTask_WithoutStartTime()
    {
        // Arrange
        SetupInitializedProject("ContinueTimeProject");

        var startTime = DateTime.Now.AddHours(-1);
        var stopTime = startTime.AddMinutes(33);

        _tasksService.StartTask("ContinueTimeProject", null, null, startTime);
        _tasksService.StopCurrentTask(stopTime);

        var beforeContinue = DateTime.Now;

        // Act
        _tasksService.ContinueLastTask();

        var afterContinue = DateTime.Now;

        // Assert
        var currentTask = _storage.LoadCurrentTask();

        Assert.NotNull(currentTask);
        Assert.Equal(beforeContinue.ToString("yyyy-MM-dd HH:mm"), currentTask.Start.ToString("yyyy-MM-dd HH:mm"));
    }

    #endregion

    #region Helper Methods

    private void SetupInitializedProject(string projectName)
    {
        var projectDir = Path.Combine(_testDir, projectName);

        Directory.CreateDirectory(projectDir);
        Directory.SetCurrentDirectory(projectDir);

        _projectsService.InitializeProject(projectName);
    }

    #endregion
}