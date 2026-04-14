# Quick Start Guide - Time Tracker .NET 10

## Installation

1. Clone or download the project
2. Ensure you have .NET 10 SDK installed
3. Navigate to the project directory

## First Run

### Initialize your first project

```bash
dotnet run -- init MyProject
```

This creates a project in the current directory and registers it for tracking.

### Start tracking time

```bash
dotnet run -- start
```

This starts the timer for your project. The application automatically detects which project you're in based on the current working directory.

### Add tags and description

```bash
dotnet run -- start --tag feature --description "Implementing user login"
```

### Check what you're currently working on

```bash
dotnet run -- current
```

Output:
```
Working 00:12:34 on MyProject [feature]
Started at 2024-01-10 09:15:30
```

### Stop tracking

```bash
dotnet run -- stop
```

Output:
```
Worked 00:30:45 on MyProject [feature]
```

## Common Workflows

### Daily standup - Show what you did yesterday

```bash
dotnet run -- list --from "2024-01-09" --to "2024-01-09"
```

### Check your current week

```bash
dotnet run -- list --from "2024-01-08" --to "2024-01-12"
```

### Continue working on a task

After you stopped a task, you can continue with:

```bash
dotnet run -- continue
```

This starts a new task for the same project, continuing from where you left off.

### Work on a different project's task

```bash
dotnet run -- append --project AnotherProject
```

## Registering Multiple Projects

You can register multiple projects:

```bash
dotnet run -- init ProjectA --path /path/to/ProjectA
dotnet run -- init ProjectB --path /path/to/ProjectB
dotnet run -- init ProjectC
```

The application automatically switches between projects based on your working directory.

## Managing Time Manually

### Override start time

```bash
dotnet run -- start --at "2024-01-10 08:00"
```

### Override stop time

```bash
dotnet run -- stop --at "2024-01-10 17:00"
```

### Continue from a specific time

```bash
dotnet run -- append --at "2024-01-10 13:00"
```

## Viewing Your Data

### Show all registered projects

```bash
dotnet run -- status
```

### List all tasks ever tracked

```bash
dotnet run -- list
```

### Filter by project

```bash
dotnet run -- list --project MyProject
```

### Filter by date range

```bash
dotnet run -- list --from "2024-01-01" --to "2024-01-31"
```

## Tips & Tricks

1. **Quick start in any directory**: `cd ~/work/MyProject && dotnet run -- start`
   - If you've registered MyProject, it automatically detects the project

2. **Use tags for filtering**: Tag everything consistently
   ```bash
   dotnet run -- start --tag devops --tag deployment
   ```

3. **Add meaningful descriptions**: Helps when reviewing later
   ```bash
   dotnet run -- start --description "Fixed critical bug in auth service"
   ```

4. **Review frequently**: Check your tracking regularly
   ```bash
   dotnet run -- list --from "2024-01-01" --to "2024-01-07"
   ```

5. **Continue working**: Seamlessly move between tasks
   ```bash
   dotnet run -- stop
   dotnet run -- continue  # Same project
   # or
   dotnet run -- append --project DifferentProject
   ```

## Storage

Your data is stored in `~/.TimeTracker/`:

- `tracker.json` - Configuration
- `projects.json` - Project mappings
- `current` - Currently running task
- `previous` - Last completed task
- `tasks/` - All historical tasks

You can safely backup this directory to preserve your time tracking history.

## Troubleshooting

### "No project specified"

**Problem**: Error when trying to start without a project

**Solution**: 
- Initialize a project: `dotnet run -- init MyProject`
- Or specify project: `dotnet run -- start --project MyProject`

### "No previous task to continue"

**Problem**: Can't continue when there's no history

**Solution**:
- Start a new task: `dotnet run -- start`
- Complete it: `dotnet run -- stop`
- Then continue: `dotnet run -- continue`

### Lost configuration

**Problem**: Missing data after restart

**Solution**: Check `~/.TimeTracker/` directory. The application creates it automatically, but if it's missing:
- Re-register projects: `dotnet run -- init MyProject`
- Re-run `dotnet run -- --help` to initialize structure

## Getting Help

```bash
dotnet run -- --help
dotnet run -- [command] --help
```

For example:
```bash
dotnet run -- start --help
```

Shows all available options for the start command.
