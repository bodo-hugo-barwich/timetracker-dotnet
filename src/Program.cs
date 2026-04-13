using System.CommandLine;
using TimeTracker.Services;
using TimeTracker.Commands;

// Initialize services
var storage = new StorageService();
var projectService = new ProjectService(storage);
var taskService = new TaskService(storage, projectService);

// Build and run commands
var commandFactory = new CommandFactory(storage, projectService, taskService);
var rootCommand = commandFactory.BuildRootCommand();

return rootCommand.InvokeAsync(args).Result;

