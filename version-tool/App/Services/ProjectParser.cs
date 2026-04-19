using System.Xml.Linq;

using VersionTool.Models;

namespace VersionTool.Services;

public static class ProjectParser
{
    /// <summary>
    /// Extracts version from .csproj/.vbproj file
    /// Looks for <Version>, <AssemblyVersion>, or <FileVersion>
    /// </summary>
    public static string ExtractVersion(string filepath, bool quiet = false)
    {
        try
        {
            var doc = XDocument.Load(filepath);
            var rootNode = doc.Root;

            if (rootNode == null)
            {
                if (!quiet)
                    Console.Error.WriteLine($"Project File '{filepath}': No root element found!");

                return "";
            }

            var ns = rootNode!.GetDefaultNamespace() ?? "";

            // Try <Version> first
            var version = rootNode.Descendants(ns + "Version").FirstOrDefault()?.Value;
            if (!string.IsNullOrEmpty(version))
                return version;

            // Try <AssemblyVersion>
            version = rootNode.Descendants(ns + "AssemblyVersion").FirstOrDefault()?.Value;
            if (!string.IsNullOrEmpty(version))
                return version;

            // Try <FileVersion>
            version = rootNode.Descendants(ns + "FileVersion").FirstOrDefault()?.Value;
            if (!string.IsNullOrEmpty(version))
                return version;

            return "";
        }
        catch (Exception ex)
        {
            if (!quiet)
                Console.Error.WriteLine($"Project File '{filepath}': Parsing failed with Exception! Message: {ex.Message}");

            return "";
        }
    }
}
