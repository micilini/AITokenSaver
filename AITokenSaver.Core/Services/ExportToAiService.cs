using AITokenSaver.Core.Models;
using System.IO.Compression;
using System.Text.Json;

namespace AITokenSaver.Core.Services
{
    public class ExportResult
    {
        public bool Success { get; set; }
        public string OutputPath { get; set; } = "";
        public int FilesExported { get; set; }
        public int FilesSkipped { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public static class ExportToAiService
    {
        public static ExportResult Export(ExportOptions options)
        {
            var tempDir = Path.Combine(
                Path.GetTempPath(),
                $"AITokenSaver_Export_{Guid.NewGuid():N}");

            try
            {
                Directory.CreateDirectory(tempDir);

                
                File.WriteAllText(
                    Path.Combine(tempDir, "context.md"),
                    options.ContextMarkdown);

                
                int filesExported = 0;
                int filesSkipped = 0;
                var filesIncluded = new List<string>();

                foreach (var relativePath in options.PathsIncluded)
                {
                    var absolutePath = Path.GetFullPath(
                        Path.Combine(options.ProjectRootPath, relativePath));

                    if (!File.Exists(absolutePath))
                    {
                        filesSkipped++;
                        continue;
                    }

                    string destRelative;
                    string destAbsolute;

                    if (options.PreserveStructure)
                    {
                        
                        destRelative = relativePath
                            .Replace('/', Path.DirectorySeparatorChar)
                            .Replace('\\', Path.DirectorySeparatorChar)
                            .TrimStart(Path.DirectorySeparatorChar);
                        destAbsolute = Path.Combine(tempDir, destRelative);
                        Directory.CreateDirectory(
                            Path.GetDirectoryName(destAbsolute)!);
                    }
                    else
                    {
                        
                        var flatName = relativePath
                            .Replace('/', '_')
                            .Replace('\\', '_')
                            .TrimStart('_');
                        destRelative = flatName;
                        destAbsolute = Path.Combine(tempDir, flatName);
                    }

                    File.Copy(absolutePath, destAbsolute, overwrite: true);
                    filesIncluded.Add(destRelative);
                    filesExported++;
                }

                
                var manifest = new ExportManifest
                {
                    ProjectName = options.ProjectName,
                    Query = options.Query,
                    Mode = options.Mode,
                    TokenBudget = options.TokenBudget,
                    TokensUsed = options.TokensUsed,
                    FilesIncluded = filesIncluded,
                    StructureMode = options.PreserveStructure ? "preserved" : "flat",
                };

                var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(
                    Path.Combine(tempDir, "manifest.json"),
                    JsonSerializer.Serialize(manifest, jsonOptions));

                
                string outputPath;

                if (options.ExportAsZip)
                {
                    outputPath = options.DestinationPath;
                    var dir = Path.GetDirectoryName(outputPath);
                    if (!string.IsNullOrEmpty(dir))
                        Directory.CreateDirectory(dir);

                    if (File.Exists(outputPath))
                        File.Delete(outputPath);

                    ZipFile.CreateFromDirectory(tempDir, outputPath);
                }
                else
                {
                    var folderName = $"AITokenSaver_Export_{DateTime.Now:yyyyMMdd-HHmmss}";
                    outputPath = Path.Combine(options.DestinationPath, folderName);
                    Directory.CreateDirectory(outputPath);

                    CopyDirectory(tempDir, outputPath);
                }

                return new ExportResult
                {
                    Success = true,
                    OutputPath = outputPath,
                    FilesExported = filesExported,
                    FilesSkipped = filesSkipped,
                };
            }
            catch (Exception ex)
            {
                return new ExportResult
                {
                    Success = false,
                    ErrorMessage = ex.Message,
                };
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static void CopyDirectory(string source, string dest)
        {
            Directory.CreateDirectory(dest);
            foreach (var file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(dest, Path.GetFileName(file)), true);
            foreach (var dir in Directory.GetDirectories(source))
                CopyDirectory(dir, Path.Combine(dest, Path.GetFileName(dir)));
        }
    }
}