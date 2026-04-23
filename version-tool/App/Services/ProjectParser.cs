using System.Xml.Linq;
using System.IO;

using VersionTool.Models;

namespace VersionTool.Services;

public static class ProjectParser
{
    /// <summary>
    /// Extracts version from .csproj/.vbproj file
    /// Looks for <Version>, <AssemblyVersion>, or <FileVersion>
    /// </summary>
    public static ProjectVersion? Parse(string solutionDirectory, string filepath, bool quiet = false)
    {
        try
        {
            var doc = XDocument.Load(filepath);
            var rootNode = doc.Root;

            if (rootNode == null)
            {
                if (!quiet)
                    Console.Error.WriteLine($"Project File '{filepath}': No root element found!");

                return null;
            }

            var relativePath = Path.GetRelativePath(solutionDirectory, filepath);
            var version = new ProjectVersion
            {
                Name = "",
                File = relativePath,
                Version = "", // About to be filled now
                Commit = "" // This will be filled later in the process
            };

            var ns = rootNode!.GetDefaultNamespace() ?? "";

            // Get Name from <RootNamespace>
            var nameNode = rootNode.Descendants(ns + "RootNamespace").FirstOrDefault();

            if (nameNode != null)
            {
                version.Name = nameNode.Value;
            }

            if (string.IsNullOrEmpty(version.Name))
            {
                // Try <AssemblyName>
                nameNode = rootNode.Descendants(ns + "AssemblyName").FirstOrDefault();

                if (nameNode != null)
                {
                    version.Name = nameNode.Value;
                }
            }

            if (string.IsNullOrEmpty(version.Name))
            {
                // Try <PackageId>
                nameNode = rootNode.Descendants(ns + "PackageId").FirstOrDefault();

                if (nameNode != null)
                {
                    version.Name = nameNode.Value;
                }
            }

            if (string.IsNullOrEmpty(version.Name))
            {
                // Use filename without extension as fallback
                version.Name = Path.GetFileNameWithoutExtension(filepath);
            }


            // Try <Version> first
            var versionNode = rootNode.Descendants(ns + "Version").FirstOrDefault();

            if (versionNode != null)
            {
                version.Version = versionNode.Value;
            }

            if (string.IsNullOrEmpty(version.Version))
            {
                // Try <AssemblyVersion>
                versionNode = rootNode.Descendants(ns + "AssemblyVersion").FirstOrDefault();

                if (versionNode != null)
                {
                    version.Version = versionNode.Value;
                }
            }

            if (string.IsNullOrEmpty(version.Version))
            {
                // Try <FileVersion>
                versionNode = rootNode.Descendants(ns + "FileVersion").FirstOrDefault();

                if (versionNode != null)
                {
                    version.Version = versionNode.Value;
                }
            }

            return version;
        }
        catch (Exception ex)
        {
            if (!quiet)
                Console.Error.WriteLine($"Project File '{filepath}': Parsing failed with Exception! Message: {ex.Message}");

            return null;
        }
    }
}
