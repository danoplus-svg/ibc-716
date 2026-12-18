using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Text;

namespace Ibc716Utility.Controls;

/// <summary>
/// Custom double-buffered terminal canvas replicating the original VB6 `termmode` display:
/// - Printable ASCII (0x20..0x7D) rendered in monospace Consolas / Courier New.
/// - Control &amp; non-printable bytes (0x00..0x1F, 0x7E..0xFF) rendered as TWO SMALL DIAGONAL
///   HEXADECIMAL CHARACTERS (high nibble upper-left, low nibble lower-right in a crisp cell).
/// - Supports Classic Light (Black TX / Red RX) and Modern Dark (Cyan TX / Coral-Red RX) themes.
/// - F10 sends a NULL byte (0x00).
/// </summary>
public sealed class DiagonalHexTerminalControl : UserControl
{
    public readonly record struct TerminalCell(byte Value, bool IsReceived);

    private readonly List<TerminalCell> _cells = [];
    private readonly VScrollBar _vScroll;
    private readonly Font _normalFont = new("Consolas", 13.5f, FontStyle.Regular, GraphicsUnit.Point);
    private readonly Font _hexFont = new("Consolas", 9.5f, FontStyle.Bold, GraphicsUnit.Point);

    private const int CellWidth = 22;
    private const int CellHeight = 28;
    private const int PaddingPx = 10;

    private bool _darkMode;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool DarkMode
    {
        get => _darkMode;
        set
        {
            _darkMode = value;
            BackColor = value ? Color.FromArgb(20, 25, 34) : Color.White;
            Invalidate();
        }
    }

    public int TxCount { get; private set; }
    public int RxCount { get; private set; }

    public event EventHandler<byte>? ByteTyped;
    public event EventHandler? CountsChanged;

