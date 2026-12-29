using System.Runtime.InteropServices;

namespace Tidyshelf.App.Interop;

/// <summary>Blur and transparency through an undocumented Windows call. It may stop working after an update.</summary>
internal static class Composition
{
    public enum Accent { Disabled = 0, Gradient = 1, TransparentGradient = 2, Blur = 3, Acrylic = 4 }

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy { public Accent State; public int Flags; public uint Color; public int Animation; }

    [StructLayout(LayoutKind.Sequential)]
    private struct AttributeData { public int Attribute; public IntPtr Data; public int Size; }

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref AttributeData data);

    /// <param name="color">0xAABBGGRR.</param>
    public static bool Set(IntPtr window, Accent accent, uint color = 0)
    {
        var policy = new AccentPolicy { State = accent, Flags = 2, Color = color };
        var memory = Marshal.AllocHGlobal(Marshal.SizeOf<AccentPolicy>());
        try
        {
            Marshal.StructureToPtr(policy, memory, false);
            var data = new AttributeData { Attribute = 19, Data = memory, Size = Marshal.SizeOf<AccentPolicy>() };
            return SetWindowCompositionAttribute(window, ref data) != 0;
        }
        catch (EntryPointNotFoundException) { return false; }
        finally { Marshal.FreeHGlobal(memory); }
    }
}
