using System.Runtime.InteropServices;

namespace LokqlDx.Services;

internal static class WindowsJumpList
{
    internal const string AppId = "KustoLoco.LokqlDX";
    private const uint ShardAppIdInfoIdListFlag = 0x00000005;

    internal static void Initialize()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var result = SetCurrentProcessExplicitAppUserModelID(AppId);
        if (result < 0)
            CrashLogger.Log("Windows jump list initialization", Marshal.GetExceptionForHR(result));
    }

    internal static void AddWorkspace(string path)
    {
        if (!OperatingSystem.IsWindows() || !File.Exists(path))
            return;

        var result = SHParseDisplayName(Path.GetFullPath(path), IntPtr.Zero, out var itemIdList, 0, out _);
        if (result < 0)
        {
            CrashLogger.Log("Windows jump list workspace", Marshal.GetExceptionForHR(result));
            return;
        }

        try
        {
            var item = new ShardAppIdInfoIdList(itemIdList, AppId);
            SHAddToRecentDocs(ShardAppIdInfoIdListFlag, ref item);
        }
        finally
        {
            Marshal.FreeCoTaskMem(itemIdList);
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShardAppIdInfoIdList(IntPtr itemIdList, string appId)
    {
        public IntPtr ItemIdList = itemIdList;
        [MarshalAs(UnmanagedType.LPWStr)] public string AppId = appId;
    }

    [DllImport("shell32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

    [DllImport("shell32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int SHParseDisplayName(string name, IntPtr bindingContext, out IntPtr itemIdList,
        uint attributes, out uint attributesOut);

    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern void SHAddToRecentDocs(uint flags, ref ShardAppIdInfoIdList item);
}
