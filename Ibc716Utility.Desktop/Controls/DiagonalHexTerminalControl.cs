using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;

namespace Ibc716Utility.Desktop.Controls;

/// <summary>
/// Cross-platform Skia-rendered Avalonia terminal canvas replicating the VB6 `termmode` display:
/// - Printable ASCII (0x20..0x7D) rendered in crisp monospace.
/// - Control &amp; non-printable bytes (0x00..0x1F, 0x7E..0xFF) rendered as TWO BOLD DIAGONAL
///   HEXADECIMAL CHARACTERS (9.5pt high nibble upper-left, low nibble lower-right) inside a crisp square cell.
/// - Light mode (Black TX / Red RX) &amp; Dark mode (Cyan TX / Coral-Red RX).
/// - F10 sends NULL (0x00).
/// </summary>
public sealed class DiagonalHexTerminalControl : Control
{
    public readonly record struct TerminalCell(byte Value, bool IsReceived);

    private readonly List<TerminalCell> _cells = [];
    private static readonly Typeface NormalTypeface = new("Consolas, Menlo, DejaVu Sans Mono, monospace", FontStyle.Normal, FontWeight.Regular);
    private static readonly Typeface HexTypeface = new("Consolas, Menlo, DejaVu Sans Mono, monospace", FontStyle.Normal, FontWeight.Bold);

    private const double CellWidth = 22;
    private const double CellHeight = 28;
    private const double PaddingPx = 10;

    private bool _darkMode;
    public bool DarkMode
    {
        get => _darkMode;
        set
        {
            _darkMode = value;
            InvalidateVisual();
        }
    }

    public int TxCount { get; private set; }
    public int RxCount { get; private set; }

    public event EventHandler<byte>? ByteTyped;
    public event EventHandler? CountsChanged;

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

    public void Clear()
    {
        _cells.Clear();
        TxCount = 0;
        RxCount = 0;
        CountsChanged?.Invoke(this, EventArgs.Empty);
        InvalidateMeasure();
        InvalidateVisual();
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

    private void TrimBuffer()
    {
        if (_cells.Count > 32000)
            _cells.RemoveRange(0, _cells.Count - 28000);
    }

    private static bool IsPrintable(byte b) => b >= 0x20 && b <= 0x7D;

    private int ColumnsForWidth(double width)
    {
        double usable = Math.Max(CellWidth, width - PaddingPx * 2);
        return Math.Max(1, (int)(usable / CellWidth));
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double w = double.IsInfinity(availableSize.Width) ? 800 : availableSize.Width;
        int cols = ColumnsForWidth(w);
        int rows = Math.Max(1, (_cells.Count / cols) + 2);
        double desiredH = rows * CellHeight + PaddingPx * 2;
        double minH = double.IsInfinity(availableSize.Height) ? 380 : Math.Max(380, availableSize.Height);
        return new Size(w, Math.Max(minH, desiredH));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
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

        int cols = ColumnsForWidth(Bounds.Width);

        for (int i = 0; i < _cells.Count; i++)
        {
            int row = i / cols;
            int col = i % cols;
            double x = PaddingPx + col * CellWidth;
            double y = PaddingPx + row * CellHeight;

            var cell = _cells[i];
            var brush = cell.IsReceived ? rxBrush : txBrush;

            if (IsPrintable(cell.Value))
            {
                var ft = new FormattedText(((char)cell.Value).ToString(), CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, NormalTypeface, 17.5, brush);
                ctx.DrawText(ft, new Point(x + 4, y + 3));
            }
            else
            {
                var rect = new Rect(x + 1, y + 1, CellWidth - 2, CellHeight - 3);
                ctx.DrawRectangle(cell.IsReceived ? rxPill : txPill, pillPen, rect);

                string hex = cell.Value.ToString("X2");
                var hi = new FormattedText(hex[0].ToString(), CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, HexTypeface, 12.5, brush);
                var lo = new FormattedText(hex[1].ToString(), CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, HexTypeface, 12.5, brush);
                ctx.DrawText(hi, new Point(x + 3, y + 1));
                ctx.DrawText(lo, new Point(x + 11, y + 11));
            }
        }

        if (IsFocused)
        {
            int curRow = _cells.Count / cols;
            int curCol = _cells.Count % cols;
            double cx = PaddingPx + curCol * CellWidth;
            double cy = PaddingPx + curRow * CellHeight + CellHeight - 3;
            ctx.FillRectangle(new SolidColorBrush(Color.FromRgb(37, 99, 235)), new Rect(cx + 2, cy, CellWidth - 4, 2));
        }
    }
}
