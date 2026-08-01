using Xunit;
using System.CommandLine;
//using System.CommandLine.Invocation;
//using System.CommandLine.Parsing;
//using Moq;

using TimeTracker.Commands;
using TimeTracker.Services;
using TimeTracker.Models;

using TimeTracker.Tests.Mocks;

namespace TimeTracker.Tests.Commands;

public class FactoryTests : IDisposable
{
    private readonly string _originalWorkingDir;
    private readonly MockStorage _storage = null!;
    private readonly Projects _projectService = null!;
    private readonly Tasks _taskService = null!;
    private readonly DirectoryInfo _testDir;
    private readonly TextWriter _originalStdOut;
    private readonly TextWriter _originalStdErr;
    private StringWriter _consoleOutput;
    private StringWriter _consoleError;



    public FactoryTests()
    {
        _testDir = new DirectoryInfo(Path.Combine(Path.GetTempPath(), $"timetracker-FactoryTests-{Guid.NewGuid()}"));

        _originalWorkingDir = Directory.GetCurrentDirectory();

        _testDir.Create();

        Directory.SetCurrentDirectory(_testDir.FullName);

        _storage = new();

        _storage.ContextId = Guid.NewGuid().ToString();

        _projectService = new(_storage);
        _taskService = new(_storage, _projectService);

        _originalStdOut = Console.Out;
        _originalStdErr = Console.Error;
        _consoleOutput = new StringWriter();
        _consoleError = new StringWriter();
    }

    public void Dispose()
    {
        if (Path.Exists(_originalWorkingDir))
            Directory.SetCurrentDirectory(_originalWorkingDir);

        if (_testDir.Exists)
            _testDir.Delete(recursive: true);
    }

    private RootCommand BuildCommandFactory()
    {
        var factory = new CommandFactory(
            _storage,
            _projectService,
            _taskService
        );

        return factory.BuildRootCommand();
    }

    [Fact]
    public void Init_WithProject()
    {
        var command = BuildCommandFactory();
        string[] cmdArgs = ["init", "Init Command Test Project"];

        _storage.CurrentDirectory = "/path/to/project/init";

        Console.SetOut(_consoleOutput);
        Console.SetError(_consoleError);

        var exitCode = command.Parse(cmdArgs).Invoke();

        Console.SetOut(_originalStdOut);
        Console.SetError(_originalStdErr);

        Console.WriteLine($"Init_WithProject(): Command finished with [{exitCode}].");
        Console.WriteLine($"Init_WithProject() - STDOUT:\n'{_consoleOutput.ToString()}'");
        Console.WriteLine($"Init_WithProject() - STDERR:\n'{_consoleError.ToString()}'");

        Assert.Equal(0, exitCode);

        Dictionary<string, string> projects = _storage.LoadProjectsConfig();

        Assert.NotNull(projects);
        Assert.Contains("Init Command Test Project", projects.Keys);
    }

    [Fact]
    public void Start_WithTimeProjectTagsDescription()
    {
        var command = BuildCommandFactory();
        string[] cmdArgs = ["start"
            , "--at", "2026-07-27 09:00"
            , "--project", "StartCommand"
            , "--tag", "urgent", "--tag", "backend"
            , "--description", "Project was given and registered previously"
        ];
        var namedProject = new Project(name: "StartCommand");

        _storage.CurrentDirectory = "/path/to/project/start";
        _storage.SaveProjectConfig(ref namedProject);
        _storage.SaveProjectsConfig(new Dictionary<string, string>
        {
            { namedProject.Name, namedProject.FullPath }
        });

        Console.SetOut(_consoleOutput);
        Console.SetError(_consoleError);

        var exitCode = command.Parse(cmdArgs).Invoke();

        Console.SetOut(_originalStdOut);
        Console.SetError(_originalStdErr);

        Console.WriteLine($"Start_WithTimeProjectTagsDescription(): Command finished with [{exitCode}].");
        Console.WriteLine($"Start_WithTimeProjectTagsDescription() - STDOUT:\n'{_consoleOutput.ToString()}'");
        Console.WriteLine($"Start_WithTimeProjectTagsDescription() - STDERR:\n'{_consoleError.ToString()}'");

        Assert.Equal(0, exitCode);

        Models.Task? task = _storage.LoadCurrentTask();

        Assert.NotNull(task);
    }

