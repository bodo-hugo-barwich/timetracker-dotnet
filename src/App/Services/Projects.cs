using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using TimeTracker.Models;

namespace TimeTracker.Services;

public class Projects
{
    private readonly Storage _storage;
    private const string PROJECT_CONFIG_FILENAME = ".tracker.json";

    public Projects(Storage storage)
    {
        _storage = storage;
    }

    /// <summary>
    /// Initialize a new project in the current directory
    /// - Creates .tracker.json with project details
    /// - Registers project in global projects.json with full path to .tracker.json
    /// </summary>
    public void InitializeProject(string? parentProject = null, string? projectName = null)
    {
        var cwd = Directory.GetCurrentDirectory();

        projectName ??= new DirectoryInfo(cwd).Name;

        // Create .tracker.json in current directory
        var projectConfigPath = Path.Combine(cwd, PROJECT_CONFIG_FILENAME);

        // Create project config object
        var projectConfig = new Dictionary<string, string> { { "project", projectName } };

        if (!string.IsNullOrEmpty(parentProject))
        {
            projectConfig["parent"] = parentProject;
        }

        var json = JsonSerializer.Serialize(projectConfig, new JsonSerializerOptions { WriteIndented = true });

        File.WriteAllText(projectConfigPath, json);

        // Register in global projects.json with FULL PATH to .tracker.json
        var projects = _storage.LoadProjectsConfig();

        projects[projectName] = projectConfigPath;  // Store full path to .tracker.json

        _storage.SaveProjectsConfig(projects);

        Console.WriteLine($"Initialized project '{projectName}' in {cwd}");

        if (!string.IsNullOrEmpty(parentProject))
        {
            Console.WriteLine($"Parent project: {parentProject}");
        }

        Console.WriteLine($"Created: {projectConfigPath}");
    }

    /// <summary>
    /// Find the current project by looking for .tracker.json in current or parent directories
    /// </summary>
    public static (string ProjectName, string ProjectPath, string? ParentProject)? FindDirectoryProject()
    {
        var cwd = Directory.GetCurrentDirectory();
        var currentDir = new DirectoryInfo(cwd);

        // Search upward through directory tree
        while (currentDir != null)
        {
            var trackerFile = Path.Combine(currentDir.FullName, PROJECT_CONFIG_FILENAME);
            if (File.Exists(trackerFile))
            {
                try
                {
                    var json = File.ReadAllText(trackerFile);
                    var config = JsonSerializer.Deserialize<JsonElement>(json);

                    if (config.TryGetProperty("project", out var projectNameElem))
                    {
                        var projectName = projectNameElem.GetString();
                        if (!string.IsNullOrEmpty(projectName))
                        {
                            // Check for explicit parent reference
                            string? parentProject = null;
                            if (config.TryGetProperty("parent", out var parentElem))
                            {
                                parentProject = parentElem.GetString();
                            }

                            // Return project name, directory, and optional parent
                            return (projectName, currentDir.FullName, parentProject);
                        }
                    }
                }
                catch
                {
                    // Continue searching
                }
            }

            currentDir = currentDir.Parent;
        }

        return null;
    }

    /// <summary>
    /// Get the project name from the current directory or parent directories
    /// </summary>
    public static string? GetDirectoryProjectName()
    {
        var projectInfo = FindDirectoryProject();

        return projectInfo?.ProjectName;
    }

    /// <summary>
    /// Get the project directory path
    /// </summary>
    public static string? GetProjectPath()
    {
        var projectInfo = FindDirectoryProject();
        return projectInfo?.ProjectPath;
    }

    /// <summary>
    /// Get the parent project name if explicitly defined
    /// </summary>
    public static string? GetParentProject()
    {
        var projectInfo = FindDirectoryProject();

        return projectInfo?.ParentProject;
    }

    /// <summary>
    /// Get all registered projects
    /// </summary>
    public Dictionary<string, string> GetAllProjects()
    {
        return _storage.LoadProjectsConfig();
    }

    /// <summary>
    /// Remove a project from the registry
    /// </summary>
    public void RemoveProject(string projectName)
    {
        var projects = _storage.LoadProjectsConfig();

        projects.Remove(projectName);

        _storage.SaveProjectsConfig(projects);
    }

    /// <summary>
    /// Get the parent project for a given task project name
    /// Searches for .tracker.json in the projects registry
    /// </summary>
    public string? GetParentProjectForTask(Task task)
    {
        var projects = _storage.LoadProjectsConfig();

        // Find the .tracker.json file for this project
        if (!projects.TryGetValue(task.Project, out var trackerPath))
            return null;

        try
        {
            if (!File.Exists(trackerPath))
                return null;

            var json = File.ReadAllText(trackerPath);
            var config = JsonSerializer.Deserialize<JsonElement>(json);

            if (config.TryGetProperty("parent", out var parentElem))
            {
                return parentElem.GetString();
            }
        }
        catch
        {
            // Return null if can't read file
        }

        return null;
    }
}
