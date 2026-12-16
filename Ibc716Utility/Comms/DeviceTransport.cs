using System.IO.Ports;
using System.Net.Sockets;
using Ibc716Utility.Models;

namespace Ibc716Utility.Comms;

/// <summary>
/// Unified Serial (`System.IO.Ports.SerialPort`) and TCP/IP (`TcpClient`) transport
/// replacing VB6 `MSCOMM32.OCX` and `MSWINSCK.OCX`.
/// </summary>
public sealed class DeviceTransport : IDisposable
{
    private SerialPort? _serial;
    private TcpClient? _tcp;
    private NetworkStream? _tcpStream;
    private readonly object _sync = new();

    public bool IsOpen => (_serial?.IsOpen ?? false) || (_tcp?.Connected ?? false);
    public bool IsSerial { get; private set; }
    public string StatusMessage { get; private set; } = "Closed";

    public bool Open(CommSettings settings, out string status)
    {
        Close();
        IsSerial = settings.IsSerial;

        if (settings.IsSerial)
        {
            try
            {
                var (parity, dataBits) = settings.Parity switch
                {
                    0 => (Parity.Even, 7),
                    1 => (Parity.Odd, 7),
                    _ => (Parity.None, 8)
                };

                _serial = new SerialPort(settings.ComPortName, settings.BaudRate, parity, dataBits, StopBits.One)
                {
                    ReadTimeout = 1500,
                    WriteTimeout = 1500,
                    DtrEnable = true,
                    RtsEnable = true
                };
                _serial.Open();
                status = $"Status: comm port open ({settings.ComPortName} @ {settings.BaudRate},{settings.ParityDescription})";
                StatusMessage = status;
                return true;
            }
            catch (Exception ex)
            {
                Close();
                status = $"Status: Unable to open comm port ({settings.ComPortName}): {ex.Message}";
                StatusMessage = status;
                return false;
            }
        }
        else
        {
            try
            {
                _tcp = new TcpClient();
                var connectTask = _tcp.ConnectAsync(settings.IpAddress, settings.RemotePort);
                if (!connectTask.Wait(TimeSpan.FromSeconds(3)))
                {
                    throw new TimeoutException("Connection timed out.");
                }
                _tcpStream = _tcp.GetStream();
                _tcpStream.ReadTimeout = 1500;
                _tcpStream.WriteTimeout = 1500;
                status = $"Status: tcp/ip port connected ({settings.IpAddress}:{settings.RemotePort})";
                StatusMessage = status;
                return true;
            }
            catch (Exception ex)
            {
                Close();
                status = $"Status: unable to connect to tcp/ip port ({settings.IpAddress}:{settings.RemotePort}): {ex.Message}";
                StatusMessage = status;
                return false;
            }
        }
    }

    public void Close()
    {
        lock (_sync)
        {
            try { _serial?.Close(); } catch { }
            try { _serial?.Dispose(); } catch { }
            _serial = null;

            try { _tcpStream?.Close(); } catch { }
            try { _tcpStream?.Dispose(); } catch { }
            _tcpStream = null;

            try { _tcp?.Close(); } catch { }
            try { _tcp?.Dispose(); } catch { }
            _tcp = null;

            StatusMessage = "Closed";
        }
    }

    public void DiscardInput()
    {
        lock (_sync)
        {
            if (_serial is { IsOpen: true })
            {
                _serial.DiscardInBuffer();
            }
            else if (_tcpStream is { DataAvailable: true })
            {
                var buf = new byte[1024];
                while (_tcpStream.DataAvailable && _tcpStream.Read(buf, 0, buf.Length) > 0) { }
            }
        }
    }

    public void WriteBytes(byte[] data)
    {
        lock (_sync)
        {
            if (_serial is { IsOpen: true })
            {
                _serial.Write(data, 0, data.Length);
            }
            else if (_tcpStream is not null && _tcp is { Connected: true })
            {
                _tcpStream.Write(data, 0, data.Length);
                _tcpStream.Flush();
            }
            else
            {
                throw new InvalidOperationException("Port is not open.");
            }
        }
    }

    public void WriteByte(byte b) => WriteBytes([b]);

    /// <summary>Non-blocking read of all currently buffered bytes (for Terminal Mode polling).</summary>
    public byte[] ReadAvailable()
    {
        lock (_sync)
        {
            if (_serial is { IsOpen: true })
            {
                int avail = _serial.BytesToRead;
                if (avail <= 0) return [];
                var buf = new byte[avail];
                int read = _serial.Read(buf, 0, avail);
                return read == avail ? buf : buf[..read];
            }
            if (_tcpStream is { DataAvailable: true })
            {
                var buf = new byte[4096];
                int read = _tcpStream.Read(buf, 0, buf.Length);
                return read > 0 ? buf[..read] : [];
            }
            return [];
        }
    }

    /// <summary>Reads bytes until `terminator` (default 0x0D CR) or timeout.</summary>
    public string ReadUntilTerminator(byte terminator = 0x0D, int timeoutMs = 2000, CancellationToken ct = default)
    {
        var bytes = new List<byte>(64);
        var deadline = Environment.TickCount64 + timeoutMs;

        while (Environment.TickCount64 < deadline && !ct.IsCancellationRequested)
        {
            var chunk = ReadAvailable();
            if (chunk.Length > 0)
            {
                foreach (var b in chunk)
                {
                    if (b == terminator)
                        return System.Text.Encoding.Latin1.GetString(bytes.ToArray());
                    bytes.Add(b);
                }
            }
            else
            {
                Thread.Sleep(15);
            }
        }
        return System.Text.Encoding.Latin1.GetString(bytes.ToArray());
    }

    /// <summary>Reads exactly `count` raw bytes or returns what arrived before timeout.</summary>
    public byte[] ReadExact(int count, int timeoutMs = 5000, CancellationToken ct = default)
    {
        var result = new List<byte>(count);
        var deadline = Environment.TickCount64 + timeoutMs;
        while (result.Count < count && Environment.TickCount64 < deadline && !ct.IsCancellationRequested)
        {
            var chunk = ReadAvailable();
            if (chunk.Length > 0)
            {
                foreach (var b in chunk)
                {
                    result.Add(b);
                    if (result.Count >= count) break;
                }
            }
            else
            {
                Thread.Sleep(15);
            }
        }
        return result.ToArray();
    }

    public void Dispose() => Close();
}