    [Fact]
    public void Start_DetectsExistingProject()
    {
        var command = BuildCommandFactory();
        string[] cmdArgs = ["start"
            , "--at", "2026-07-27 09:00"
            , "--description", "Project is detected from current directory"
        ];
        var detectableProject = new Project(name: "DetectedProject");

        _storage.CurrentDirectory = "/path/to/project/start";
        _storage.SaveProjectConfig(ref detectableProject);

        Console.SetOut(_consoleOutput);
        Console.SetError(_consoleError);

        var exitCode = command.Parse(cmdArgs).Invoke();

        Console.SetOut(_originalStdOut);
        Console.SetError(_originalStdErr);

        Console.WriteLine($"Start_DetectsExistingProject(): Command finished with [{exitCode}].");
        Console.WriteLine($"Start_DetectsExistingProject() - STDOUT:\n'{_consoleOutput.ToString()}'");
        Console.WriteLine($"Start_DetectsExistingProject() - STDERR:\n'{_consoleError.ToString()}'");

        Assert.Equal(0, exitCode);

        Models.Task? task = _storage.LoadCurrentTask();

        Assert.NotNull(task);
        Assert.Equal("DetectedProject", task!.Project);
        Assert.Equal("2026-07-27 09:00", task.Start.ToString("yyyy-MM-dd HH:mm"));
        Assert.NotNull(task.Description);
        Assert.Equal("Project is detected from current directory", task.Description);
        Assert.Contains("Started working on DetectedProject at 09:00:00", _consoleOutput.ToString());
    }

    [Fact]
    public void Stop_NoRunningTask()
    {
        var command = BuildCommandFactory();
        string[] cmdArgs = ["stop"];
        var directoryProject = new Project(name: "StopProject");

        _storage.CurrentDirectory = "/path/to/project/stop";
        _storage.SaveProjectConfig(ref directoryProject);

        Console.SetOut(_consoleOutput);
        Console.SetError(_consoleError);

        var exitCode = command.Parse(cmdArgs).Invoke();

        Console.SetOut(_originalStdOut);
        Console.SetError(_originalStdErr);

        Console.WriteLine($"Stop_NoRunningTask(): Command finished with [{exitCode}].");
        Console.WriteLine($"Stop_NoRunningTask() - STDOUT:\n'{_consoleOutput.ToString()}'");
        Console.WriteLine($"Stop_NoRunningTask() - STDERR:\n'{_consoleError.ToString()}'");

        Assert.Equal(1, exitCode);
        Assert.Contains("Command failed with Exception", _consoleError.ToString());

        Models.Task? task = _storage.LoadCurrentTask();

        Assert.Null(task);
    }

    [Fact]
    public void Continue_WithDescription()
    {
        var command = BuildCommandFactory();
        string[] cmdArgs = ["continue", "--description", "Revisit task"];
        var directoryProject = new Project(name: "ContinueProject");
        var startTime = DateTime.Now.AddMinutes(-17);
        var finishedTask = new Models.Task
        {
            Project = directoryProject.Name,
            Start = startTime,
            Stop = startTime.AddMinutes(11),
            Tags = new List<string> { "finished", "to be continued" },
        };

        _storage.CurrentDirectory = "/path/to/project/continue";
        _storage.SaveProjectConfig(ref directoryProject);

        // Save task file and current reference
        _storage.SaveTaskHistory(finishedTask);
        _storage.SavePreviousTask(finishedTask);

        Console.SetOut(_consoleOutput);
        Console.SetError(_consoleError);

        var exitCode = command.Parse(cmdArgs).Invoke();

        Console.SetOut(_originalStdOut);
        Console.SetError(_originalStdErr);

        Console.WriteLine($"Continue_WithDescription(): Command finished with [{exitCode}].");
        Console.WriteLine($"Continue_WithDescription() - STDOUT:\n'{_consoleOutput.ToString()}'");
        Console.WriteLine($"Continue_WithDescription() - STDERR:\n'{_consoleError.ToString()}'");

        Assert.Equal(0, exitCode);

        Models.Task? task = _storage.LoadCurrentTask();

        Assert.NotNull(task);
    }

