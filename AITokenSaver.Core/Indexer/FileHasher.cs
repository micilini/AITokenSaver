using System.Security.Cryptography;

namespace AITokenSaver.Core.Indexer
{
    public static class FileHasher
    {
        public static string HashFile(string filePath, int blockSize = 65536)
        {
            using var sha256 = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            var buffer = new byte[blockSize];
            int bytesRead;
            while ((bytesRead = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                sha256.TransformBlock(buffer, 0, bytesRead, null, 0);
            }
            sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            return Convert.ToHexString(sha256.Hash!).ToLowerInvariant();
        }
    }
}