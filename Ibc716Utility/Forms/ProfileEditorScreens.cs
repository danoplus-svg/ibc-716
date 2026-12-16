using Ibc716Utility.Controls;
using Ibc716Utility.Models;

namespace Ibc716Utility.Forms;

/// <summary>Port of VB6 `sermask` (Serial Input Masking).</summary>
public sealed class SerialMaskScreen : UserControl, IProfileScreen
{
    private readonly MaskTableEditorControl _editor;
    public SerialMaskScreen()
    {
        Dock = DockStyle.Fill;
        _editor = new MaskTableEditorControl("Serial Input Masking", isSerialMask: true);
        Controls.Add(_editor);
    }
    public void LoadFromProfile(DeviceProfile p) => _editor.BindFrom(p.SerialMask1, p.SerialMask2, p.SerialMask3, p.SerialMaskingOn);
    public void SaveToProfile(DeviceProfile p) => p.SerialMaskingOn = _editor.BindTo(p.SerialMask1, p.SerialMask2, p.SerialMask3);
}

/// <summary>Port of VB6 `sertowie` (Serial Input to Wiegand Output Options).</summary>
public sealed class SerialToWiegandScreen : UserControl, IProfileScreen
{
    private readonly WiegandOutputEditorControl _editor;
    public SerialToWiegandScreen()
    {
        Dock = DockStyle.Fill;
        _editor = new WiegandOutputEditorControl("Serial Input to Wiegand Output Options");
        Controls.Add(_editor);
    }
    public void LoadFromProfile(DeviceProfile p) => _editor.BindFrom(p.SerialToWiegand);
    public void SaveToProfile(DeviceProfile p) => _editor.BindTo(p.SerialToWiegand);
}

/// <summary>Port of VB6 `sertomag` (Serial Input to Magstripe Output Options).</summary>
public sealed class SerialToMagScreen : UserControl, IProfileScreen
{
    private readonly MagOutputEditorControl _editor;
    public SerialToMagScreen()
    {
        Dock = DockStyle.Fill;
        _editor = new MagOutputEditorControl("Serial Input to Magstripe Output Options");
        Controls.Add(_editor);
    }
    public void LoadFromProfile(DeviceProfile p) => _editor.BindFrom(p.SerialToMag);
    public void SaveToProfile(DeviceProfile p) => _editor.BindTo(p.SerialToMag);
}

/// <summary>Port of VB6 `wiemasking` (Wiegand and Magstripe Input Masking).</summary>
public sealed class WieMaskingScreen : UserControl, IProfileScreen
{
    private readonly MaskTableEditorControl _editor;
    public WieMaskingScreen()
    {
        Dock = DockStyle.Fill;
        _editor = new MaskTableEditorControl("Wiegand and Magstripe Input Masking", isSerialMask: false);
        Controls.Add(_editor);
    }
    public void LoadFromProfile(DeviceProfile p) => _editor.BindFrom(p.Input1Mask1, p.Input1Mask2, p.Input1Mask3);
    public void SaveToProfile(DeviceProfile p) => _editor.BindTo(p.Input1Mask1, p.Input1Mask2, p.Input1Mask3);
}

/// <summary>Port of VB6 `wietowie` (Wiegand and Magstripe Input to Wiegand Output Options).</summary>
public sealed class WieToWieScreen : UserControl, IProfileScreen
{
    private readonly WiegandOutputEditorControl _editor;
    public WieToWieScreen()
    {
        Dock = DockStyle.Fill;
        _editor = new WiegandOutputEditorControl("Wiegand and Magstripe Input to Wiegand Output Options");
        Controls.Add(_editor);
    }
    public void LoadFromProfile(DeviceProfile p) => _editor.BindFrom(p.Input1ToWiegand);
    public void SaveToProfile(DeviceProfile p) => _editor.BindTo(p.Input1ToWiegand);
}

/// <summary>Port of VB6 `wiemagout` (Wiegand and Magstripe Input to Magstripe Output Options).</summary>
public sealed class WieMagOutScreen : UserControl, IProfileScreen
{
    private readonly MagOutputEditorControl _editor;
    public WieMagOutScreen()
    {
        Dock = DockStyle.Fill;
        _editor = new MagOutputEditorControl("Wiegand and Magstripe Input to Magstripe Output Options");
        Controls.Add(_editor);
    }
    public void LoadFromProfile(DeviceProfile p) => _editor.BindFrom(p.Input1ToMag);
    public void SaveToProfile(DeviceProfile p) => _editor.BindTo(p.Input1ToMag);
}
