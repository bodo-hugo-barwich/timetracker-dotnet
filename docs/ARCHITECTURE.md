# TimeTracker - .NET 10 Subcommand Console Application

A modern rewrite of the Perl App::TimeTracker in C# as a .NET 10 console application with subcommands.

## Project Structure

```
TimeTracker/
├── TimeTracker.csproj           # Project file for .NET 10
├── Program.cs                   # Application entry point
├── Models/
│   ├── Task.cs                  # Task data model
│   └── TrackerConfig.cs         # Configuration model
├── Services/
│   ├── StorageService.cs        # File storage and JSON serialization
│   ├── ProjectService.cs        # Project management
│   └── TaskService.cs           # Task operations (start, stop, etc.)
├── Commands/
│   └── CommandFactory.cs        # Command definition and handlers
└── bin/                         # Build outputs
```

## Features

This .NET 10 application implements all core functionality of the original Perl time tracker:

### Commands

- **init** - Initialize a new project
- **start** - Start tracking time on a task
- **stop** - Stop tracking the current task
- **current** - Show the currently running task
- **append** - Continue from the last completed task
- **continue** - Continue the last task with optional new tags
- **status** - Show all registered projects
- **list** - List historical tasks with optional filtering

### Task Management

- Track start and stop times for tasks
- Add multiple tags to categorize work
- Add descriptions to tasks
- Override start/stop times with `--at` option
- Automatic time calculation

### Data Storage

Configuration and task data are stored in `~/.TimeTracker/`:
- `tracker.json` - Global settings
- `projects.json` - Project mappings
- `current` - Currently running task
- `previous` - Last completed task
- `tasks/` - Historical task records

## Building

### Prerequisites

- .NET 10 SDK or later
- Windows, Linux, or macOS

### Build

```bash
dotnet build
```

### Run

```bash
dotnet run -- [command] [options]
```

### Publish

```bash
dotnet publish --configuration Release --output ./dist
```

## Usage Examples

### Initialize a project

```bash
dotnet run -- init MyProject
dotnet run -- init AnotherProject --path /path/to/project
```

### Start tracking

```bash
# Start with auto-detected project
dotnet run -- start

# Start with specific project
dotnet run -- start --project MyProject

# Add tags and description
dotnet run -- start --tag feature --tag bugfix --description "Implementing new API"

# Override start time
dotnet run -- start --at "2024-01-15 09:00"
```

### Stop tracking

```bash
# Stop current task
dotnet run -- stop

# Stop with specific time
dotnet run -- stop --at "2024-01-15 17:30"
```

### View tasks

```bash
# Show current task
dotnet run -- current

# Show all projects
dotnet run -- status

# List all tasks
dotnet run -- list

# List tasks for specific project
dotnet run -- list --project MyProject

# List tasks in date range
dotnet run -- list --from "2024-01-01" --to "2024-01-31"
```

### Continue working

```bash
# Continue last task
dotnet run -- continue

# Continue last task with additional tags
dotnet run -- continue --tag additional-tag

# Append (continue from last task's end time)
dotnet run -- append
dotnet run -- append --project DifferentProject
```

## Architecture

### Models

**Task**
- Project: Project name
- Start: Task start time
- Stop: Task stop time (nullable if running)
- Tags: List of tags for categorization
- Description: Optional task description
- Duration: Computed property (Stop - Start)
- IsRunning: Computed property (Stop is null)

**TrackerConfig**
- ProjectPaths: Dictionary mapping project names to paths
- GlobalSettings: Dictionary for future extension

### Services

**StorageService**
- Manages file I/O and JSON serialization
- Loads/saves configuration files
- Handles task history persistence
- Creates directory structure on first run

**ProjectService**
- Register and manage projects
- Auto-detect current project from working directory
- List all registered projects

**TaskService**
- Start new tasks
- Stop running tasks
- Continue previous tasks
- Show current task status
- Append to task timeline
- Validate time ranges

**CommandFactory**
- Builds System.CommandLine command tree
- Defines all subcommands and options
- Handles command routing and invocation

## Key Differences from Perl Version

1. **Language**: C# instead of Perl
2. **Framework**: .NET 10 instead of Moose/Perl modules
3. **CLI Framework**: System.CommandLine instead of custom Perl parsing
4. **Data Format**: JSON (same) instead of Perl modules
5. **Configuration**: Same directory structure (~/.TimeTracker/)
6. **Performance**: Compiled binary vs interpreted Perl script

## Dependencies

- System.CommandLine (2.0.0-beta4.22272.1) - Command-line parsing
- System.Text.Json - JSON serialization (built-in)

## Development

### Build with Debug Information

```bash
dotnet build --configuration Debug
```

### Run Tests (when added)

```bash
dotnet test
```

### Code Style

The project follows C# conventions:
- PascalCase for class and method names
- camelCase for local variables
- Nullable reference types enabled
- Async/await patterns where applicable

## Future Enhancements

- [ ] Add unit tests
- [ ] Add configuration file for default options
- [ ] Add report generation (daily, weekly, monthly summaries)
- [ ] Add data export to CSV/JSON
- [ ] Add plugins/extensions system
- [ ] Add web API version
- [ ] Add desktop GUI

## License

Same as original Perl App::TimeTracker

## Migration Notes

This is a complete rewrite of the Perl-based App::TimeTracker. It maintains API compatibility at the command level but is implemented from scratch using .NET 10.

All task data is stored in the same JSON format and location as the original, ensuring data compatibility for migration and backup purposes.
