using Xunit;
using System.CommandLine;
using System.Text.RegularExpressions;

using TimeTracker.Commands;
using TimeTracker.Services;
using TimeTracker.Models;

using TimeTracker.Tests.Mocks;

namespace TimeTracker.Tests.Commands;

public class ListCommandTests : IDisposable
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



    public ListCommandTests()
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
    public void List_FromTo()
    {
        var dayOfWeek = (int)DateTime.Now.DayOfWeek;
        var startFromDate = DateTime.Now.AddDays(-7).Date.AddHours(5);
        var endToDate = startFromDate.AddDays(2);
        var beforeFromTime = startFromDate.AddDays(-1).AddHours(-8).AddMinutes(-21);

        var command = BuildCommandFactory();
        string[] cmdArgs = ["list", "--from", startFromDate.ToString("yyyy-MM-dd")
            , "--to", endToDate.ToString("yyyy-MM-dd")];
        var directoryProject = new Project(name: "ReportProject");
        var differentProject = new Project(name: "DifferentProject");

        var beforeFromTask = new Models.Task
        {
            Project = directoryProject.Name,
            Start = beforeFromTime,
            Stop = beforeFromTime.AddMinutes(17),
            Tags = new List<string> { "before", "from", "date" },
            Description = "This task has taken place before From date"
        };
        var afterFromTask1 = new Models.Task
        {
            Project = differentProject.Name,
            Start = startFromDate.AddHours(2),
            Stop = startFromDate.AddHours(2).AddMinutes(21),
            Tags = new List<string> { "after", "from", "date" },
            Description = "This task was the first after the From date"
        };
        var afterFromTask2 = new Models.Task
        {
            Project = directoryProject.Name,
            Start = endToDate.AddHours(5),
            Stop = endToDate.AddHours(5).AddMinutes(11),
            Tags = new List<string> { "on", "to", "day" },
            Description = "This task took place on the day of the To date"
        };
        var afterToTask = new Models.Task
        {
            Project = directoryProject.Name,
            Start = endToDate.AddDays(1).AddHours(5),
            Stop = endToDate.AddDays(1).AddHours(5).AddMinutes(11),
            Tags = new List<string> { "after", "to", "date" },
            Description = "This task took place after the To date"
        };

        _storage.CurrentDirectory = "/path/to/project/another";
        _storage.SaveProjectConfig(ref differentProject);
        _storage.CurrentDirectory = "/path/to/project/report";
        _storage.SaveProjectConfig(ref directoryProject);

        // Save task file and current reference
        _storage.SaveTaskHistory(beforeFromTask);
        _storage.SaveTaskHistory(afterFromTask1);
        _storage.SaveTaskHistory(afterFromTask2);
        _storage.SaveTaskHistory(afterToTask);
        _storage.SavePreviousTask(afterToTask);

        // Verify the report command loads tasks with the expected date range
        Console.SetOut(_consoleOutput);
        Console.SetError(_consoleError);

        var exitCode = command.Parse(cmdArgs).Invoke();

        Console.SetOut(_originalStdOut);
        Console.SetError(_originalStdErr);

        Console.WriteLine($"Report_ThisWeek(): Command finished with [{exitCode}].");
        Console.WriteLine($"Report_ThisWeek() - STDOUT:\n'{_consoleOutput.ToString()}'");
        Console.WriteLine($"Report_ThisWeek() - STDERR:\n'{_consoleError.ToString()}'");

        Assert.Equal(0, exitCode);

        var commandOutput = _consoleOutput.ToString();
        var commandError = _consoleError.ToString();

        Assert.Empty(commandError);
        Assert.Contains(afterFromTask1.GetDisplayName(), commandOutput);
        Assert.Contains(afterFromTask2.GetDisplayName(), commandOutput);
        Assert.Matches(new Regex(@"total:\s+00:32:00", RegexOptions.IgnoreCase), commandOutput);
    }

    [Fact]
    public void List_OnDay()
    {
        var dayOfWeek = (int)DateTime.Now.DayOfWeek;
        var startOnDate = DateTime.Now.AddDays(-7).Date.AddHours(5);
        var beforeOnDay = startOnDate.AddDays(-1).AddHours(-8).AddMinutes(-21);

        var command = BuildCommandFactory();
        string[] cmdArgs = ["list", "--on", startOnDate.ToString("yyyy-MM-dd")];
        var directoryProject = new Project(name: "ReportProject");
        var differentProject = new Project(name: "DifferentProject");

        var beforeOnDayTask = new Models.Task
        {
            Project = directoryProject.Name,
            Start = beforeOnDay,
            Stop = beforeOnDay.AddMinutes(17),
            Tags = new List<string> { "before", "from", "date" },
            Description = "This task has taken place before On day"
        };
        var onDayTask1 = new Models.Task
        {
            Project = differentProject.Name,
            Start = startOnDate.AddHours(2),
            Stop = startOnDate.AddHours(2).AddMinutes(21),
            Tags = new List<string> { "on", "day", "first" },
            Description = "First task on the day of the On date"
        };
        var onDayTask2 = new Models.Task
        {
            Project = directoryProject.Name,
            Start = startOnDate.AddHours(10),
            Stop = startOnDate.AddHours(10).AddMinutes(11),
            Tags = new List<string> { "on", "day", "second" },
            Description = "Second task on the day of the On date"
        };
        var afterOnDayTask = new Models.Task
        {
            Project = directoryProject.Name,
            Start = startOnDate.AddDays(1).AddHours(5),
            Stop = startOnDate.AddDays(1).AddHours(5).AddMinutes(11),
            Tags = new List<string> { "after", "on", "date" },
            Description = "This task took place after the On day"
        };

        _storage.CurrentDirectory = "/path/to/project/another";
        _storage.SaveProjectConfig(ref differentProject);
        _storage.CurrentDirectory = "/path/to/project/report";
        _storage.SaveProjectConfig(ref directoryProject);

        // Save task file and current reference
        _storage.SaveTaskHistory(beforeOnDayTask);
        _storage.SaveTaskHistory(onDayTask1);
        _storage.SaveTaskHistory(onDayTask2);
        _storage.SaveTaskHistory(afterOnDayTask);
        _storage.SavePreviousTask(afterOnDayTask);

        // Verify the report command loads tasks with the expected date range
        Console.SetOut(_consoleOutput);
        Console.SetError(_consoleError);

        var exitCode = command.Parse(cmdArgs).Invoke();

        Console.SetOut(_originalStdOut);
        Console.SetError(_originalStdErr);

        Console.WriteLine($"Report_ThisWeek(): Command finished with [{exitCode}].");
        Console.WriteLine($"Report_ThisWeek() - STDOUT:\n'{_consoleOutput.ToString()}'");
        Console.WriteLine($"Report_ThisWeek() - STDERR:\n'{_consoleError.ToString()}'");

        Assert.Equal(0, exitCode);

        var commandOutput = _consoleOutput.ToString();
        var commandError = _consoleError.ToString();

        Assert.Empty(commandError);
        Assert.Contains(onDayTask1.GetDisplayName(), commandOutput);
        Assert.Contains(onDayTask2.GetDisplayName(), commandOutput);
        Assert.Matches(new Regex(@"total\:\s+00\:32\:00", RegexOptions.IgnoreCase), commandOutput);
    }
}