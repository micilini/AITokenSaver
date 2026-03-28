using Microsoft.Data.Sqlite;
using System.Text.Json;
using AITokenSaver.Core.Models;

namespace AITokenSaver.Core.Database
{
    public class IndexDatabase : IDisposable
    {
        private readonly SqliteConnection _conn;
        public string DbPath { get; }

        public IndexDatabase(string dbPath)
        {
            DbPath = dbPath;
            Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

            _conn = new SqliteConnection($"Data Source={dbPath}");
            _conn.Open();
            InitSchema();
        }

        private void InitSchema()
        {
            var sql = @"
                PRAGMA journal_mode = WAL;
                PRAGMA foreign_keys = ON;
                PRAGMA synchronous = NORMAL;

                CREATE TABLE IF NOT EXISTS files (
                    id          INTEGER PRIMARY KEY,
                    path        TEXT    UNIQUE NOT NULL,
                    hash        TEXT    NOT NULL,
                    language    TEXT,
                    size_bytes  INTEGER DEFAULT 0,
                    indexed_at  REAL    NOT NULL
                );

                CREATE TABLE IF NOT EXISTS symbols (
                    id          INTEGER PRIMARY KEY,
                    file_id     INTEGER NOT NULL REFERENCES files(id) ON DELETE CASCADE,
                    name        TEXT    NOT NULL,
                    kind        TEXT    NOT NULL,
                    params      TEXT,
                    return_type TEXT,
                    docstring   TEXT,
                    start_line  INTEGER,
                    end_line    INTEGER,
                    language    TEXT    NOT NULL,
                    path        TEXT    NOT NULL
                );

                CREATE INDEX IF NOT EXISTS idx_symbols_name ON symbols(name);
                CREATE INDEX IF NOT EXISTS idx_symbols_kind ON symbols(kind);
                CREATE INDEX IF NOT EXISTS idx_symbols_path_line ON symbols(path, start_line);

                CREATE VIRTUAL TABLE IF NOT EXISTS symbols_fts USING fts5(
                    name, kind, docstring, path,
                    content = 'symbols',
                    content_rowid = 'id',
                    tokenize = 'ascii'
                );

                CREATE TRIGGER IF NOT EXISTS symbols_ai AFTER INSERT ON symbols BEGIN
                    INSERT INTO symbols_fts(rowid, name, kind, docstring, path)
                    VALUES (new.id, new.name, new.kind, COALESCE(new.docstring,''), new.path);
                END;

                CREATE TRIGGER IF NOT EXISTS symbols_ad AFTER DELETE ON symbols BEGIN
                    INSERT INTO symbols_fts(symbols_fts, rowid, name, kind, docstring, path)
                    VALUES ('delete', old.id, old.name, old.kind, COALESCE(old.docstring,''), old.path);
                END;

                        CREATE TABLE IF NOT EXISTS project_map (
                    id          INTEGER PRIMARY KEY,
                    key         TEXT    UNIQUE NOT NULL,
                    value       TEXT    NOT NULL,
                    updated_at  REAL    NOT NULL
                );
            ";

            
            
            var migrations = new[]
            {
                "ALTER TABLE symbols ADD COLUMN visibility TEXT",
                "ALTER TABLE symbols ADD COLUMN container TEXT",
                "ALTER TABLE symbols ADD COLUMN namespace TEXT",
                "ALTER TABLE symbols ADD COLUMN is_test INTEGER DEFAULT 0",
                "ALTER TABLE symbols ADD COLUMN structural_weight REAL DEFAULT 0.0",
                
                @"CREATE TABLE IF NOT EXISTS project_memory (
                    id          INTEGER PRIMARY KEY,
                    key         TEXT UNIQUE NOT NULL,
                    value       TEXT NOT NULL,
                    updated_at  REAL NOT NULL
                )",
            };

            using var cmd = _conn.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();

            
            foreach (var migration in migrations)
            {
                try
                {
                    using var mCmd = _conn.CreateCommand();
                    mCmd.CommandText = migration;
                    mCmd.ExecuteNonQuery();
                }
                catch (Exception ex) when (ex.Message.Contains("duplicate column"))
                {
                    
                }
            }
        }

