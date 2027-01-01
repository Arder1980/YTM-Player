using System.Runtime.InteropServices;

namespace YtmPlayer.Shell;

/// <summary>
/// Windows joins windows and shortcuts into one taskbar button by their application ID, and then draws the
/// shortcut's icon and ignores the window's. So the app normally runs under an ID that no shortcut has, and its ring
/// moves. Pinned, it takes the ID of the pin: one button, a fixed icon, and the song shown as a line instead.
/// </summary>
internal static class TaskbarPin
{
    private const string ShortcutId = "Arder1980.YtmPlayer", LiveId = ShortcutId + ".Live"; // the first: see build/YtmPlayer.iss
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");

    private static string _id = LiveId;
    private static DateTime _checked;
    private static bool _pinned;

    /// <summary>The ID for this run. Call once, before the first window.</summary>
    public static string ChooseId() => _id = Pins().Contains(ShortcutId) ? ShortcutId : LiveId;

    /// <summary>Whether the taskbar button shows the icon of a shortcut. Cheap enough to ask every second.</summary>
    public static bool IconIsFixed
    {
        get
        {
            if (_id == ShortcutId) return true;
            // Looks again only after a change, and a few seconds longer: Windows may still be writing the shortcut.
            var changed = Directory.GetLastWriteTimeUtc(Folder);
            if (changed.AddSeconds(10) > _checked)
            {
                _checked = DateTime.UtcNow;
                _pinned = Pins().Contains(LiveId);
            }
            return _pinned;
        }
    }

    /// <summary>The application IDs of the pinned shortcuts to this program.</summary>
    private static List<string> Pins()
    {
        var ids = new List<string>();
        try
        {
            if (!Directory.Exists(Folder)) return ids;
            foreach (var file in Directory.EnumerateFiles(Folder, "*.lnk"))
            {
                var (target, id) = Read(file);
                if (string.Equals(target, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
                    ids.Add(string.IsNullOrEmpty(id) ? ShortcutId : id);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or COMException) { Log.Write(e); }
        return ids;
    }

    private static (string? Target, string? Id) Read(string shortcut)
    {
        var iid = typeof(IPropertyStore).GUID;
        if (SHGetPropertyStoreFromParsingName(shortcut, 0, 0, ref iid, out var store) < 0) return default;
        try
        {
            return (Text(store, new("B9B4B3FC-2B51-4A42-B5D8-324146AFCF25"), 2),  // System.Link.TargetParsingPath
                    Text(store, new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), 5)); // System.AppUserModel.ID
        }
        finally { Marshal.ReleaseComObject(store); }
    }

    private static string? Text(IPropertyStore store, Guid set, uint id)
    {
        var key = new PropertyKey { Set = set, Id = id };
        if (store.GetValue(ref key, out var value) < 0) return null;
        try { return value.Type == 31 /* VT_LPWSTR */ ? Marshal.PtrToStringUni(value.Pointer) : null; }
        finally { _ = PropVariantClear(ref value); }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetPropertyStoreFromParsingName(string path, nint context, int flags, ref Guid iid, out IPropertyStore store);
    [DllImport("ole32.dll")] private static extern int PropVariantClear(ref PropVariant value);

    [StructLayout(LayoutKind.Sequential, Pack = 4)] private struct PropertyKey { public Guid Set; public uint Id; }
    [StructLayout(LayoutKind.Sequential)] private struct PropVariant { public ushort Type, A, B, C; public nint Pointer, Extra; }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
    }
}