    public DiagonalHexTerminalControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint
                 | ControlStyles.UserPaint
                 | ControlStyles.OptimizedDoubleBuffer
                 | ControlStyles.ResizeRedraw
                 | ControlStyles.Selectable, true);

        BackColor = Color.White;
        BorderStyle = BorderStyle.FixedSingle;
        TabStop = true;

        _vScroll = new VScrollBar
        {
            Dock = DockStyle.Right,
            Visible = false
        };
        _vScroll.Scroll += (_, _) => Invalidate();
        Controls.Add(_vScroll);
    }

    public void AppendByte(byte value, bool isReceived)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => AppendByte(value, isReceived));
            return;
        }

        _cells.Add(new TerminalCell(value, isReceived));
        if (isReceived) RxCount++; else TxCount++;

        if (_cells.Count > 32000)
            _cells.RemoveRange(0, 4000);

        UpdateScrollBar(scrollToBottom: true);
        CountsChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    public void AppendBytes(ReadOnlySpan<byte> data, bool isReceived)
    {
        if (data.IsEmpty) return;
        if (InvokeRequired)
        {
            var copy = data.ToArray();
            BeginInvoke(() => AppendBytes(copy, isReceived));
            return;
        }

        foreach (var b in data)
            _cells.Add(new TerminalCell(b, isReceived));

        if (isReceived) RxCount += data.Length; else TxCount += data.Length;

        if (_cells.Count > 32000)
            _cells.RemoveRange(0, _cells.Count - 28000);

        UpdateScrollBar(scrollToBottom: true);
        CountsChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    public void Clear()
    {
        _cells.Clear();
        TxCount = 0;
        RxCount = 0;
        UpdateScrollBar(scrollToBottom: true);
        CountsChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    public string ExportAsHexAndAscii()
    {
        var sb = new StringBuilder(_cells.Count * 4);
        foreach (var c in _cells)
        {
            if (IsPrintable(c.Value)) sb.Append((char)c.Value);
            else sb.Append($"<{c.Value:X2}>");
        }
        return sb.ToString();
    }

    private static bool IsPrintable(byte b) => b >= 0x20 && b <= 0x7D;

    private int ColumnsPerRow
    {
        get
        {
            int usableWidth = ClientSize.Width - (_vScroll.Visible ? _vScroll.Width : 0) - PaddingPx * 2;
            return Math.Max(1, usableWidth / CellWidth);
        }
    }

    private int VisibleRows => Math.Max(1, (ClientSize.Height - PaddingPx * 2) / CellHeight);
    private int TotalRows => _cells.Count == 0 ? 1 : (_cells.Count + ColumnsPerRow - 1) / ColumnsPerRow;

    private void UpdateScrollBar(bool scrollToBottom)
    {
        int total = TotalRows;
        int visible = VisibleRows;
        if (total > visible)
        {
            _vScroll.Visible = true;
            _vScroll.Minimum = 0;
            _vScroll.LargeChange = visible;
            _vScroll.SmallChange = 1;
            _vScroll.Maximum = total - 1;
            if (scrollToBottom)
                _vScroll.Value = Math.Max(0, total - visible);
        }
        else
        {
            _vScroll.Visible = false;
            _vScroll.Value = 0;
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateScrollBar(scrollToBottom: false);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_vScroll.Visible) return;
        int deltaRows = -Math.Sign(e.Delta) * 3;
        _vScroll.Value = Math.Clamp(_vScroll.Value + deltaRows, 0, Math.Max(0, TotalRows - VisibleRows));
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) => true;

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.F10)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            ByteTyped?.Invoke(this, 0x00);
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        e.Handled = true;
        ByteTyped?.Invoke(this, (byte)(e.KeyChar & 0xFF));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        int cols = ColumnsPerRow;
        int firstRow = _vScroll.Visible ? _vScroll.Value : 0;
        int visibleRows = VisibleRows + 1;

        var txColor = _darkMode ? Color.FromArgb(130, 215, 255) : Color.Black;
        var rxColor = _darkMode ? Color.FromArgb(255, 118, 118) : Color.FromArgb(210, 24, 32);
        var txPill  = _darkMode ? Color.FromArgb(30, 46, 66)    : Color.FromArgb(238, 243, 250);
        var rxPill  = _darkMode ? Color.FromArgb(62, 30, 36)    : Color.FromArgb(255, 238, 238);
        var pillBdr = _darkMode ? Color.FromArgb(55, 72, 96)    : Color.FromArgb(212, 220, 232);

        using var txBrush = new SolidBrush(txColor);
        using var rxBrush = new SolidBrush(rxColor);
        using var txBg = new SolidBrush(txPill);
        using var rxBg = new SolidBrush(rxPill);
        using var bdrPen = new Pen(pillBdr, 1f);

        int startIndex = firstRow * cols;
        int endIndex = Math.Min(_cells.Count, (firstRow + visibleRows) * cols);

        for (int i = startIndex; i < endIndex; i++)
        {
            int rel = i - startIndex;
            int row = rel / cols;
            int col = rel % cols;
            int x = PaddingPx + col * CellWidth;
            int y = PaddingPx + row * CellHeight;

            var cell = _cells[i];
            var brush = cell.IsReceived ? rxBrush : txBrush;

            if (IsPrintable(cell.Value))
            {
                g.DrawString(((char)cell.Value).ToString(), _normalFont, brush, x + 2, y + 3);
            }
            else
            {
                // Crisp diagonal over-and-under two-character hex pill (high nibble upper-left, low nibble lower-right)
                var pillRect = new Rectangle(x + 1, y + 1, CellWidth - 2, CellHeight - 3);
                g.FillRectangle(cell.IsReceived ? rxBg : txBg, pillRect);
                g.DrawRectangle(bdrPen, pillRect);

                string hex = cell.Value.ToString("X2");
                g.DrawString(hex[0].ToString(), _hexFont, brush, x + 3, y + 2, StringFormat.GenericTypographic);
                g.DrawString(hex[1].ToString(), _hexFont, brush, x + 11, y + 12, StringFormat.GenericTypographic);
            }
        }

        if (Focused)
        {
            int curRow = (_cells.Count / cols) - firstRow;
            int curCol = _cells.Count % cols;
            if (curRow >= 0 && curRow < visibleRows)
            {
                int cx = PaddingPx + curCol * CellWidth;
                int cy = PaddingPx + curRow * CellHeight + CellHeight - 3;
                g.FillRectangle(Brushes.DodgerBlue, cx + 2, cy, CellWidth - 4, 2);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _normalFont.Dispose();
            _hexFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
