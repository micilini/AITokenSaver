using AITokenSaver.App.Models;
using SQLite;
using System.IO;
using System.Security.Cryptography;
using System.Windows;

namespace AITokenSaver.App.Services
{
    public class StartupAppConfiguration
    {
        private string _keyFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AITokenSaver",
            "dt-app.ats"
        );

        private string _dbFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AITokenSaver",
            ((App)Application.Current).DatabaseFileName
        );

        public bool CheckAndCreateDatabase()
        {
            
            var legacyDbPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AITokenSaver",
                "ats-data.dll");

            if (File.Exists(legacyDbPath) && !File.Exists(_dbFilePath))
            {
                try { File.Move(legacyDbPath, _dbFilePath); }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[StartupAppConfiguration] Could not migrate legacy db file: {ex.Message}");
                }
            }

            if (!File.Exists(_keyFilePath))
            {
                
                var rawKey = new byte[32];
                RandomNumberGenerator.Fill(rawKey);

                
                var protectedKey = ProtectedData.Protect(
                    rawKey,
                    null,
                    DataProtectionScope.CurrentUser);

                File.WriteAllBytes(_keyFilePath, protectedKey);
            }

            if (!File.Exists(_dbFilePath))
            {
                ((App)Application.Current).KeyDatabase = GetEncryptionKey();
                StartDBSingleton();
                CreateDatabaseAndTables();
                InsertDefaultSettings();
                return false;
            }

            ((App)Application.Current).KeyDatabase = GetEncryptionKey();
            StartDBSingleton();
            return true;
        }

        private void CreateDatabaseAndTables()
        {
            var encryptionKey = GetEncryptionKey();
            var connectionString = new SQLiteConnectionString(_dbFilePath, true, encryptionKey);

            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.CreateTable<AppVersionModel>();
                connection.Insert(new AppVersionModel());

                connection.CreateTable<SettingsModel>();
                connection.CreateTable<ProjectModel>();
                connection.CreateTable<QueryHistoryModel>();
                connection.CreateTable<SymbolModel>();
            }
        }

        private void InsertDefaultSettings()
        {
            var settings = new SettingsModel();
            DatabaseHelper.Insert(settings);
        }

        private string GetEncryptionKey()
        {
            if (!File.Exists(_keyFilePath))
            {
                MessageBox.Show("Encryption key file not found. The application will close.",
                    "AITokenSaver - Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Application.Current.Shutdown();
                return string.Empty;
            }

            
            var protectedKey = File.ReadAllBytes(_keyFilePath);
            var rawKey = ProtectedData.Unprotect(
                protectedKey,
                null,
                DataProtectionScope.CurrentUser);

            
            return Convert.ToHexString(rawKey).ToLowerInvariant();
        }

        private void StartDBSingleton()
        {
            ((App)Application.Current).DBConnection = DatabaseConnectionManager.GetConnection();
        }
    }
}