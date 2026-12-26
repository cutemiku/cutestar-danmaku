using System.Runtime.InteropServices;

namespace Cutestar.Screen.Rendering;

/// <summary>
/// DirectComposition COM 互操作。
/// dcomp.dll 的 IDCompositionDevice / IDCompositionTarget / IDCompositionVisual。
/// 按 Windows SDK dcomp.h 的顺序声明到最后一个使用的方法，不能省略中间槽位。
/// </summary>
internal static unsafe class DirectComposition
{
    [DllImport("dcomp.dll")]
    private static extern int DCompositionCreateDevice(
        IntPtr dxgiDevice, in Guid iid, out IntPtr devicePtr);

    private static readonly Guid IID_IDCompositionDevice =
        new("C37EA93A-E7AA-450D-B16F-9746CB0407F3");

    public static IDCompositionDevice? CreateDevice(IntPtr dxgiDevicePtr)
    {
        int hr = DCompositionCreateDevice(dxgiDevicePtr, in IID_IDCompositionDevice, out var devicePtr);
        if (hr != 0 || devicePtr == IntPtr.Zero) return null;
        try { return (IDCompositionDevice)Marshal.GetObjectForIUnknown(devicePtr); }
        finally { Marshal.Release(devicePtr); }
    }
}

[ComImport]
[Guid("C37EA93A-E7AA-450D-B16F-9746CB0407F3")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IDCompositionDevice
{
    [PreserveSig] int Commit();
    [PreserveSig] int WaitForCommitCompletion();
    [PreserveSig] int GetFrameStatistics(IntPtr statistics);
    [PreserveSig] int CreateTargetForHwnd(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] bool topmost, out IDCompositionTarget target);
    [PreserveSig] int CreateVisual(out IDCompositionVisual visual);
}

[ComImport]
[Guid("EACDD04C-117E-4E17-88F4-D1B12B0E3D89")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IDCompositionTarget
{
    [PreserveSig]
    int SetRoot(IDCompositionVisual visual);
}

[ComImport]
[Guid("4D93059D-097B-4651-9A60-F0F25116E2F3")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IDCompositionVisual
{
    [PreserveSig] int SetOffsetX(float offsetX);
    [PreserveSig] int SetOffsetXAnimation(IntPtr animation);
    [PreserveSig] int SetOffsetY(float offsetY);
    [PreserveSig] int SetOffsetYAnimation(IntPtr animation);
    [PreserveSig] int SetTransformMatrix(IntPtr matrix);
    [PreserveSig] int SetTransform(IntPtr transform);
    [PreserveSig] int SetTransformParent(IntPtr visual);
    [PreserveSig] int SetEffect(IntPtr effect);
    [PreserveSig] int SetBitmapInterpolationMode(int mode);
    [PreserveSig] int SetBorderMode(int mode);
    [PreserveSig] int SetClipRect(IntPtr rect);
    [PreserveSig] int SetClip(IntPtr clip);
    [PreserveSig] int SetContent(IntPtr content);
}
