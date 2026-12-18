namespace Ibc716Utility.Models;

/// <summary>
/// Communication settings stored in SQLite (maps to original `settings` table in 716v199.mdb).
/// </summary>
public sealed class CommSettings
{
    public string IpAddress { get; set; } = "192.168.1.55";
    public int RemotePort { get; set; } = 57;

    /// <summary>"S" for Serial, "T" for TCP/IP (terminal emulator mode only).</summary>
    public string CommType { get; set; } = "S";

    /// <summary>COM port number ("1" = COM1, etc.).</summary>
    public string CommPort { get; set; } = "1";

    public int BaudRate { get; set; } = 115200;

    /// <summary>Terminator byte (default 13 = 0x0D CR).</summary>
    public int Terminator { get; set; } = 13;

    /// <summary>0 = 7 Even, 1 = 7 Odd, 2 = 8 None.</summary>
    public int Parity { get; set; } = 2;

    public string ComPortName
    {
        get
        {
            if (string.IsNullOrWhiteSpace(CommPort)) return OperatingSystem.IsWindows() ? "COM1" : "";
            if (CommPort.StartsWith('/')) return CommPort;
            return CommPort.StartsWith("COM", StringComparison.OrdinalIgnoreCase)
                ? CommPort.ToUpperInvariant()
                : $"COM{CommPort}";
        }
    }

    public bool IsSerial => !string.Equals(CommType, "T", StringComparison.OrdinalIgnoreCase);

    public string ParityDescription => Parity switch
    {
        0 => "7E1",
        1 => "7O1",
        _ => "8N1"
    };
}
