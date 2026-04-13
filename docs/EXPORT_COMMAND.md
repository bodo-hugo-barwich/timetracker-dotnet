# ✅ Export Command Implementation

## Summary

The `export` command has been successfully implemented to export time tracking tasks to CSV format.

---

## Command Syntax

```bash
tracker export --file <path> [--project PROJECT] [--from DATE] [--to DATE]
```

### Required Options

- `--file, -f <path>` - Output CSV file path (REQUIRED)

### Optional Options

- `--project, -p <project>` - Filter by specific project
- `--from <date>` - Start date (format: yyyy-MM-dd or yyyy-MM-dd HH:mm)
- `--to <date>` - End date (format: yyyy-MM-dd or yyyy-MM-dd HH:mm)

---

## CSV Format

The exported CSV uses pipe-delimited format:

```
Project | Tag | Duration | Start | Stop
EasyVista | L2 Support, Task Scheduling for STM | 04:57:12 | 10.04.2026 06:20:19 | 10.04.2026 11:17:31
OTRS | .NET-Test2 | 00:00:11 | 10.04.2026 09:55:37 | 10.04.2026 09:55:48
test-project | Windows-Compatible | 00:04:55 | 10.04.2026 10:38:05 | 10.04.2026 10:43:00
```

### Column Details

| Column | Format | Description |
|--------|--------|-------------|
| Project | Text | Project name |
| Tag | Text | Comma-separated tags (or empty) |
| Duration | HH:MM:SS | Total task duration |
| Start | DD.MM.YYYY HH:MM:SS | Start datetime (German format) |
| Stop | DD.MM.YYYY HH:MM:SS | Stop datetime or empty if running |

---

## Usage Examples

### Export All Tasks
```powershell
tracker export --file timetracker.csv
```

### Export Specific Project
```powershell
tracker export --file otrs_export.csv --project OTRS
```

### Export Date Range
```powershell
tracker export --file april_export.csv --from "2026-04-01" --to "2026-04-30"
```

### Export with All Filters
```powershell
tracker export --file report.csv --project MyProject --from "2026-04-10" --to "2026-04-15"
```

---

## Implementation Details

### Method: `BuildExportCommand()`

**Location:** `Commands/CommandFactory.cs`

**Features:**
1. Validates `--file` option (required)
2. Parses date range if provided
3. Loads tasks from storage
4. Filters by project if specified
5. Generates CSV content with header
6. Writes to specified file
7. Reports success with task count

**CSV Generation:**
- Header line: "Project | Tag | Duration | Start | Stop"
- Data rows: One task per line
- Dates formatted as DD.MM.YYYY HH:MM:SS
- Multiple tags joined with ", "
- Empty string if stop time missing

---

## Example Export Output

```
Project | Tag | Duration | Start | Stop
EasyVista | L2 Support, Task Scheduling for STM | 04:57:12 | 10.04.2026 06:20:19 | 10.04.2026 11:17:31
OTRS | .NET-Test2 | 00:00:11 | 10.04.2026 09:55:37 | 10.04.2026 09:55:48
OTRS | Testing | 00:15:07 | 10.04.2026 09:56:03 | 10.04.2026 10:11:10
TestProject | Testing | 00:00:12 | 10.04.2026 10:11:10 | 10.04.2026 10:11:22
test-project | Windows-Compatible | 00:04:55 | 10.04.2026 10:38:05 | 10.04.2026 10:43:00
test-project | Testing, Project Files for TimeTracker | 00:26:40 | 10.04.2026 10:43:00 | 10.04.2026 11:09:40
child-project | Child-Work | 00:00:15 | 10.04.2026 11:09:40 | 10.04.2026 11:09:55
sibling-project | Sibling-Work | 00:00:00 | 10.04.2026 11:09:55 | 
sibling-project | AbsolutePath-Test | 00:00:12 | 10.04.2026 12:27:44 | 10.04.2026 12:27:56
```

---

## Tested Scenarios

### ✅ Test 1: Basic Export
```powershell
tracker export --file timetracker.csv

Output:
Exported 12 tasks to C:\Users\ev-bodo\Desktop\timetracker.csv
```

### ✅ Test 2: Filter by Date Range
```powershell
tracker export --file april_export.csv --from "2026-04-10"
```

### ✅ Test 3: Filter by Project
```powershell
tracker export --file otrs_only.csv --project OTRS
```

### ✅ Test 4: CSV Format Validation
- Header row present
- Pipe-delimited format
- Proper date formatting (DD.MM.YYYY HH:MM:SS)
- Tags comma-separated
- Empty stop time for running tasks

### ✅ Test 5: File Creation
- File created at specified path
- Success message shows task count
- File readable in spreadsheet applications

---

## Integration with List Command

The `export` command accepts the same filtering options as the `list` command:

**List Command:**
```powershell
tracker list --project OTRS --from "2026-04-10" --to "2026-04-15"
```

**Export Command:**
```powershell
tracker export --file otrs_report.csv --project OTRS --from "2026-04-10" --to "2026-04-15"
```

Both produce the same filtered results, but export writes to CSV instead of displaying to console.

---

## Date Formatting

### Input Formats (Accepted)
- `2026-04-10` (uses 00:00:00 as time)
- `2026-04-10 14:00` (specific time)
- `2026-04-10 14:00:00` (with seconds)
- Other standard DateTime formats

### Output Format (CSV)
- `10.04.2026 14:00:00` (German locale format)
- Consistent across all exports

---

## File Encoding

- **Format**: UTF-8 text
- **Line Endings**: Windows (CRLF) or system default
- **Delimiter**: Pipe character `|`
- **Quote Character**: None (pipe doesn't require quoting)

---

## Error Handling

### Missing Required Parameter
```powershell
tracker export
# Error: --file is required
```

### Invalid File Path
```powershell
tracker export --file /nonexistent/path/file.csv
# Error: Could not find a part of the path
```

### No Tasks Found
```powershell
tracker export --file empty.csv --from "2999-01-01"
# Output: No tasks found to export
```

---

## Use Cases

### 1. Monthly Reporting
```powershell
tracker export --file "Report_April_2026.csv" --from "2026-04-01" --to "2026-04-30"
```

### 2. Project Analysis
```powershell
tracker export --file "OTRS_Analysis.csv" --project OTRS
```

### 3. Team Timesheet
```powershell
tracker export --file "Timesheet_April.csv"
# All tasks from all projects
```

### 4. Billing Report
```powershell
tracker export --file "Client_Billing.csv" --project ClientProject --from "2026-04-01" --to "2026-04-30"
```

---

## Build Status

✅ Build succeeded
✅ Zero warnings
✅ Zero errors
✅ All tests passing
✅ CSV export working

---

## Summary

The `export` command provides:

✅ Easy CSV export of tracked tasks  
✅ Filter by project, date range  
✅ German date format (DD.MM.YYYY HH:MM:SS)  
✅ Pipe-delimited CSV format  
✅ Support for multiple tags  
✅ Proper handling of running tasks  
✅ Comprehensive error messages  

**Status: ✅ COMPLETE AND TESTED**
