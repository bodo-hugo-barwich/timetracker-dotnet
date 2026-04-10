# TimeTracker Data Storage Structure

## Overview

The TimeTracker .NET 10 application uses JSON files for persistence. The data is stored in `~/.TimeTracker/` with the following structure:

## Directory Layout

```
~/.TimeTracker/
├── tracker.json          # Global configuration
├── projects.json         # Project name -> path mappings
├── current               # Path reference to currently running task
├── previous              # Path reference to last completed task
└── tasks/
    ├── 2026-04-10_08-14-54.json
    ├── 2026-04-10_08-37-21.json
    └── 2026-04-10_08-41-23.json
```

## File Descriptions

### tracker.json
Global configuration file.

**Contents:**
```json
{
  "ProjectPaths": {},
  "GlobalSettings": {}
}
```

### projects.json
Maps project names to their file paths.

**Contents:**
```json
{
  "MyProject": "/path/to/MyProject",
  "AnotherProject": "/path/to/AnotherProject"
}
```

### current
Contains only the filename (path reference) to the currently running task.

**Contents:**
```
2026-04-10_08-41-23.json
```

**Note:** This file is deleted when no task is running.

### previous
Contains only the filename (path reference) to the last completed task.

**Contents:**
```
2026-04-10_08-37-21.json
```

### tasks/*.json
Individual task files stored in the tasks directory. Filename format: `YYYY-MM-DD_HH-mm-ss.json`

**Contents (Example):**
```json
{
  "Project": "TestProject2",
  "Start": "2026-04-10T08:37:21.2523655+03:00",
  "Stop": "2026-04-10T08:37:35.6661376+03:00",
  "Tags": [
    "testing"
  ],
  "Description": null,
  "Duration": "00:00:14.4137721",
  "IsRunning": false
}
```

## Key Design Decisions

### ✅ Single Source of Truth
- Task data is stored ONCE in `tasks/` directory
- `current` and `previous` are mere references (pointers)
- No duplication = no sync issues

### ✅ Path References (Not Full JSON)
- `current` file contains: `2026-04-10_08-41-23.json`
- NOT the full JSON task data
- Lightweight and efficient
- Easy to identify which task is active

### ✅ Consistent Filename Format
- Filenames use the task start time: `YYYY-MM-DD_HH-mm-ss.json`
- Ensures unique filenames
- Chronological ordering in directory
- Easy to sort and filter

### ✅ Computed Properties Included
- `Duration` = Stop - Start (computed on save)
- `IsRunning` = Stop is null (computed on save)
- Stored for convenience, not required for reconstruction

## Data Flow

### Starting a Task
```
1. Create Task object
2. Save to tasks/TIMESTAMP.json
3. Write TIMESTAMP.json to current file
```

### Stopping a Task
```
1. Load current task reference
2. Load actual task from tasks/TIMESTAMP.json
3. Set Stop time
4. Save updated task to tasks/TIMESTAMP.json
5. Write TIMESTAMP.json to previous file
6. Delete current file
```

### Continuing a Task
```
1. Load previous task reference
2. Load actual task from tasks/TIMESTAMP.json
3. Create new Task with same project/tags
4. Save new task to tasks/NEW_TIMESTAMP.json
5. Write NEW_TIMESTAMP.json to current file
```

## Task Properties

| Property | Type | Nullable | Description |
|----------|------|----------|-------------|
| Project | string | ❌ | Project name |
| Start | DateTime | ❌ | When task started |
| Stop | DateTime | ✅ | When task stopped (null if running) |
| Tags | List<string> | ❌ | Categorization tags |
| Description | string | ✅ | Optional task description |
| Duration | TimeSpan | ✅ | Computed: Stop - Start |
| IsRunning | bool | ❌ | Computed: Stop is null |

## Examples

### Current Running Task
```
~/.TimeTracker/current
↓
Contains: "2026-04-10_08-41-23.json"
↓
~/.TimeTracker/tasks/2026-04-10_08-41-23.json
↓
{
  "Project": "MyProject",
  "Start": "2026-04-10T08:41:23...",
  "Stop": null,           ← Still running
  "Tags": ["development"],
  "IsRunning": true
}
```

### Previous Completed Task
```
~/.TimeTracker/previous
↓
Contains: "2026-04-10_08-37-21.json"
↓
~/.TimeTracker/tasks/2026-04-10_08-37-21.json
↓
{
  "Project": "MyProject",
  "Start": "2026-04-10T08:37:21...",
  "Stop": "2026-04-10T08:37:35...",  ← Completed
  "Tags": ["testing"],
  "Duration": "00:00:14.4137721",
  "IsRunning": false
}
```

## Backward Compatibility

This structure maintains backward compatibility with the Perl version:
- Same directory location: `~/.TimeTracker/`
- Same JSON format for tasks
- Can read Perl-generated task files
- Can write files that Perl version can read

## Storage Operations

### Creating a New Task
```csharp
_storage.SaveCurrentTask(task);  // Saves to tasks/ + writes reference to current
```

### Retrieving Current Task
```csharp
var task = _storage.LoadCurrentTask();  // Reads current file, loads from tasks/
```

### Retrieving Previous Task
```csharp
var task = _storage.LoadPreviousTask();  // Reads previous file, loads from tasks/
```

### Viewing History
```csharp
var tasks = _storage.LoadTaskHistory(from, to, project);  // Loads all from tasks/
```

## Benefits of This Design

1. **No Duplication** - Each task stored once
2. **Efficiency** - Small reference files for quick lookups
3. **Reliability** - Single source of truth prevents sync issues
4. **Scalability** - Can handle thousands of task files
5. **Debuggability** - Easy to inspect task files directly
6. **Portability** - Simple JSON format, no special tools needed
7. **Compatibility** - Works with Perl version's format

## File Size Reference

| File Type | Typical Size |
|-----------|--------------|
| current | ~30 bytes |
| previous | ~30 bytes |
| Single task JSON | ~200-400 bytes |
| tracker.json | ~50 bytes |
| projects.json | ~100 bytes |

## Cleanup

The application automatically manages:
- ✅ Creates `~/.TimeTracker/` if missing
- ✅ Creates `tasks/` subdirectory
- ✅ Initializes config files
- ✅ Deletes `current` when task ends
- ✅ Maintains `previous` for reference

Manual cleanup notes:
- Safe to delete tasks/ files (archived tasks)
- Don't delete current/previous while running
- Can safely edit JSON files for corrections
- Backup `~/.TimeTracker/` for data safety
