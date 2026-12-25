using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace PD2.Interop
{
	public static class WindowGlass
	{
		private enum AccentState
		{
			ACCENT_DISABLED = 0,
			ACCENT_ENABLE_GRADIENT = 1,
			ACCENT_ENABLE_TRANSPARENTGRADIENT = 2,
			ACCENT_ENABLE_BLURBEHIND = 3,
			ACCENT_ENABLE_ACRYLICBLURBEHIND = 4,
			ACCENT_INVALID_STATE = 5
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct AccentPolicy
		{
			public AccentState AccentState;
			public int AccentFlags;
			public uint GradientColor;
			public int AnimationId;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct WindowCompositionAttributeData
		{
			public int Attribute;
			public IntPtr Data;
			public int SizeOfData;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct MARGINS
		{
			public int Left;
			public int Right;
			public int Top;
			public int Bottom;
		}

		private const int WCA_ACCENT_POLICY = 19;
		private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
		private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
		private const int DWMWCP_ROUND = 2;

		private const int WM_ENTERSIZEMOVE = 0x0231;
		private const int WM_EXITSIZEMOVE = 0x0232;

		[DllImport("user32.dll")]
		private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

		[DllImport("dwmapi.dll")]
		private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

		[DllImport("dwmapi.dll")]
		private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS pMarInset);

		// Format for AccentPolicy.GradientColor is 0xAABBGGRR
		private const uint DarkAcrylicTint = 0x9C1B120C;
		private const uint LightAcrylicTint = 0xB8F9F4EE;

		private static bool currentDark = true;

		public static void Attach(Window window, bool isDark)
		{
			currentDark = isDark;
			var helper = new WindowInteropHelper(window);
			IntPtr hwnd = helper.Handle;
			if (hwnd == IntPtr.Zero) return;

			if (HwndSource.FromHwnd(hwnd) is HwndSource source)
			{
				if (source.CompositionTarget != null)
				{
					source.CompositionTarget.BackgroundColor = Colors.Transparent;
				}
				source.AddHook((IntPtr h, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) =>
				{
					if (msg == WM_ENTERSIZEMOVE)
					{
						// Use lightweight BlurBehind while dragging/resizing on Win10 to eliminate Acrylic drag lag
						ApplyAccent(h, AccentState.ACCENT_ENABLE_BLURBEHIND, currentDark ? DarkAcrylicTint : LightAcrylicTint);
					}
					else if (msg == WM_EXITSIZEMOVE)
					{
						ApplyAccent(h, AccentState.ACCENT_ENABLE_ACRYLICBLURBEHIND, currentDark ? DarkAcrylicTint : LightAcrylicTint);
					}
					return IntPtr.Zero;
				});
			}

			var margins = new MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
			DwmExtendFrameIntoClientArea(hwnd, ref margins);

			int cornerPref = DWMWCP_ROUND;
			DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));

			UpdateTheme(window, isDark);
		}

		public static void UpdateTheme(Window window, bool isDark)
		{
			currentDark = isDark;
			IntPtr hwnd = new WindowInteropHelper(window).Handle;
			if (hwnd == IntPtr.Zero) return;

			int darkMode = isDark ? 1 : 0;
			DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

			uint tint = isDark ? DarkAcrylicTint : LightAcrylicTint;
			ApplyAccent(hwnd, AccentState.ACCENT_ENABLE_ACRYLICBLURBEHIND, tint);
		}

		private static void ApplyAccent(IntPtr hwnd, AccentState state, uint tintColor)
		{
			var accent = new AccentPolicy
			{
				AccentState = state,
				AccentFlags = 2,
				GradientColor = tintColor,
				AnimationId = 0
			};

			int size = Marshal.SizeOf(accent);
			IntPtr ptr = Marshal.AllocHGlobal(size);
			try
			{
				Marshal.StructureToPtr(accent, ptr, false);
				var data = new WindowCompositionAttributeData
				{
					Attribute = WCA_ACCENT_POLICY,
					SizeOfData = size,
					Data = ptr
				};
				SetWindowCompositionAttribute(hwnd, ref data);
			}
			finally
			{
				Marshal.FreeHGlobal(ptr);
			}
		}
	}
}
