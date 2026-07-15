using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;

namespace WaybackFin.Data;

/// <summary>
/// Manages the WaybackFin SQLite database lifecycle and all CRUD operations.
/// Database file: {DataPath}/waybackfin.db
/// </summary>
public static class WaybackFinDatabase
{
    private static string _connectionString = string.Empty;

    /// <summary>
    /// Creates the database file and applies the schema if not already present.
    /// Called once from <see cref="Plugin"/> constructor.
    /// </summary>
    public static void Initialize(string dataPath)
    {
        var dbPath = Path.Combine(dataPath, "waybackfin.db");
        _connectionString = $"Data Source={dbPath};";

        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            PRAGMA journal_mode=WAL;

            CREATE TABLE IF NOT EXISTS ArchiveCollections (
                CollectionId        TEXT PRIMARY KEY,
                ArchiveIdentifier   TEXT NOT NULL UNIQUE,
                TargetLibraryPath   TEXT NOT NULL,
                CollectionFolderName TEXT NOT NULL,
                ContentType         TEXT NOT NULL DEFAULT 'TV',
                CreatedAt           TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS MappedFiles (
                FileId              TEXT PRIMARY KEY,
                CollectionId        TEXT NOT NULL,
                SourceRemoteName    TEXT NOT NULL,
                DestinationPath     TEXT NOT NULL,
                RemoteUrl           TEXT NOT NULL,
                SeasonNumber        INTEGER NOT NULL DEFAULT 1,
                CreatedAt           TEXT NOT NULL,
                FOREIGN KEY (CollectionId) REFERENCES ArchiveCollections(CollectionId) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS ArchiveHistory (
                HistoryId           TEXT PRIMARY KEY,
                ArchiveIdentifier   TEXT NOT NULL,
                LastScrapedAt       TEXT NOT NULL,
                TotalDetectedFiles  INTEGER NOT NULL DEFAULT 0
            );
        ";
        cmd.ExecuteNonQuery();
    }

    private static SqliteConnection OpenConnection()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }

    /// <summary>
    /// Inserts or replaces a collection record.
    /// </summary>
    public static void UpsertCollection(string archiveIdentifier, string libraryPath, string folderName, string contentType)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO ArchiveCollections (CollectionId, ArchiveIdentifier, TargetLibraryPath, CollectionFolderName, ContentType, CreatedAt)
            VALUES ($id, $identifier, $library, $folder, $type, $created)
            ON CONFLICT(ArchiveIdentifier) DO UPDATE SET
                TargetLibraryPath    = excluded.TargetLibraryPath,
                CollectionFolderName = excluded.CollectionFolderName,
                ContentType          = excluded.ContentType;
        ";
        cmd.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
        cmd.Parameters.AddWithValue("$identifier", archiveIdentifier);
        cmd.Parameters.AddWithValue("$library", libraryPath);
        cmd.Parameters.AddWithValue("$folder", folderName);
        cmd.Parameters.AddWithValue("$type", contentType);
        cmd.Parameters.AddWithValue("$created", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Returns all tracked collections.
    /// </summary>
    public static List<Models.ArchiveCollection> GetAllCollections()
    {
        var list = new List<Models.ArchiveCollection>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT CollectionId, ArchiveIdentifier, TargetLibraryPath, CollectionFolderName, ContentType, CreatedAt FROM ArchiveCollections ORDER BY CreatedAt DESC;";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Models.ArchiveCollection
            {
                CollectionId = reader.GetString(0),
                ArchiveIdentifier = reader.GetString(1),
                TargetLibraryPath = reader.GetString(2),
                CollectionFolderName = reader.GetString(3),
                ContentType = reader.GetString(4),
                CreatedAt = reader.GetString(5)
            });
        }
        return list;
    }

