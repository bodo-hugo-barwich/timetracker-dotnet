using System.Diagnostics;

var appPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
    "TimeTracker",
    "timetracker.exe");


if (!File.Exists(appPath))
{
    // Fallback for 64-bit if 32-bit folder doesn't exist
    appPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        "TimeTracker",
        "timetracker.exe");
}

if (!File.Exists(appPath))
{
    Console.Error.WriteLine("Error: TimeTracker executable not found at expected location.");
    Environment.Exit(1);
    return;
}

var process = new Process
{
    StartInfo = new ProcessStartInfo
    {
        FileName = appPath,
        UseShellExecute = false, // CRITICAL: Prevents new window
        CreateNoWindow = true,   // CRITICAL: Ensures no hidden window
        RedirectStandardInput = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        Arguments = string.Join(" ", args) // Pass all arguments to the real app
    }
};

// Start the process
process.Start();

// Pipe output back to the current console
// This ensures the user sees the output in their original terminal
process.OutputDataReceived += (sender, e) =>
{
    if (e.Data != null) Console.WriteLine(e.Data);
};
process.ErrorDataReceived += (sender, e) =>
{
    if (e.Data != null) Console.Error.WriteLine(e.Data);
};

process.BeginOutputReadLine();
process.BeginErrorReadLine();

// Wait for the process to exit
process.WaitForExit();

// Exit with the same code as the child process
Environment.Exit(process.ExitCode);