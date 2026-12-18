using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using SkiaSharp;

namespace Ibc716Utility.Desktop.Controls;

public enum ControlDisplayMode
{
    Hex,
    Decimal,
    AsciiName
}

/// <summary>
/// Cross-platform Skia-rendered Avalonia terminal canvas:
/// - Tighter cell spacing (18x26px) for natural reading.
/// - Printable ASCII (0x20..0x7E) rendered in crisp monospace.
/// - Control/non-printable bytes rendered in a crisp square as:
///     * Hex: two bold diagonal hex digits (e.g. 0 / D)
///     * Decimal: decimal byte value (e.g. 13)
///     * AsciiName: official ASCII mnemonic (e.g. CR, LF, NUL, DEL)
/// - Click-drag selection with live bit/char count and Ctrl+C / Copy Selected support.
/// - Manual New Line insertion (without transmitting bytes).
/// - Export current terminal canvas to JPEG (.jpg).
/// </summary>
public sealed class DiagonalHexTerminalControl : Control
{
    public readonly record struct TerminalCell(byte Value, bool IsReceived, bool IsLineBreak = false);

    private static readonly string[] AsciiControlNames =
    [
        "NUL", "SOH", "STX", "ETX", "EOT", "ENQ", "ACK", "BEL",
        "BS",  "HT",  "LF",  "VT",  "FF",  "CR",  "SO",  "SI",
        "DLE", "DC1", "DC2", "DC3", "DC4", "NAK", "SYN", "ETB",
        "CAN", "EM",  "SUB", "ESC", "FS",  "GS",  "RS",  "US"
    ];

    private readonly List<TerminalCell> _cells = [];
    // Cached layout coordinates for each cell so mouse hit-testing & selection are exact even with New Lines
    private readonly List<(int Row, int Col)> _layout = [];

    private static readonly Typeface NormalTypeface = new("Consolas, Menlo, DejaVu Sans Mono, monospace", FontStyle.Normal, FontWeight.Regular);
    private static readonly Typeface HexTypeface = new("Consolas, Menlo, DejaVu Sans Mono, monospace", FontStyle.Normal, FontWeight.Bold);

    private const double CellWidth = 18;
    private const double CellHeight = 26;
    private const double PaddingPx = 10;

    private bool _darkMode;
    public bool DarkMode
    {
        get => _darkMode;
        set { _darkMode = value; InvalidateVisual(); }
    }

    private ControlDisplayMode _displayMode = ControlDisplayMode.Hex;
    public ControlDisplayMode DisplayMode
    {
        get => _displayMode;
        set { _displayMode = value; InvalidateVisual(); }
    }

    public int TxCount { get; private set; }
    public int RxCount { get; private set; }

    // Selection state (indices into _cells)
    private bool _isSelecting;
    private int _selAnchor = -1;
    private int _selCaret = -1;

    public bool HasSelection => _selAnchor >= 0 && _selCaret >= 0 && _cells.Count > 0;

    public int SelectedCharCount
    {
        get
        {
            if (!HasSelection) return 0;
            var (lo, hi) = GetSelectionBounds();
            int count = 0;
            for (int i = lo; i <= hi; i++)
                if (!_cells[i].IsLineBreak) count++;
            return count;
        }
    }

    /// <summary>True when all selected non-linebreak characters are binary '0' or '1' (e.g., 716 Dump Mode 0).</summary>
    public bool IsSelectionBinaryBits
    {
        get
        {
            if (!HasSelection) return false;
            var (lo, hi) = GetSelectionBounds();
            bool any = false;
            for (int i = lo; i <= hi; i++)
            {
                if (_cells[i].IsLineBreak) continue;
                any = true;
                byte b = _cells[i].Value;
                if (b != (byte)'0' && b != (byte)'1') return false;
            }
            return any;
        }
    }

    public event EventHandler<byte>? ByteTyped;
    public event EventHandler? CountsChanged;
    public event EventHandler? SelectionChanged;

    public DiagonalHexTerminalControl()
    {
        Focusable = true;
        ClipToBounds = true;
    }

