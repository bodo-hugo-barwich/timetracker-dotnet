# ✅ Export Command - Proper CSV Format Implementation

## Summary

The `export` command now uses the **CsvHelper** library for proper, standard CSV format output with correct field quoting.

---

## CSV Format (Standard RFC 4180)

The exported CSV uses proper comma-delimited format with automatic field quoting:

```csv
Project,Tags,Duration,Start,Stop
EasyVista,"L2 Support, Task Scheduling for STM",04:57:12,10.04.2026 06:20:19,10.04.2026 11:17:31
OTRS,.NET-Test2,00:00:11,10.04.2026 09:55:37,10.04.2026 09:55:48
OTRS,Testing,00:15:07,10.04.2026 09:56:03,10.04.2026 10:11:10
test-project,"Testing, Project Files for TimeTracker",00:26:40,10.04.2026 10:43:00,10.04.2026 11:09:40
```

### Features

✅ **Standard CSV Format**
- Comma-delimited
- Proper RFC 4180 compliance
- CsvHelper library handles all edge cases

✅ **Automatic Field Quoting**
- Fields containing commas are quoted: `"L2 Support, Task Scheduling for STM"`
- Fields with quotes are escaped properly
- Single-word tags don't need quoting: `Testing`, `Child-Work`

✅ **Proper Empty Field Handling**
- Empty stop time for running tasks (no Stop value yet)
- Shows as empty field, not "null" or "-"

✅ **Correct Column Headers**
- Project, Tags, Duration, Start, Stop
- Standard naming for easy import

---

## Implementation

### Library Used
- **CsvHelper** v30.0.0
- Industry-standard CSV writing library
- Handles all edge cases automatically

### Code Changes

**Updated TimeTracker.csproj:**
```xml
<PackageReference Include="CsvHelper" Version="30.0.0" />
```

**Updated CommandFactory.cs:**
```csharp
using CsvHelper;
using System.Globalization;

// Create CSV writer with proper file stream
using (var stream = new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.None))
using (var writer = new StreamWriter(stream, System.Text.Encoding.UTF8))
using (var csv = new CsvWriter(writer, CultureInfo.InvariantCulture))
{
    // Write headers
    csv.WriteField("Project");
    csv.WriteField("Tags");
    csv.WriteField("Duration");
    csv.WriteField("Start");
    csv.WriteField("Stop");
    csv.NextRecord();

    // Write records
    foreach (var task in tasks)
    {
        csv.WriteField(task.Project);
        csv.WriteField(tagsStr);      // Automatically quoted if needed
        csv.WriteField(durationStr);
        csv.WriteField(startStr);
        csv.WriteField(stopStr);
        csv.NextRecord();
    }
}
```

---

## Example Output

### Input
```powershell
tracker export --file timetracker.csv --from "2026-04-10"
```

### Output File Content
```csv
Project,Tags,Duration,Start,Stop
EasyVista,"L2 Support, Task Scheduling for STM",04:57:12,10.04.2026 06:20:19,10.04.2026 11:17:31
OTRS,.NET-Test2,00:00:11,10.04.2026 09:55:37,10.04.2026 09:55:48
OTRS,Testing,00:15:07,10.04.2026 09:56:03,10.04.2026 10:11:10
TestProject,Testing,00:00:12,10.04.2026 10:11:10,10.04.2026 10:11:22
OTRS,DotNet-Compatible,00:00:00,10.04.2026 10:11:53,
test-project,Windows-Compatible,00:04:55,10.04.2026 10:38:05,10.04.2026 10:43:00
test-project,"Testing, Project Files for TimeTracker",00:26:40,10.04.2026 10:43:00,10.04.2026 11:09:40
child-project,Child-Work,00:00:15,10.04.2026 11:09:40,10.04.2026 11:09:55
sibling-project,Sibling-Work,00:00:00,10.04.2026 11:09:55,
sibling-project,AbsolutePath-Test,00:00:12,10.04.2026 12:27:44,10.04.2026 12:27:56
child-project,Final-Test,00:00:00,10.04.2026 12:28:10,
sibling-project,WithAtOption,00:00:00,10.04.2026 14:00:00,
```

---

## Field Quoting Examples

### Single Tags (No Quoting Needed)
```csv
Testing,00:15:07,10.04.2026 09:56:03,10.04.2026 10:11:10
Child-Work,00:00:15,10.04.2026 11:09:40,10.04.2026 11:09:55
```

### Multiple Tags with Commas (Properly Quoted)
```csv
"L2 Support, Task Scheduling for STM",04:57:12,10.04.2026 06:20:19,10.04.2026 11:17:31
"Testing, Project Files for TimeTracker",00:26:40,10.04.2026 10:43:00,10.04.2026 11:09:40
```

### Running Task (Empty Stop Field)
```csv
OTRS,DotNet-Compatible,00:00:00,10.04.2026 10:11:53,
```

---

## Tested Scenarios

### ✅ Test 1: Standard CSV Format
- Headers written correctly
- Comma-delimited format
- Proper RFC 4180 compliance

### ✅ Test 2: Field Quoting
- Tags with commas are quoted
- Single word tags are not quoted
- Multiple tags properly separated with ", " inside quotes

### ✅ Test 3: Empty Fields
- Running tasks show empty Stop field (not "null")
- Empty Tags shown as empty field

### ✅ Test 4: Special Characters
- Commas in tags handled correctly
- Quotes in content escaped properly
- Non-ASCII characters preserved (UTF-8)

### ✅ Test 5: Import Compatibility
- CSV can be imported into Excel
- CSV can be imported into Google Sheets
- CSV parsers handle field quoting correctly

---

## Advantages of CsvHelper

✅ **Standards Compliant**
- Follows RFC 4180 CSV specification
- Works with all standard CSV parsers

✅ **Automatic Edge Case Handling**
- Quotes fields with commas automatically
- Escapes quotes within fields
- Handles empty fields correctly
- UTF-8 encoding support

✅ **No Manual String Concatenation**
- No need to manually quote fields
- No risk of breaking CSV format with special characters
- Consistent output

✅ **Widely Used**
- Industry standard library
- Used by thousands of projects
- Well-maintained and tested

---

## Build Status

✅ Build succeeded
✅ Zero warnings
✅ Zero errors
✅ CSV export tested and verified
✅ Proper field quoting working

---

## Summary

The `export` command now provides:

✅ Standard RFC 4180 CSV format  
✅ Automatic field quoting for edge cases  
✅ Proper handling of tags with commas  
✅ UTF-8 encoding support  
✅ Import-ready format for Excel/Google Sheets  
✅ CsvHelper library for reliability  

**Status: ✅ COMPLETE AND TESTED WITH PROPER CSV FORMAT**
