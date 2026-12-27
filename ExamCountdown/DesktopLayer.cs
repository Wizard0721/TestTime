using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace ExamCountdown;

/// <summary>Non-activating desktop companion, below ordinary application windows.</summary>
public sealed class DesktopLayer
{
    private readonly Window window;
    private readonly DispatcherTimer desktopWatch;
    private IntPtr handle;
    private const int ExStyle = -20;
    private const long NoActivate = 0x08000000;
    private const long ToolWindow = 0x00000080;
    private const long Topmost = 0x00000008;
    private const uint PositionFlags = 0x0001 | 0x0002 | 0x0010 | 0x0200 | 0x0400;

    public DesktopLayer(Window window)
    {
        this.window = window;
        // Explorer raises its desktop surface for Show Desktop. Follow that surface,
        // rather than treating temporarily covered application windows as our anchor.
        desktopWatch = new DispatcherTimer(DispatcherPriority.Background, window.Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        desktopWatch.Tick += (_, _) => PlaceBehindApplications();
        window.SourceInitialized += (_, _) =>
        {
            handle = new WindowInteropHelper(window).Handle;
            var styles = GetWindowLongPtr(handle, ExStyle).ToInt64();
            SetWindowLongPtr(handle, ExStyle, new IntPtr((styles | NoActivate | ToolWindow) & ~Topmost));
            int excludeFromPeek = 1;
            DwmSetWindowAttribute(handle, 12, ref excludeFromPeek, sizeof(int));
            HwndSource.FromHwnd(handle)?.AddHook(WindowMessage);
        };
        window.IsVisibleChanged += (_, _) =>
        {
            if (window.IsVisible) { PlaceBehindApplications(); desktopWatch.Start(); }
            else desktopWatch.Stop();
        };
        window.Closed += (_, _) => desktopWatch.Stop();
        window.Activated += (_, _) => window.Dispatcher.BeginInvoke(PlaceBehindApplications, DispatcherPriority.Background);
    }

    private IntPtr WindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == 0x0021)
        {
            handled = true;
            return new IntPtr(3); // MA_NOACTIVATE delivers clicks without taking keyboard focus.
        }
        if (message == 0x0046 && lParam != IntPtr.Zero) // WM_WINDOWPOSCHANGING
        {
            var position = Marshal.PtrToStructure<WindowPosition>(lParam);
            // Keep our desktop band when Windows changes window order. Our own
            // deliberate placements use SWP_NOSENDCHANGING and bypass this hook.
            position.Flags |= 0x0004 | 0x0010; // SWP_NOZORDER | SWP_NOACTIVATE
            Marshal.StructureToPtr(position, lParam, false);
        }
        if (message == 0x0112 && (wParam.ToInt64() & 0xFFF0) == 0xF020)
            handled = true; // SC_MINIMIZE: only the explicit tray command hides us.
        return IntPtr.Zero;
    }

    public void PlaceBehindApplications()
    {
        if (handle == IntPtr.Zero || !window.IsVisible) return;
        var desktop = FindDesktopSurface();
        if (desktop != IntPtr.Zero)
        {
            var previous = GetWindow(desktop, 3); // GW_HWNDPREV: directly above desktop icons.
            if (previous == handle) return;
            // Inserting after a topmost window would promote us into the topmost band.
            if (previous != IntPtr.Zero && (GetWindowLongPtr(previous, ExStyle).ToInt64() & Topmost) != 0)
                previous = IntPtr.Zero; // HWND_TOP keeps a non-topmost window non-topmost.
            SetWindowPos(handle, previous, 0, 0, 0, 0, PositionFlags);
            return;
        }
        IntPtr lowestApplication = IntPtr.Zero;
        // EnumWindows visits top-level windows from front to back. Exclude shell surfaces,
        // because HWND_BOTTOM could put this window behind the desktop wallpaper itself.
        EnumWindows((candidate, _) =>
        {
            if (candidate == handle || !IsWindowVisible(candidate) || IsIconic(candidate)
                || (GetWindowLongPtr(candidate, ExStyle).ToInt64() & Topmost) != 0) return true;
            var name = new StringBuilder(128); GetClassName(candidate, name, name.Capacity);
            if (name.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "#32768") return true;
            if (DwmGetWindowAttribute(candidate, 14, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return true;
            lowestApplication = candidate;
            return true;
        }, IntPtr.Zero);
        SetWindowPos(handle, lowestApplication == IntPtr.Zero ? new IntPtr(-2) : lowestApplication,
            0, 0, 0, 0, PositionFlags);
    }

    public static bool IsNonActivating(Window window)
    {
        long styles = GetWindowLongPtr(new WindowInteropHelper(window).Handle, ExStyle).ToInt64();
        return (styles & NoActivate) != 0 && (styles & Topmost) == 0;
    }

    public static bool IsBehind(Window lower, Window upper)
    {
        var lowerHandle = new WindowInteropHelper(lower).Handle;
        var upperHandle = new WindowInteropHelper(upper).Handle;
        return IsBehindHandles(lowerHandle, upperHandle);
    }

    public static bool IsAboveDesktop(Window window)
    {
        var desktop = FindDesktopSurface();
        return desktop != IntPtr.Zero && IsBehindHandles(desktop, new WindowInteropHelper(window).Handle);
    }

    private static IntPtr FindDesktopSurface()
    {
        // Windows versions host desktop icons under either Progman or WorkerW.
        // Discover the current host afresh, including after an Explorer restart.
        IntPtr desktop = IntPtr.Zero;
        var shell = GetShellWindow();
        if (shell == IntPtr.Zero) return desktop;
        GetWindowThreadProcessId(shell, out uint shellProcess);
        EnumWindows((candidate, _) =>
        {
            GetWindowThreadProcessId(candidate, out uint process);
            if (process == shellProcess && IsWindowVisible(candidate)
                && FindWindowEx(candidate, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
            {
                desktop = candidate;
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return desktop != IntPtr.Zero ? desktop : shell;
    }

    public static bool IsRendered(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        return IsWindowVisible(hwnd) && !IsIconic(hwnd)
            && (DwmGetWindowAttribute(hwnd, 14, out int cloaked, sizeof(int)) != 0 || cloaked == 0);
    }

    public static bool IsExposedAtCard(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (!GetWindowRect(hwnd, out var bounds)) return false;
        // An interior point of the main card, away from transparent rounded corners.
        var point = new NativePoint
        {
            X = bounds.Left + (bounds.Right - bounds.Left) / 4,
            Y = bounds.Top + (bounds.Bottom - bounds.Top) / 2
        };
        return GetAncestor(WindowFromPoint(point), 2) == hwnd; // GA_ROOT
    }

    public static string DescribeNativeState(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        GetWindowRect(hwnd, out var bounds);
        var atPoint = WindowFromPoint(new NativePoint
        {
            X = bounds.Left + (bounds.Right - bounds.Left) / 4,
            Y = bounds.Top + (bounds.Bottom - bounds.Top) / 2
        });
        var name = new StringBuilder(128);
        GetClassName(atPoint, name, name.Capacity);
        return $"HWND={hwnd:X}; owner={GetWindow(hwnd, 4):X}; rect={bounds.Left},{bounds.Top},{bounds.Right},{bounds.Bottom}; hit={atPoint:X} ({name}); desktop={FindDesktopSurface():X}; foreground={GetForegroundWindow():X}";
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPosition
    {
        public IntPtr Window, InsertAfter;
        public int X, Y, Width, Height;
        public uint Flags;
    }

    private static bool IsBehindHandles(IntPtr lowerHandle, IntPtr upperHandle)
    {
        for (var current = GetWindow(lowerHandle, 3); current != IntPtr.Zero; current = GetWindow(current, 3))
            if (current == upperHandle) return true;
        return false;
    }

    public static IntPtr ForegroundWindow => GetForegroundWindow();
    private delegate bool EnumWindowCallback(IntPtr hwnd, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowCallback callback, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder name, int maximum);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hwnd, uint command);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint process);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect bounds);
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(NativePoint point);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string? title);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
