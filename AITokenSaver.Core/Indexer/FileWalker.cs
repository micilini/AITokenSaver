namespace AITokenSaver.Core.Indexer
{
    public static class FileWalker
    {
        public static IEnumerable<string> Walk(
            string rootPath,
            HashSet<string> extensions,
            HashSet<string> ignoreDirs,
            int maxSizeKb = 512)
        {
            var maxBytes = maxSizeKb * 1024L;
            var results = new List<string>();
            WalkRecursive(new DirectoryInfo(rootPath), extensions, ignoreDirs, maxBytes, results);
            return results;
        }

        private static void WalkRecursive(
            DirectoryInfo directory,
            HashSet<string> extensions,
            HashSet<string> ignoreDirs,
            long maxBytes,
            List<string> results)
        {
            FileSystemInfo[] entries;
            try
            {
                entries = directory.GetFileSystemInfos();
            }
            catch (UnauthorizedAccessException) { return; }
            catch (DirectoryNotFoundException) { return; }

            foreach (var entry in entries)
            {
                if (entry.Name.StartsWith('.'))
                    continue;

                if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    continue;

                if (entry is DirectoryInfo subDir)
                {
                    if (!ignoreDirs.Contains(subDir.Name))
                        WalkRecursive(subDir, extensions, ignoreDirs, maxBytes, results);
                }
                else if (entry is FileInfo fileInfo)
                {
                    if (extensions.Contains(fileInfo.Extension.ToLowerInvariant()))
                    {
                        try
                        {
                            if (fileInfo.Length <= maxBytes)
                                results.Add(fileInfo.FullName);
                        }
                        catch (IOException) { }
                    }
                }
            }
        }
    }
}