using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace TeamsTools.Services
{
    internal sealed class DesktopRegionCapture : IDisposable
    {
        private const uint ChildVisible = 0x50000000;
        private const uint NoActivate = 0x0010;
        private const uint ShowWindowFlag = 0x0040;
        private readonly string className = $"TeamsTools.Viewport.{Guid.NewGuid():N}";
        private readonly WindowProcedure windowProcedure;
        private readonly IntPtr instance;
        private IntPtr window;
        private IntPtr magnifier;
        private IntPtr status;
        private bool initialized;
        private bool classRegistered;
        private int pixelWidth;
        private int pixelHeight;

        public event EventHandler? CloseRequested;

        public DesktopRegionCapture(Window selector)
        {
            if (RuntimeInformation.ProcessArchitecture != RuntimeInformation.OSArchitecture)
            {
                throw new NotSupportedException("Teams Viewport must run with the native Windows architecture. Use a 64-bit build on 64-bit Windows.");
            }

            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041))
            {
                throw new NotSupportedException("Teams Viewport requires Windows 10 version 2004 or later.");
            }

            windowProcedure = ProcessWindowMessage;
            instance = GetModuleHandle(null);
            bool ready = false;
            try
            {
                Check(SetWindowDisplayAffinity(new WindowInteropHelper(selector).EnsureHandle(), 0x11), "Could not exclude the selection frame from screen capture.");
                Check(MagInitialize(), "Could not initialize desktop capture.");
                initialized = true;
                var windowClass = new WindowClass
                {
                    Size = (uint)Marshal.SizeOf<WindowClass>(),
                    Procedure = Marshal.GetFunctionPointerForDelegate(windowProcedure),
                    Instance = instance,
                    ClassName = className,
                    Background = new IntPtr(6)
                };
                Check(RegisterClassEx(ref windowClass) != 0, "Could not register the share window.");
                classRegistered = true;

                // An opaque layered host is required by the Magnification API. It stays capturable by Teams.
                window = CreateWindowEx(0x080C0020, className, "Teams Viewport - Share this window",
                    0x82000000, 0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, instance, IntPtr.Zero);
                Check(window != IntPtr.Zero, "Could not create the share window.");
                Check(SetLayeredWindowAttributes(window, 0, 255, 2), "Could not make the share window opaque.");
                magnifier = CreateWindowEx(0, "Magnifier", "", ChildVisible | 1,
                    0, 0, 1, 1, window, IntPtr.Zero, instance, IntPtr.Zero);
                Check(magnifier != IntPtr.Zero, "Could not create the desktop capture control.");
                status = CreateWindowEx(0, "Static", "", 0x40000201,
                    0, 0, 1, 1, window, IntPtr.Zero, instance, IntPtr.Zero);
                Check(status != IntPtr.Zero, "Could not create the capture status display.");

                var transform = new MagnificationTransform { M11 = 1, M22 = 1, M33 = 1 };
                Check(MagSetWindowTransform(magnifier, ref transform), "Could not set native-resolution capture.");
                var excluded = new[] { window, new WindowInteropHelper(selector).EnsureHandle() };
                // This exclusion is local to our capture, unlike SetWindowDisplayAffinity which also blocks Teams.
                Check(MagSetWindowFilterList(magnifier, 0, excluded.Length, excluded), "Could not exclude the viewport windows from their own capture.");
                UpdateSource(GetBounds(selector));
                ready = true;
            }
            finally
            {
                if (!ready)
                {
                    Dispose();
                }
            }
        }

        public static Int32Rect GetBounds(Window selector)
        {
            Check(GetWindowRect(new WindowInteropHelper(selector).Handle, out var bounds), "Could not read the capture area's screen coordinates.");
            return new Int32Rect(bounds.Left, bounds.Top, bounds.Right - bounds.Left, bounds.Bottom - bounds.Top);
        }

        public void UpdateSource(Int32Rect bounds)
        {
            ObjectDisposedException.ThrowIf(window == IntPtr.Zero, this);
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bounds), "The capture area must have a positive size.");
            }

            var source = new NativeRect
            {
                Left = bounds.X,
                Top = bounds.Y,
                Right = checked(bounds.X + bounds.Width),
                Bottom = checked(bounds.Y + bounds.Height)
            };
            if (pixelWidth != bounds.Width || pixelHeight != bounds.Height)
            {
                Check(SetWindowPos(magnifier, IntPtr.Zero, 0, 0, bounds.Width, bounds.Height, NoActivate | 0x0004), "Could not resize the capture control.");
                Check(SetWindowPos(status, IntPtr.Zero, 0, 0, bounds.Width, bounds.Height, NoActivate | 0x0004), "Could not resize the status display.");
                pixelWidth = bounds.Width;
                pixelHeight = bounds.Height;
            }

            Check(MagSetWindowSource(magnifier, source), "Could not capture the selected desktop area.");
            ShowWindow(status, 0);
            ShowWindow(magnifier, 4);
            // Preserve a physical output pixel for every source pixel, behind the user's real applications.
            Check(SetWindowPos(window, new IntPtr(1), bounds.X, bounds.Y, bounds.Width, bounds.Height, NoActivate | ShowWindowFlag), "Could not size the share window to the capture resolution.");
            Check(InvalidateRect(magnifier, IntPtr.Zero, false), "Could not refresh desktop capture.");
        }

        public void ShowStatus(string message)
        {
            ObjectDisposedException.ThrowIf(window == IntPtr.Zero, this);
            Check(SetWindowText(status, message), "Could not display the capture status.");
            ShowWindow(magnifier, 0);
            ShowWindow(status, 4);
        }

        private IntPtr ProcessWindowMessage(IntPtr handle, uint message, IntPtr wParam, IntPtr lParam)
        {
            if (message == 0x0010)
            {
                CloseRequested?.Invoke(this, EventArgs.Empty);
                return IntPtr.Zero;
            }
            // Keep the output in physical pixels rather than accepting a DPI-scaled suggested rectangle.
            if (message == 0x02E0)
            {
                return IntPtr.Zero;
            }
            return DefWindowProc(handle, message, wParam, lParam);
        }

        private static void Check(bool success, string message)
        {
            if (!success)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), message);
            }
        }

        public void Dispose()
        {
            if (window != IntPtr.Zero)
            {
                if (!DestroyWindow(window))
                {
                    Trace.TraceError("Could not destroy the viewport share window: {0}", Marshal.GetLastWin32Error());
                }
                window = IntPtr.Zero;
                magnifier = IntPtr.Zero;
                status = IntPtr.Zero;
            }
            if (classRegistered)
            {
                if (!UnregisterClass(className, instance))
                {
                    Trace.TraceError("Could not unregister the viewport share window: {0}", Marshal.GetLastWin32Error());
                }
                classRegistered = false;
            }
            if (initialized)
            {
                if (!MagUninitialize())
                {
                    Trace.TraceError("Could not release desktop capture: {0}", Marshal.GetLastWin32Error());
                }
                initialized = false;
            }
            GC.KeepAlive(windowProcedure);
        }

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate IntPtr WindowProcedure(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MagnificationTransform
        {
            public float M11, M12, M13;
            public float M21, M22, M23;
            public float M31, M32, M33;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WindowClass
        {
            public uint Size;
            public uint Style;
            public IntPtr Procedure;
            public int ClassExtra;
            public int WindowExtra;
            public IntPtr Instance;
            public IntPtr Icon;
            public IntPtr Cursor;
            public IntPtr Background;
            public string? MenuName;
            public string ClassName;
            public IntPtr SmallIcon;
        }

        [DllImport("Magnification.dll", SetLastError = true)]
        private static extern bool MagInitialize();

        [DllImport("Magnification.dll", SetLastError = true)]
        private static extern bool MagUninitialize();

        [DllImport("Magnification.dll", SetLastError = true)]
        private static extern bool MagSetWindowTransform(IntPtr window, ref MagnificationTransform transform);

        [DllImport("Magnification.dll", SetLastError = true)]
        private static extern bool MagSetWindowFilterList(IntPtr window, uint mode, int count, IntPtr[] windows);

        [DllImport("Magnification.dll", SetLastError = true)]
        private static extern bool MagSetWindowSource(IntPtr window, NativeRect source);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string? name);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern ushort RegisterClassEx(ref WindowClass windowClass);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool UnregisterClass(string className, IntPtr instance);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateWindowEx(uint extendedStyle, string className, string title, uint style, int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr parameter);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr DefWindowProc(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetLayeredWindowAttributes(IntPtr window, uint color, byte alpha, uint flags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowDisplayAffinity(IntPtr window, uint affinity);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetWindowRect(IntPtr window, out NativeRect bounds);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr window, int command);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetWindowText(IntPtr window, string text);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool InvalidateRect(IntPtr window, IntPtr rectangle, bool erase);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyWindow(IntPtr window);
    }
}
