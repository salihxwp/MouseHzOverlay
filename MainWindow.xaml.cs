using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Threading;

namespace MouseHzOverlay
{
    public partial class MainWindow : Window
    {
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int GWL_EXSTYLE = -20;
        private const int WH_MOUSE_LL = 14;
        private const int WM_MOUSEMOVE = 0x0200;

        private readonly Queue<double> _samples = new();
        private readonly int _sampleCount = 8;
        private long _lastTimestamp;
        private IntPtr _hookHandle = IntPtr.Zero;
        private HookProc? _mouseHookProc;
        private NotifyIcon? _notifyIcon;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            Left = 16;
            Top = 16;

            var helper = new WindowInteropHelper(this);
            helper.EnsureHandle();

            SetWindowExTransparent(helper.Handle);
            InstallMouseHook();
            InitializeTrayIcon();
        }

        protected override void OnClosed(EventArgs e)
        {
            UninstallMouseHook();
            DisposeTrayIcon();
            base.OnClosed(e);
        }

        private void InitializeTrayIcon()
        {
            _notifyIcon = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                Text = "MouseHz",
                Visible = true,
            };

            var menu = new ContextMenuStrip();
            menu.Items.Add(new ToolStripMenuItem("Exit", null, OnTrayExit));
            _notifyIcon.ContextMenuStrip = menu;
        }

        private void DisposeTrayIcon()
        {
            if (_notifyIcon is not null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
                _notifyIcon = null;
            }
        }

        private void OnTrayExit(object? sender, EventArgs e)
        {
            Dispatcher.Invoke(Close);
        }

        private void InstallMouseHook()
        {
            _mouseHookProc = MouseHookProc;
            _hookHandle = SetWindowsHookEx(WH_MOUSE_LL, _mouseHookProc, GetModuleHandle(IntPtr.Zero), 0);
            if (_hookHandle == IntPtr.Zero)
            {
                var errorCode = Marshal.GetLastWin32Error();
                System.Windows.MessageBox.Show($"Mouse hook kurulamadı. Hata kodu: {errorCode}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UninstallMouseHook()
        {
            if (_hookHandle != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookHandle);
                _hookHandle = IntPtr.Zero;
                _mouseHookProc = null;
            }
        }

        private IntPtr MouseHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)WM_MOUSEMOVE)
            {
                var currentTimestamp = StopwatchGetTimestamp();
                if (_lastTimestamp != 0)
                {
                    var deltaSeconds = (currentTimestamp - _lastTimestamp) / (double)StopwatchFrequency;
                    if (deltaSeconds > 0)
                    {
                        var hz = 1.0 / deltaSeconds;
                        if (hz > 1 && hz < 2000)
                        {
                            _samples.Enqueue(hz);
                            if (_samples.Count > _sampleCount)
                            {
                                _samples.Dequeue();
                            }

                            var averageHz = _samples.Average();
                            Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
                            {
                                HzText.Text = $"{averageHz:F1} Hz";
                            }));
                        }
                    }
                }

                _lastTimestamp = currentTimestamp;
            }

            return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        private void SetWindowExTransparent(IntPtr hwnd)
        {
            var extendedStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, extendedStyle | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW);
        }

        private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetModuleHandle(IntPtr lpModuleName);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        private static long StopwatchFrequency => System.Diagnostics.Stopwatch.Frequency;
        private static long StopwatchGetTimestamp() => System.Diagnostics.Stopwatch.GetTimestamp();
    }
}