    /// <summary>
    /// Returns a single collection by its Archive.org identifier, or null if not found.
    /// </summary>
    public static Models.ArchiveCollection? GetCollection(string archiveIdentifier)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT CollectionId, ArchiveIdentifier, TargetLibraryPath, CollectionFolderName, ContentType, CreatedAt FROM ArchiveCollections WHERE ArchiveIdentifier = $id LIMIT 1;";
        cmd.Parameters.AddWithValue("$id", archiveIdentifier);
        using var reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            return new Models.ArchiveCollection
            {
                CollectionId = reader.GetString(0),
                ArchiveIdentifier = reader.GetString(1),
                TargetLibraryPath = reader.GetString(2),
                CollectionFolderName = reader.GetString(3),
                ContentType = reader.GetString(4),
                CreatedAt = reader.GetString(5)
            };
        }
        return null;
    }

    /// <summary>
    /// Inserts a file mapping record. Skips if destination path already exists.
    /// </summary>
    public static void InsertFileMapping(string archiveIdentifier, string sourceRemoteName, string destinationPath, string remoteUrl, int seasonNumber)
    {
        var collection = GetCollection(archiveIdentifier)
            ?? throw new InvalidOperationException($"Collection '{archiveIdentifier}' not found in database.");

        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT OR IGNORE INTO MappedFiles (FileId, CollectionId, SourceRemoteName, DestinationPath, RemoteUrl, SeasonNumber, CreatedAt)
            VALUES ($fid, $cid, $src, $dest, $url, $season, $created);
        ";
        cmd.Parameters.AddWithValue("$fid", Guid.NewGuid().ToString());
        cmd.Parameters.AddWithValue("$cid", collection.CollectionId);
        cmd.Parameters.AddWithValue("$src", sourceRemoteName);
        cmd.Parameters.AddWithValue("$dest", destinationPath);
        cmd.Parameters.AddWithValue("$url", remoteUrl);
        cmd.Parameters.AddWithValue("$season", seasonNumber);
        cmd.Parameters.AddWithValue("$created", DateTime.UtcNow.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Returns all mapped files for a given collection identifier.
    /// </summary>
    public static List<Models.MappedFile> GetFilesForCollection(string archiveIdentifier)
    {
        var list = new List<Models.MappedFile>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT mf.FileId, mf.CollectionId, mf.SourceRemoteName, mf.DestinationPath, mf.RemoteUrl, mf.SeasonNumber, mf.CreatedAt
            FROM MappedFiles mf
            JOIN ArchiveCollections ac ON ac.CollectionId = mf.CollectionId
            WHERE ac.ArchiveIdentifier = $id;
        ";
        cmd.Parameters.AddWithValue("$id", archiveIdentifier);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Models.MappedFile
            {
                FileId = reader.GetString(0),
                CollectionId = reader.GetString(1),
                SourceRemoteName = reader.GetString(2),
                DestinationPath = reader.GetString(3),
                RemoteUrl = reader.GetString(4),
                SeasonNumber = reader.GetInt32(5),
                CreatedAt = reader.GetString(6)
            });
        }
        return list;
    }

    /// <summary>
    /// Deletes a single file mapping by destination path and removes the .strm file from disk.
    /// </summary>
    public static void DeleteFileMapping(string destinationPath)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM MappedFiles WHERE DestinationPath = $dest;";
        cmd.Parameters.AddWithValue("$dest", destinationPath);
        cmd.ExecuteNonQuery();

        if (File.Exists(destinationPath))
        {
            File.Delete(destinationPath);
        }
    }

    /// <summary>
    /// Deletes all database records for a collection and removes all associated
    /// .strm files and directories from disk.
    /// For TV: removes the entire collection folder (e.g. "My Series/Season 01/*.strm").
    /// For Movies: removes each movie's individual parent folder (e.g. "Movie Name/Movie Name.strm").
    /// </summary>
    public static void PurgeCollection(string archiveIdentifier)
    {
        var files = GetFilesForCollection(archiveIdentifier);
        var collection = GetCollection(archiveIdentifier);

        foreach (var file in files)
        {
            if (File.Exists(file.DestinationPath))
            {
                File.Delete(file.DestinationPath);
            }

            if (collection is not null &&
                collection.ContentType.Equals("Movie", StringComparison.OrdinalIgnoreCase))
            {
                var movieDir = Path.GetDirectoryName(file.DestinationPath);
                if (!string.IsNullOrEmpty(movieDir) && Directory.Exists(movieDir))
                {
                    try { Directory.Delete(movieDir, recursive: true); }
                    catch { }
                }
            }
        }

        if (collection is not null &&
            !collection.ContentType.Equals("Movie", StringComparison.OrdinalIgnoreCase))
        {
            var collectionDir = Path.Combine(collection.TargetLibraryPath, collection.CollectionFolderName);
            if (Directory.Exists(collectionDir))
            {
                try { Directory.Delete(collectionDir, recursive: true); }
                catch { }
            }
        }

        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM ArchiveCollections WHERE ArchiveIdentifier = $id;";
        cmd.Parameters.AddWithValue("$id", archiveIdentifier);
        cmd.ExecuteNonQuery();

        using var cmd2 = conn.CreateCommand();
        cmd2.CommandText = "DELETE FROM ArchiveHistory WHERE ArchiveIdentifier = $id;";
        cmd2.Parameters.AddWithValue("$id", archiveIdentifier);
        cmd2.ExecuteNonQuery();
    }

    /// <summary>
    /// Records or updates the last-scraped metadata for an archive identifier.
    /// </summary>
    public static void UpsertHistory(string archiveIdentifier, int totalDetectedFiles)
    {
        using var conn = OpenConnection();
        
        bool exists = false;
        using (var checkCmd = conn.CreateCommand())
        {
            checkCmd.CommandText = "SELECT 1 FROM ArchiveHistory WHERE ArchiveIdentifier = $id LIMIT 1;";
            checkCmd.Parameters.AddWithValue("$id", archiveIdentifier);
            using var reader = checkCmd.ExecuteReader();
            exists = reader.Read();
        }

        using var cmd = conn.CreateCommand();
        if (exists)
        {
            cmd.CommandText = @"
                UPDATE ArchiveHistory 
                SET LastScrapedAt = $scraped, TotalDetectedFiles = $total 
                WHERE ArchiveIdentifier = $id;";
        }
        else
        {
            cmd.CommandText = @"
                INSERT INTO ArchiveHistory (HistoryId, ArchiveIdentifier, LastScrapedAt, TotalDetectedFiles)
                VALUES ($hid, $id, $scraped, $total);";
            cmd.Parameters.AddWithValue("$hid", Guid.NewGuid().ToString());
        }

        cmd.Parameters.AddWithValue("$id", archiveIdentifier);
        cmd.Parameters.AddWithValue("$scraped", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$total", totalDetectedFiles);
        cmd.ExecuteNonQuery();
    }
}
