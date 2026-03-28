using System.IO.Compression;
using System.Text.Json;

namespace AITokenSaver.Core.Packs
{
    
    
    
    
    
    
    
    
    
    
    
    
    
    public class PackManager
    {
        private readonly string _packsRoot;
        private readonly string _stateFilePath;

        private HashSet<string> _disabledPackIds = new(StringComparer.OrdinalIgnoreCase);

        public PackManager(string? packsRootOverride = null)
        {
            _packsRoot = packsRootOverride
                ?? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "AITokenSaver", "packs");

            _stateFilePath = Path.Combine(_packsRoot, "packs-state.json");

            Directory.CreateDirectory(_packsRoot);
            LoadState();
        }

        

        
        
        
        
        public (bool Success, string Message, string PackId) ImportPack(string atspacPath)
        {
            
            var validation = PackValidator.Validate(atspacPath);
            if (!validation.IsValid)
                return (false, validation.Summary, "");

            
            string packId;
            try
            {
                using var zip = ZipFile.OpenRead(atspacPath);
                
                var manifestEntry = zip.GetEntry("manifest.json")
                    ?? zip.Entries.FirstOrDefault(e =>
                        e.FullName.Replace('\\', '/').EndsWith("/manifest.json",
                            StringComparison.OrdinalIgnoreCase))!;
                using var stream = manifestEntry.Open();
                using var reader = new StreamReader(stream);
                var manifest = JsonSerializer.Deserialize<PackManifest>(
                    reader.ReadToEnd(),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
                packId = manifest.Id.Trim();
            }
            catch (Exception ex)
            {
                return (false, $"Could not read manifest after validation: {ex.Message}", "");
            }

            
            var targetFolder = Path.Combine(_packsRoot, packId);

            if (Directory.Exists(targetFolder))
                Directory.Delete(targetFolder, recursive: true);

            Directory.CreateDirectory(targetFolder);

            try
            {
                
                
                var tempFolder = targetFolder + "_tmp";
                if (Directory.Exists(tempFolder)) Directory.Delete(tempFolder, recursive: true);

                ZipFile.ExtractToDirectory(atspacPath, tempFolder);

                
                var topDirs = Directory.GetDirectories(tempFolder);
                var topFiles = Directory.GetFiles(tempFolder);

                bool hasRootSubfolder = topFiles.Length == 0 && topDirs.Length == 1;
                var sourceFolder = hasRootSubfolder ? topDirs[0] : tempFolder;

                
                foreach (var file in Directory.GetFiles(sourceFolder, "*", SearchOption.AllDirectories))
                {
                    var relative = Path.GetRelativePath(sourceFolder, file);
                    var dest = Path.Combine(targetFolder, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    File.Copy(file, dest, overwrite: true);
                }

                Directory.Delete(tempFolder, recursive: true);
            }
            catch (Exception ex)
            {
                Directory.Delete(targetFolder, recursive: true);
                return (false, $"Extraction failed: {ex.Message}", "");
            }

            
            var loaded = PackLoader.Load(targetFolder);
            if (loaded == null)
            {
                Directory.Delete(targetFolder, recursive: true);
                return (false,
                    "Pack passed validation but could not be loaded after extraction. " +
                    "Please report this issue.", "");
            }

            SaveState();

            
            var msg = $"Pack '{loaded.Name}' v{loaded.Version} imported successfully.";
            if (validation.Warnings.Count > 0)
                msg += $"\n\n{validation.Warnings.Count} warning(s):\n" +
                       string.Join("\n", validation.Warnings.Select(w => $"• {w}"));

            return (true, msg, packId);
        }

        

        public List<(PackDefinition Pack, bool IsEnabled)> ListPacks()
        {
            var result = new List<(PackDefinition, bool)>();
            if (!Directory.Exists(_packsRoot)) return result;

            foreach (var folder in Directory.GetDirectories(_packsRoot))
            {
                var pack = PackLoader.Load(folder);
                if (pack == null) continue;
                var enabled = !_disabledPackIds.Contains(pack.Id);
                pack.IsEnabled = enabled;
                result.Add((pack, enabled));
            }

            return result;
        }

        

        public void EnablePack(string packId)
        {
            _disabledPackIds.Remove(packId);
            SaveState();
        }

        public void DisablePack(string packId)
        {
            _disabledPackIds.Add(packId);
            SaveState();
        }

        
        
        
        
        public List<string> GetAffectedLanguages(string packId)
        {
            var folder = Path.Combine(_packsRoot, packId);
            var pack = PackLoader.Load(folder);
            return pack?.Languages ?? new List<string>();
        }

        

        public (bool Success, string Message) RemovePack(string packId)
        {
            var folder = Path.Combine(_packsRoot, packId);
            if (!Directory.Exists(folder))
                return (false, "Pack not found.");

            try
            {
                Directory.Delete(folder, recursive: true);
                _disabledPackIds.Remove(packId);
                SaveState();
                return (true, $"Pack '{packId}' removed.");
            }
            catch (Exception ex)
            {
                return (false, $"Could not remove pack: {ex.Message}");
            }
        }

        

        public List<PackDefinition> LoadActivePacks()
        {
            var result = new List<PackDefinition>();
            if (!Directory.Exists(_packsRoot)) return result;

            foreach (var folder in Directory.GetDirectories(_packsRoot))
            {
                var pack = PackLoader.Load(folder);
                if (pack == null) continue;
                if (_disabledPackIds.Contains(pack.Id)) continue;
                pack.IsEnabled = true;
                result.Add(pack);
            }

            return result;
        }

        

        private void LoadState()
        {
            try
            {
                if (!File.Exists(_stateFilePath)) return;
                var ids = JsonSerializer.Deserialize<List<string>>(
                    File.ReadAllText(_stateFilePath));
                if (ids != null)
                    _disabledPackIds = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[PackManager] LoadState failed: {ex.Message}");
            }
        }

        private void SaveState()
        {
            try
            {
                File.WriteAllText(_stateFilePath,
                    JsonSerializer.Serialize(_disabledPackIds.ToList()));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[PackManager] SaveState failed: {ex.Message}");
            }
        }
    }
}