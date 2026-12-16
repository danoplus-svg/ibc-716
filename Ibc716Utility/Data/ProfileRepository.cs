using System.Text.Json;
using Ibc716Utility.Models;
using Microsoft.Data.Sqlite;

namespace Ibc716Utility.Data;

/// <summary>
/// Lightweight SQLite repository replacing DAO 3.6 / Jet 4.0 (`716v199.mdb`).
/// Stores `settings` and `profiles` in a single self-contained SQLite file.
/// </summary>
public sealed class ProfileRepository
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string DatabasePath { get; }

    public ProfileRepository(string? databasePath = null)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "IBC", "716Utility");
            Directory.CreateDirectory(dir);
            DatabasePath = Path.Combine(dir, "ibc716.db");
        }
        else
        {
            var dir = Path.GetDirectoryName(databasePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            DatabasePath = databasePath;
        }

        EnsureSchema();
    }

    private SqliteConnection OpenConnection()
    {
        var conn = new SqliteConnection($"Data Source={DatabasePath}");
        conn.Open();
        return conn;
    }

    private void EnsureSchema()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS settings (
                id INTEGER PRIMARY KEY CHECK (id = 1),
                ipaddress TEXT NOT NULL,
                remoteportaddress INTEGER NOT NULL,
                commtype TEXT NOT NULL,
                commport TEXT NOT NULL,
                baudrate INTEGER NOT NULL,
                terminator INTEGER NOT NULL,
                parity INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS profiles (
                profilename TEXT PRIMARY KEY COLLATE NOCASE,
                updated_utc TEXT NOT NULL,
                payload_json TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();

        // Seed default settings if empty
        using var checkSettings = conn.CreateCommand();
        checkSettings.CommandText = "SELECT COUNT(*) FROM settings;";
        if (Convert.ToInt32(checkSettings.ExecuteScalar()) == 0)
        {
            SaveSettings(new CommSettings());
        }

        // Seed default profile if empty
        using var checkProfiles = conn.CreateCommand();
        checkProfiles.CommandText = "SELECT COUNT(*) FROM profiles;";
        if (Convert.ToInt32(checkProfiles.ExecuteScalar()) == 0)
        {
            SaveProfile(DeviceProfile.CreateDefault());
        }
    }

    public CommSettings LoadSettings()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT ipaddress, remoteportaddress, commtype, commport, baudrate, terminator, parity
            FROM settings WHERE id = 1;
            """;
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return new CommSettings();

        return new CommSettings
        {
            IpAddress = r.GetString(0),
            RemotePort = r.GetInt32(1),
            CommType = r.GetString(2),
            CommPort = r.GetString(3),
            BaudRate = r.GetInt32(4),
            Terminator = r.GetInt32(5),
            Parity = r.GetInt32(6)
        };
    }

    public void SaveSettings(CommSettings s)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO settings (id, ipaddress, remoteportaddress, commtype, commport, baudrate, terminator, parity)
            VALUES (1, $ip, $port, $type, $com, $baud, $term, $par)
            ON CONFLICT(id) DO UPDATE SET
                ipaddress = excluded.ipaddress,
                remoteportaddress = excluded.remoteportaddress,
                commtype = excluded.commtype,
                commport = excluded.commport,
                baudrate = excluded.baudrate,
                terminator = excluded.terminator,
                parity = excluded.parity;
            """;
        cmd.Parameters.AddWithValue("$ip", s.IpAddress);
        cmd.Parameters.AddWithValue("$port", s.RemotePort);
        cmd.Parameters.AddWithValue("$type", s.CommType);
        cmd.Parameters.AddWithValue("$com", s.CommPort);
        cmd.Parameters.AddWithValue("$baud", s.BaudRate);
        cmd.Parameters.AddWithValue("$term", s.Terminator);
        cmd.Parameters.AddWithValue("$par", s.Parity);
        cmd.ExecuteNonQuery();
    }

    public List<string> ListProfileNames()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT profilename FROM profiles ORDER BY profilename COLLATE NOCASE;";
        using var r = cmd.ExecuteReader();
        var list = new List<string>();
        while (r.Read()) list.Add(r.GetString(0));
        return list;
    }

    public bool ProfileExists(string name)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM profiles WHERE profilename = $name;";
        cmd.Parameters.AddWithValue("$name", name.Trim());
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public DeviceProfile LoadProfile(string name)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT payload_json FROM profiles WHERE profilename = $name;";
        cmd.Parameters.AddWithValue("$name", name.Trim());
        var json = cmd.ExecuteScalar() as string;
        if (string.IsNullOrWhiteSpace(json))
            return DeviceProfile.CreateDefault();

        var profile = JsonSerializer.Deserialize<DeviceProfile>(json, JsonOpts)
                      ?? DeviceProfile.CreateDefault();
        profile.ProfileName = name.Trim();
        return profile;
    }

    public void SaveProfile(DeviceProfile profile)
    {
        var name = string.IsNullOrWhiteSpace(profile.ProfileName) ? "default" : profile.ProfileName.Trim();
        profile.ProfileName = name;
        var json = JsonSerializer.Serialize(profile, JsonOpts);

        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO profiles (profilename, updated_utc, payload_json)
            VALUES ($name, $ts, $json)
            ON CONFLICT(profilename) DO UPDATE SET
                updated_utc = excluded.updated_utc,
                payload_json = excluded.payload_json;
            """;
        cmd.Parameters.AddWithValue("$name", name);
        cmd.Parameters.AddWithValue("$ts", DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("$json", json);
        cmd.ExecuteNonQuery();
    }

    public bool DeleteProfile(string name)
    {
        if (string.Equals(name.Trim(), "default", StringComparison.OrdinalIgnoreCase))
            return false; // Matches original VB6 protection of "Default" profile

        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM profiles WHERE profilename = $name;";
        cmd.Parameters.AddWithValue("$name", name.Trim());
        return cmd.ExecuteNonQuery() > 0;
    }
}