        public string? GetFileHash(string path)
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "SELECT hash FROM files WHERE path = @p";
            cmd.Parameters.AddWithValue("@p", path);
            return cmd.ExecuteScalar() as string;
        }

        public long UpsertFile(string path, string hash, string? language, long sizeBytes)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO files(path, hash, language, size_bytes, indexed_at)
                VALUES (@p, @h, @l, @s, @t)
                ON CONFLICT(path) DO UPDATE SET
                    hash=excluded.hash,
                    language=excluded.language,
                    size_bytes=excluded.size_bytes,
                    indexed_at=excluded.indexed_at
                RETURNING id";
            cmd.Parameters.AddWithValue("@p", path);
            cmd.Parameters.AddWithValue("@h", hash);
            cmd.Parameters.AddWithValue("@l", (object?)language ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@s", sizeBytes);
            cmd.Parameters.AddWithValue("@t", now);

            var fileId = (long)cmd.ExecuteScalar()!;

            using var delCmd = _conn.CreateCommand();
            delCmd.CommandText = "DELETE FROM symbols WHERE file_id = @fid";
            delCmd.Parameters.AddWithValue("@fid", fileId);
            delCmd.ExecuteNonQuery();

            return fileId;
        }

        public List<string> ListIndexedPaths()
        {
            var paths = new List<string>();
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "SELECT path FROM files ORDER BY path";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                paths.Add(reader.GetString(0));
            return paths;
        }

        
        
        
        
        
        
        public void InvalidateHashesForLanguages(IEnumerable<string> languages)
        {
            foreach (var lang in languages)
            {
                try
                {
                    using var cmd = _conn.CreateCommand();
                    cmd.CommandText = "UPDATE files SET hash = '' WHERE language = @l";
                    cmd.Parameters.AddWithValue("@l", lang);
                    cmd.ExecuteNonQuery();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[IndexDatabase] InvalidateHashesForLanguages failed for '{lang}': {ex.Message}");
                }
            }
        }

        public void DeleteFile(string path)
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "DELETE FROM files WHERE path = @p";
            cmd.Parameters.AddWithValue("@p", path);
            cmd.ExecuteNonQuery();
        }

        public void InsertSymbolsBatch(List<SymbolEntry> symbols)
        {
            using var transaction = _conn.BeginTransaction();
            foreach (var s in symbols)
            {
                using var cmd = _conn.CreateCommand();
                cmd.CommandText = @"
                    INSERT INTO symbols
                    (file_id, name, kind, params, return_type, docstring, start_line, end_line, language, path,
                     visibility, container, namespace, is_test, structural_weight)
                    VALUES (@fid, @n, @k, @p, @rt, @d, @sl, @el, @l, @pa,
                            @vis, @con, @ns, @ist, @sw)";
                cmd.Parameters.AddWithValue("@fid", s.FileId);
                cmd.Parameters.AddWithValue("@n", s.Name);
                cmd.Parameters.AddWithValue("@k", s.Kind);
                cmd.Parameters.AddWithValue("@p", (object?)s.Params ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@rt", (object?)s.ReturnType ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@d", (object?)s.Docstring ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@sl", s.StartLine);
                cmd.Parameters.AddWithValue("@el", s.EndLine);
                cmd.Parameters.AddWithValue("@l", s.Language);
                cmd.Parameters.AddWithValue("@pa", s.Path);
                cmd.Parameters.AddWithValue("@vis", (object?)s.Visibility ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@con", (object?)s.Container ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ns", (object?)s.Namespace ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ist", s.IsTestSymbol ? 1 : 0);
                cmd.Parameters.AddWithValue("@sw", s.StructuralWeight);
                cmd.ExecuteNonQuery();
            }
            transaction.Commit();
        }

        public List<SymbolEntry> SearchSymbolsFts(string ftsQuery, int limit = 30)
        {
            var results = new List<SymbolEntry>();
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = @"
                SELECT s.* FROM symbols s
                JOIN symbols_fts fts ON s.id = fts.rowid
                WHERE symbols_fts MATCH @q
                ORDER BY rank LIMIT @lim";
            cmd.Parameters.AddWithValue("@q", ftsQuery);
            cmd.Parameters.AddWithValue("@lim", limit);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                results.Add(ReadSymbol(reader));
            return results;
        }

        public List<SymbolEntry> GetSymbolsForFile(string path)
        {
            var results = new List<SymbolEntry>();
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM symbols WHERE path = @p ORDER BY start_line";
            cmd.Parameters.AddWithValue("@p", path);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                results.Add(ReadSymbol(reader));
            return results;
        }

        public List<SymbolEntry> GetAllSymbols(int limit = 500)
        {
            var results = new List<SymbolEntry>();
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM symbols ORDER BY path, start_line LIMIT @lim";
            cmd.Parameters.AddWithValue("@lim", limit);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                results.Add(ReadSymbol(reader));
            return results;
        }

        public List<SymbolEntry> SearchSymbolsLike(string pattern, int limit = 30)
        {
            var results = new List<SymbolEntry>();
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM symbols WHERE name LIKE @p OR docstring LIKE @p LIMIT @lim";
            cmd.Parameters.AddWithValue("@p", $"%{pattern}%");
            cmd.Parameters.AddWithValue("@lim", limit);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                results.Add(ReadSymbol(reader));
            return results;
        }

        public (int files, int symbols, Dictionary<string, int> byLanguage) GetStats()
        {
            int files = 0, symbols = 0;
            var byLanguage = new Dictionary<string, int>();

            using (var cmd = _conn.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM files";
                files = Convert.ToInt32(cmd.ExecuteScalar());
            }
            using (var cmd = _conn.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM symbols";
                symbols = Convert.ToInt32(cmd.ExecuteScalar());
            }
            using (var cmd = _conn.CreateCommand())
            {
                cmd.CommandText = "SELECT language, COUNT(*) as n FROM files WHERE language IS NOT NULL GROUP BY language ORDER BY n DESC";
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                    byLanguage[reader.GetString(0)] = reader.GetInt32(1);
            }
            return (files, symbols, byLanguage);
        }

        public Dictionary<string, string> GetAllProjectMap()
        {
            var map = new Dictionary<string, string>();
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "SELECT key, value FROM project_map";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                map[reader.GetString(0)] = reader.GetString(1);
            return map;
        }

        

        
        
        
        
        public ProjectMemory ReadMemory()
        {
            try
            {
                using var cmd = _conn.CreateCommand();
                cmd.CommandText = "SELECT value FROM project_memory WHERE key = 'memory' LIMIT 1";
                var json = cmd.ExecuteScalar() as string;

                if (string.IsNullOrEmpty(json))
                    return new ProjectMemory();

                return JsonSerializer.Deserialize<ProjectMemory>(json)
                    ?? new ProjectMemory();
            }
            catch
            {
                return new ProjectMemory();
            }
        }

        
        
        
        
        public void SaveMemory(ProjectMemory memory)
        {
            try
            {
                var json = JsonSerializer.Serialize(memory);
                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;

                using var cmd = _conn.CreateCommand();
                cmd.CommandText = @"
                    INSERT INTO project_memory (key, value, updated_at)
                    VALUES ('memory', @v, @t)
                    ON CONFLICT(key) DO UPDATE SET
                        value      = excluded.value,
                        updated_at = excluded.updated_at";
                cmd.Parameters.AddWithValue("@v", json);
                cmd.Parameters.AddWithValue("@t", now);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[IndexDatabase] SaveMemory failed: {ex.Message}");
            }
        }

        private static SymbolEntry ReadSymbol(SqliteDataReader reader)
        {
            
            static string? SafeGetString(SqliteDataReader r, string col)
            {
                try { var o = r.GetOrdinal(col); return r.IsDBNull(o) ? null : r.GetString(o); }
                catch { return null; }
            }
            static int SafeGetInt(SqliteDataReader r, string col, int def = 0)
            {
                try { var o = r.GetOrdinal(col); return r.IsDBNull(o) ? def : r.GetInt32(o); }
                catch { return def; }
            }
            static double SafeGetDouble(SqliteDataReader r, string col, double def = 0.0)
            {
                try { var o = r.GetOrdinal(col); return r.IsDBNull(o) ? def : r.GetDouble(o); }
                catch { return def; }
            }

            return new SymbolEntry
            {
                Id = reader.GetInt64(reader.GetOrdinal("id")),
                FileId = reader.GetInt64(reader.GetOrdinal("file_id")),
                Name = reader.GetString(reader.GetOrdinal("name")),
                Kind = reader.GetString(reader.GetOrdinal("kind")),
                Params = reader.IsDBNull(reader.GetOrdinal("params")) ? null : reader.GetString(reader.GetOrdinal("params")),
                ReturnType = reader.IsDBNull(reader.GetOrdinal("return_type")) ? null : reader.GetString(reader.GetOrdinal("return_type")),
                Docstring = reader.IsDBNull(reader.GetOrdinal("docstring")) ? null : reader.GetString(reader.GetOrdinal("docstring")),
                StartLine = reader.GetInt32(reader.GetOrdinal("start_line")),
                EndLine = reader.GetInt32(reader.GetOrdinal("end_line")),
                Language = reader.GetString(reader.GetOrdinal("language")),
                Path = reader.GetString(reader.GetOrdinal("path")),
                
                Visibility = SafeGetString(reader, "visibility"),
                Container = SafeGetString(reader, "container"),
                Namespace = SafeGetString(reader, "namespace"),
                IsTestSymbol = SafeGetInt(reader, "is_test") == 1,
                StructuralWeight = SafeGetDouble(reader, "structural_weight"),
            };
        }

        public void Dispose()
        {
            _conn?.Close();
            _conn?.Dispose();
        }
    }
}