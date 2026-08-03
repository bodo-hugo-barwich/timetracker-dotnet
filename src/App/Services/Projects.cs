using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using TimeTracker.Models;

namespace TimeTracker.Services;

public class Projects
{
    private readonly IStorage _storage;

    public Projects(IStorage storage)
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
        // Create project config object
        Project projectConfig = new(name: projectName, parent: parentProject);

        var projectConfigPath = _storage.SaveProjectConfig(ref projectConfig);

        // Register in global projects.json with FULL PATH to .tracker.json
        var projects = _storage.LoadProjectsConfig();

        projects[projectConfig.Name] = projectConfigPath;  // Store full path to .tracker.json

        _storage.SaveProjectsConfig(projects);

        Console.WriteLine($"Project '{projectConfig.Name}': Project was initialized.");
        Console.WriteLine($"Project Directory: '{Path.GetDirectoryName(projectConfig.FullPath)}{Path.DirectorySeparatorChar}'");

        if (!string.IsNullOrEmpty(projectConfig.Parent))
        {
            Console.WriteLine($"Parent Project: '{projectConfig.Parent}'");
        }

        Console.WriteLine($"Project File: '{projectConfig.FullPath}'");
    }

    /// <summary>
    /// Get a Project instance providing its name.
    /// If the requested Project does not exist or is not registered null is returned.
    /// </summary>
    public Project? GetProjectByName(string? projectName = null)
    {
        string projectPath = string.Empty;
        Project? foundProject = null;

        if (projectName != null)
        {
            var projects = _storage.LoadProjectsConfig();

            if (projects == null || !projects.ContainsKey(projectName))
                //The requested Project does not exist or is not registered
                return foundProject;

            projectPath = projects[projectName];
        }

        if (!string.IsNullOrEmpty(projectPath))
        {
            // Auto-detect project from current directory
            foundProject = _storage.LoadProjectConfig(projectPath);
        }
        else
        {
            foundProject = _storage.FindDirectoryProject();
        }

        return foundProject;
    }

    /*
        /// <summary>
        /// Get the project name from the current directory or parent directories
        /// </summary>
        public static string? GetDirectoryProjectName()
        {
            var projectInfo = _storage.FindDirectoryProject();

            return projectInfo?.Name;
        }
        */

    /*
        /// <summary>
        /// Get the project directory path
        /// </summary>
        public static string? GetProjectPath()
        {
            var projectInfo = _storage.FindDirectoryProject();

            return projectInfo?.FullPath;
        }
        */

    /*
        /// <summary>
        /// Get the parent project name if explicitly defined
        /// </summary>
        public static string? GetParentProject()
        {
            var projectInfo = _storage.FindDirectoryProject();

            return projectInfo?.Parent;
        }
    */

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
                return parentElem.GetString();

        }
        catch
        {
            // Return null if can't read file
        }

        return null;
    }
}