    [Fact]
    public void Continue_KeepsTagsDescription()
    {
        var command = BuildCommandFactory();
        string[] cmdArgs = ["continue", "--tag", "keeps Tags"];
        var directoryProject = new Project(name: "ContinueProject");
        var startTime = DateTime.Now.AddMinutes(-11);
        var finishedTask = new Models.Task
        {
            Project = directoryProject.Name,
            Start = startTime,
            Stop = startTime.AddMinutes(3),
            Tags = new List<string> { "finished", "to be continued", "with description" },
            Description = "This task will add Tags and keep Description"
        };

        _storage.CurrentDirectory = "/path/to/project/continue";
        _storage.SaveProjectConfig(ref directoryProject);

        // Save task file and current reference
        _storage.SaveTaskHistory(finishedTask);
        _storage.SavePreviousTask(finishedTask);

        var exitCode = command.Parse(cmdArgs).Invoke();

        Console.SetOut(_originalStdOut);
        Console.SetError(_originalStdErr);

        Console.WriteLine($"Continue_KeepsTagsDescription(): Command finished with [{exitCode}].");
        Console.WriteLine($"Continue_KeepsTagsDescription() - STDOUT:\n'{_consoleOutput.ToString()}'");
        Console.WriteLine($"Continue_KeepsTagsDescription() - STDERR:\n'{_consoleError.ToString()}'");

        Assert.Equal(0, exitCode);

        Models.Task? task = _storage.LoadCurrentTask();

        Assert.NotNull(task);
        Assert.Equal(finishedTask.Description, task.Description);
        Assert.Contains("keeps Tags", task.Tags);

        foreach (var tag in finishedTask.Tags)
        {
            Assert.Contains(tag, task.Tags);
        }
    }

    /*
        [Fact]
        public void Report_ThisWeek_CalculatesCorrectDateRange()
        {
            // Verify the report command loads tasks with the expected date range
            _storage
                .Setup(s => s.LoadTaskHistory(
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>(),
                    It.IsAny<string?>()))
                .Returns(new List<TaskModel>());

            var parser = BuildParser();

            var result = parser.Parse("report --this week");
            result.Invoke();

            _storage.Verify(s => s.LoadTaskHistory(
                It.IsNotNull<DateTime?>(),   // fromDate = Monday of current week
                It.IsNotNull<DateTime?>(),   // toDate  = Sunday end-of-day
                null                          // report always passes null for project filter
            ), Times.Once);
        }

        [Fact]
        public void Export_WritesCsvWithExpectedColumns()
        {
            var sampleTasks = new List<TaskModel>
            {
                new() { Project = "Test", Tags = new() { "bug" }, Start = new DateTime(2026, 7, 27, 9, 0, 0), Stop = new DateTime(2026, 7, 27, 10, 0, 0) }
            };

            _storage
                .Setup(s => s.LoadTaskHistory(It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<string?>()))
                .Returns(sampleTasks);

            var tempFile = Path.Combine(Path.GetTempFileName());
            var parser = BuildParser();

            try
            {
                var result = parser.Parse($"export --file \"{tempFile}\"");
                var exit = result.Invoke();

                exit.Should().Be(0);
                File.Exists(tempFile).Should().BeTrue();

                var lines = File.ReadAllLines(tempFile);
                lines[0].Should().Be("Project,Tags,Duration,Start,Stop");
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void Export_WithoutFile_FailsWithError()
        {
            var parser = BuildParser();

            var result = parser.Parse("export");
            var errors = result.Errors;

            errors.Should().NotBeEmpty();
            // The --file option is marked Required, so the parser itself rejects it
            // before any action runs.
        }
        */
}