    public void AppendByte(byte value, bool isReceived)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => AppendByte(value, isReceived));
            return;
        }

        _cells.Add(new TerminalCell(value, isReceived));
        if (isReceived) RxCount++; else TxCount++;
        TrimBuffer();
        CountsChanged?.Invoke(this, EventArgs.Empty);
        InvalidateMeasure();
        InvalidateVisual();
    }

    public void AppendBytes(ReadOnlySpan<byte> data, bool isReceived)
    {
        if (data.IsEmpty) return;
        if (!Dispatcher.UIThread.CheckAccess())
        {
            var copy = data.ToArray();
            Dispatcher.UIThread.Post(() => AppendBytes(copy, isReceived));
            return;
        }

        foreach (var b in data) _cells.Add(new TerminalCell(b, isReceived));
        if (isReceived) RxCount += data.Length; else TxCount += data.Length;
        TrimBuffer();
        CountsChanged?.Invoke(this, EventArgs.Empty);
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>Moves the terminal display cursor to column 0 of the next line without sending any bytes.</summary>
    public void InsertNewLine()
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(InsertNewLine);
            return;
        }

        _cells.Add(new TerminalCell(0, IsReceived: true, IsLineBreak: true));
        TrimBuffer();
        InvalidateMeasure();
        InvalidateVisual();
    }

    public void Clear()
    {
        _cells.Clear();
        _layout.Clear();
        TxCount = 0;
        RxCount = 0;
        ClearSelection();
        CountsChanged?.Invoke(this, EventArgs.Empty);
        InvalidateMeasure();
        InvalidateVisual();
    }

    public void ClearSelection()
    {
        if (_selAnchor == -1 && _selCaret == -1) return;
        _selAnchor = -1;
        _selCaret = -1;
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
    }

    public string GetSelectedText()
    {
        if (!HasSelection) return "";
        var (lo, hi) = GetSelectionBounds();
        var sb = new StringBuilder(hi - lo + 1);
        for (int i = lo; i <= hi; i++)
        {
            var c = _cells[i];
            if (c.IsLineBreak) sb.AppendLine();
            else if (IsPrintable(c.Value)) sb.Append((char)c.Value);
            else sb.Append($"<{FormatControlLabel(c.Value)}>");
        }
        return sb.ToString();
    }

    public string ExportAsHexAndAscii()
    {
        var sb = new StringBuilder(_cells.Count * 4);
        foreach (var c in _cells)
        {
            if (c.IsLineBreak) sb.AppendLine();
            else if (IsPrintable(c.Value)) sb.Append((char)c.Value);
            else sb.Append($"<{FormatControlLabel(c.Value)}>");
        }
        return sb.ToString();
    }

    /// <summary>Renders the terminal control to a high-quality JPEG stream.</summary>
    public void SaveAsJpeg(Stream outputStream, int quality = 95)
    {
        int w = Math.Max(1, (int)Math.Ceiling(Bounds.Width));
        int h = Math.Max(1, (int)Math.Ceiling(Bounds.Height));
        using var rtb = new RenderTargetBitmap(new PixelSize(w, h), new Vector(96, 96));
        rtb.Render(this);

        using var pngStream = new MemoryStream();
        rtb.Save(pngStream);
        pngStream.Position = 0;

        using var skBitmap = SKBitmap.Decode(pngStream);
        using var skImage = SKImage.FromBitmap(skBitmap);
        using var jpegData = skImage.Encode(SKEncodedImageFormat.Jpeg, quality);
        jpegData.SaveTo(outputStream);
    }

    private string FormatControlLabel(byte b) => _displayMode switch
    {
        ControlDisplayMode.Decimal => b.ToString(CultureInfo.InvariantCulture),
        ControlDisplayMode.AsciiName => b < 32 ? AsciiControlNames[b] : b == 0x7F ? "DEL" : b.ToString("X2"),
        _ => b.ToString("X2")
    };

    private (int Lo, int Hi) GetSelectionBounds()
    {
        int lo = Math.Clamp(Math.Min(_selAnchor, _selCaret), 0, _cells.Count - 1);
        int hi = Math.Clamp(Math.Max(_selAnchor, _selCaret), 0, _cells.Count - 1);
        return (lo, hi);
    }

    private void TrimBuffer()
    {
        if (_cells.Count > 32000)
        {
            int remove = _cells.Count - 28000;
            _cells.RemoveRange(0, remove);
            ClearSelection();
        }
    }

    private static bool IsPrintable(byte b) => b >= 0x20 && b <= 0x7E;

    private int ColumnsForWidth(double width)
    {
        double usable = Math.Max(CellWidth, width - PaddingPx * 2);
        return Math.Max(1, (int)(usable / CellWidth));
    }

    private (int TotalRows, int CursorRow, int CursorCol) ComputeLayout(int cols)
    {
        _layout.Clear();
        int row = 0, col = 0;
        for (int i = 0; i < _cells.Count; i++)
        {
            if (_cells[i].IsLineBreak)
            {
                _layout.Add((row, col));
                row++;
                col = 0;
            }
            else
            {
                _layout.Add((row, col));
                col++;
                if (col >= cols)
                {
                    col = 0;
                    row++;
                }
            }
        }
        return (row + 1, row, col);
    }

    private int HitTestCell(Point pt)
    {
        if (_cells.Count == 0 || _layout.Count != _cells.Count) return -1;
        int hitRow = Math.Max(0, (int)((pt.Y - PaddingPx) / CellHeight));
        int hitCol = Math.Max(0, (int)((pt.X - PaddingPx) / CellWidth));

        int best = -1;
        for (int i = 0; i < _layout.Count; i++)
        {
            var (r, c) = _layout[i];
            if (r == hitRow && c == hitCol && !_cells[i].IsLineBreak)
                return i;
            if (r < hitRow || (r == hitRow && c <= hitCol))
                best = i;
        }
        return best;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double w = double.IsInfinity(availableSize.Width) ? 800 : availableSize.Width;
        int cols = ColumnsForWidth(w);
        var (totalRows, _, _) = ComputeLayout(cols);
        double desiredH = (totalRows + 1) * CellHeight + PaddingPx * 2;
        double minH = double.IsInfinity(availableSize.Height) ? 380 : Math.Max(380, availableSize.Height);
        return new Size(w, Math.Max(minH, desiredH));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();

        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            int idx = HitTestCell(e.GetPosition(this));
            if (idx >= 0)
            {
                _isSelecting = true;
                _selAnchor = idx;
                _selCaret = idx;
                e.Pointer.Capture(this);
                SelectionChanged?.Invoke(this, EventArgs.Empty);
                InvalidateVisual();
            }
            else
            {
                ClearSelection();
            }
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_isSelecting) return;

        int idx = HitTestCell(e.GetPosition(this));
        if (idx >= 0 && idx != _selCaret)
        {
            _selCaret = idx;
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            InvalidateVisual();
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_isSelecting)
        {
            _isSelecting = false;
            e.Pointer.Capture(null);
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            InvalidateVisual();
        }
    }

    protected override async void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // Ctrl+C / Cmd+C copies highlighted selection
        if (e.Key == Key.C && (e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Meta)))
        {
            if (HasSelection)
            {
                var txt = GetSelectedText();
                var top = TopLevel.GetTopLevel(this);
                if (!string.IsNullOrEmpty(txt) && top?.Clipboard is not null)
                    await top.Clipboard.SetTextAsync(txt);
                e.Handled = true;
                return;
            }
        }

        if (e.Key == Key.Escape && HasSelection)
        {
            ClearSelection();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.F10)
        {
            e.Handled = true;
            ByteTyped?.Invoke(this, 0x00);
        }
        else if (e.Key == Key.Enter || e.Key == Key.Return)
        {
            e.Handled = true;
            ByteTyped?.Invoke(this, 0x0D);
        }
        else if (e.Key == Key.Back)
        {
            e.Handled = true;
            ByteTyped?.Invoke(this, 0x08);
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            ByteTyped?.Invoke(this, 0x1B);
        }
        else if (e.Key == Key.Tab)
        {
            e.Handled = true;
            ByteTyped?.Invoke(this, 0x09);
        }
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (string.IsNullOrEmpty(e.Text)) return;
        foreach (char ch in e.Text)
            ByteTyped?.Invoke(this, (byte)(ch & 0xFF));
        e.Handled = true;
    }

    public override void Render(DrawingContext ctx)
    {
        base.Render(ctx);

        IBrush bg = _darkMode ? new SolidColorBrush(Color.FromRgb(20, 25, 34)) : Brushes.White;
        ctx.FillRectangle(bg, new Rect(Bounds.Size));

        IBrush txBrush = _darkMode ? new SolidColorBrush(Color.FromRgb(130, 215, 255)) : Brushes.Black;
        var rxBrush = _darkMode ? new SolidColorBrush(Color.FromRgb(255, 118, 118)) : new SolidColorBrush(Color.FromRgb(210, 24, 32));
        var txPill  = _darkMode ? new SolidColorBrush(Color.FromRgb(30, 46, 66))    : new SolidColorBrush(Color.FromRgb(238, 243, 250));
        var rxPill  = _darkMode ? new SolidColorBrush(Color.FromRgb(62, 30, 36))    : new SolidColorBrush(Color.FromRgb(255, 238, 238));
        var pillPen = new Pen(_darkMode ? new SolidColorBrush(Color.FromRgb(58, 76, 102)) : new SolidColorBrush(Color.FromRgb(208, 216, 228)), 1);
        var selBrush = _darkMode ? new SolidColorBrush(Color.FromArgb(120, 37, 99, 235)) : new SolidColorBrush(Color.FromArgb(95, 59, 130, 246));

        int cols = ColumnsForWidth(Bounds.Width);
        var (_, curRow, curCol) = ComputeLayout(cols);

        int selLo = -1, selHi = -1;
        if (HasSelection) (selLo, selHi) = GetSelectionBounds();

        for (int i = 0; i < _cells.Count; i++)
        {
            var cell = _cells[i];
            if (cell.IsLineBreak) continue;

            var (row, col) = _layout[i];
            double x = PaddingPx + col * CellWidth;
            double y = PaddingPx + row * CellHeight;

            bool isSelected = i >= selLo && i <= selHi;
            if (isSelected)
                ctx.FillRectangle(selBrush, new Rect(x, y, CellWidth, CellHeight));

            var brush = cell.IsReceived ? rxBrush : txBrush;

            if (IsPrintable(cell.Value))
            {
                var ft = new FormattedText(((char)cell.Value).ToString(), CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, NormalTypeface, 16.5, brush);
                ctx.DrawText(ft, new Point(x + (CellWidth - ft.Width) / 2, y + 3));
            }
            else
            {
                var rect = new Rect(x + 1, y + 1, CellWidth - 2, CellHeight - 3);
                ctx.DrawRectangle(isSelected ? selBrush : (cell.IsReceived ? rxPill : txPill), pillPen, rect);

                if (_displayMode == ControlDisplayMode.Hex)
                {
                    string hex = cell.Value.ToString("X2");
                    var hi = new FormattedText(hex[0].ToString(), CultureInfo.InvariantCulture,
                        FlowDirection.LeftToRight, HexTypeface, 11.5, brush);
                    var lo = new FormattedText(hex[1].ToString(), CultureInfo.InvariantCulture,
                        FlowDirection.LeftToRight, HexTypeface, 11.5, brush);
                    ctx.DrawText(hi, new Point(x + 2.5, y + 1));
                    ctx.DrawText(lo, new Point(x + 9.0, y + 10.5));
                }
                else
                {
                    string lbl = FormatControlLabel(cell.Value);
                    double fontSize = lbl.Length >= 3 ? 8.0 : lbl.Length == 2 ? 10.5 : 12.0;
                    var ft = new FormattedText(lbl, CultureInfo.InvariantCulture,
                        FlowDirection.LeftToRight, HexTypeface, fontSize, brush);
                    double tx = rect.X + (rect.Width - ft.Width) / 2;
                    double ty = rect.Y + (rect.Height - ft.Height) / 2;
                    ctx.DrawText(ft, new Point(tx, ty));
                }
            }
        }

        if (IsFocused)
        {
            double cx = PaddingPx + curCol * CellWidth;
            double cy = PaddingPx + curRow * CellHeight + CellHeight - 3;
            ctx.FillRectangle(new SolidColorBrush(Color.FromRgb(37, 99, 235)), new Rect(cx + 2, cy, CellWidth - 4, 2));
        }
    }
}
