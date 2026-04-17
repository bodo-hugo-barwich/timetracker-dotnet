using System.CommandLine;
using TimeTracker.Services;
using TimeTracker.Commands;

// Initialize services
var storage = new Storage();
var projectService = new Projects(storage);
var taskService = new Tasks(storage, projectService);

// Build and run commands
var commandFactory = new CommandFactory(storage, projectService, taskService);
var rootCommand = commandFactory.BuildRootCommand();

return rootCommand.InvokeAsync(args).Result;

