# Time Tracker - .NET 10 Console Application

A command-line time tracking tool written in .NET 10 with support for subcommands.

## Installation

```bash
dotnet build
dotnet publish -c Release
```

## Usage

### Initialize a project

```bash
tracker init MyProject
```

### Start tracking time

```bash
tracker start
tracker start --project MyProject
tracker start --tag feature --tag bugfix --description "Working on something"
tracker start --at "2024-01-15 09:00"
```

### Stop tracking time

```bash
tracker stop
tracker stop --at "2024-01-15 17:30"
```

### Show current task

```bash
tracker current
```

### Continue last task

```bash
tracker continue
tracker continue --tag additional-tag
```

### Append to last task

```bash
tracker append
tracker append --project DifferentProject
```

### Show project status

```bash
tracker status
```

### List tracked tasks

```bash
tracker list
tracker list --project MyProject
tracker list --from "2024-01-01" --to "2024-01-31"
```

### Generate time report

```bash
tracker report --this day
tracker report --this week
tracker report --this month
tracker report --this 2024-01-15
```

### Export tasks to CSV

```bash
tracker export --file timetracker.csv
tracker export --file timetracker.csv --project MyProject
tracker export --file timetracker.csv --from "2024-01-01" --to "2024-01-31"
```

## Configuration

Configuration and task history are stored in `~/.TimeTracker/`

- `tracker.json` - Global configuration
- `projects.json` - Registered projects mapping
- `current` - Currently running task
- `previous` - Last completed task
- `tasks/` - Historical task records

## Features

- **Simple commands**: `start`, `stop`, `current`, `continue`, `append`
- **Project management**: Register and track multiple projects
- **Tags and descriptions**: Add context to your tasks
- **Time override**: Specify different start/stop times with `--at`
- **Task history**: View historical tasks with filtering
- **Status tracking**: See all registered projects
- **Time reports**: Generate daily, weekly, monthly reports
- **CSV export**: Export tasks to CSV for analysis
