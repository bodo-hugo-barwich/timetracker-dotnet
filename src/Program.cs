using System.CommandLine;
using System.CommandLine.Invocation;

using TimeTracker.Commands;
using TimeTracker.Services;

// Normalise single quoted arguments that PowerShell splits into multiple tokens
var preprocessedArgs = ArgumentCleaner.NormalizeArguments(args);

// Initialize services
var storage = new Storage();
var projectService = new Projects(storage);
var taskService = new Tasks(storage, projectService);

// Build and run commands
var commandFactory = new CommandFactory(storage, projectService, taskService);
var rootCommand = commandFactory.BuildRootCommand();

return rootCommand.Parse(preprocessedArgs).Invoke();
