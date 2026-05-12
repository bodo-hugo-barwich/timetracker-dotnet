using System.CommandLine;
using System.CommandLine.Invocation;

using TimeTracker.Commands;
using TimeTracker.Services;

// Initialize services
var storage = new Storage();
var projectService = new Projects(storage);
var taskService = new Tasks(storage, projectService);

// Build and run commands
var commandFactory = new CommandFactory(storage, projectService, taskService);
var rootCommand = commandFactory.BuildRootCommand();

return rootCommand.Parse(args).Invoke();
