using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Los modos de vídeo que da el sistema, como EnumDisplayModes en el exe (FUN_0047a44b, callback FUN_0047a3de), de la pantalla que contiene
	/// <c>punto</c> (relativo a la esquina de la pantalla principal, en puntos en macOS y en píxeles en los demás; sin él, la principal): Windows
	/// EnumDisplaySettingsW, macOS CGDisplayCopyAllDisplayModes (en píxeles), Linux la salida de <c>xrandr --query</c>. Sin repetidos, en orden de ancho
	/// y alto; vacío si el sistema no los da (Android, sin ventana, sin xrandr).</summary>
	public static class ModosSistema
	{
		public static List<(short W, short H)> Leer((double X, double Y)? punto = null)
		{
			try
			{
				IEnumerable<(int W, int H)> modos =
					OperatingSystem.IsWindows() ? Windows(punto) :
					OperatingSystem.IsMacOS() ? MacOS(punto) :
					OperatingSystem.IsLinux() && !OperatingSystem.IsAndroid() ? Linux(punto) : Array.Empty<(int, int)>();
				return modos.Where(m => m.W > 0 && m.H > 0 && m.W <= short.MaxValue && m.H <= short.MaxValue).Distinct()
					.OrderBy(m => m.W).ThenBy(m => m.H).Select(m => ((short)m.W, (short)m.H)).ToList();
			}
			catch (Exception e)
			{
				global::Godot.GD.PrintErr($"[video] los modos del sistema no se pudieron leer: {e.Message}");
				return new List<(short, short)>();
			}
		}

		// ---- Windows: EnumDisplaySettingsW sobre el dispositivo de la pantalla principal (null) ----
		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		struct DEVMODEW
		{
			[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
			public ushort dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
			public uint dmFields;
			public int dmPositionX, dmPositionY;
			public uint dmDisplayOrientation, dmDisplayFixedOutput;
			public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
			[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
			public ushort dmLogPixels;
			public uint dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
			public uint dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
		}

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		static extern bool EnumDisplaySettingsW(string dispositivo, int modo, ref DEVMODEW dm);

		[StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
		[StructLayout(LayoutKind.Sequential)] struct RECT { public int Izq, Arr, Der, Aba; }
		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		struct MONITORINFOEXW
		{
			public uint cbSize;
			public RECT rcMonitor, rcWork;
			public uint dwFlags;
			[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
		}

		[DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(POINT p, uint banderas);
		[DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfoW(IntPtr monitor, ref MONITORINFOEXW info);

		// el monitor del punto (la principal está en (0, 0) del escritorio virtual; MONITOR_DEFAULTTONEAREST = 2): su dispositivo, o null = la principal
		static string DispositivoEn((double X, double Y)? punto)
		{
			if (punto is not { } q)
				return null;
			var info = new MONITORINFOEXW { cbSize = (uint)Marshal.SizeOf<MONITORINFOEXW>() };
			var m = MonitorFromPoint(new POINT { X = (int)q.X, Y = (int)q.Y }, 2);
			return m != IntPtr.Zero && GetMonitorInfoW(m, ref info) ? info.szDevice : null;
		}

		static IEnumerable<(int, int)> Windows((double X, double Y)? punto)
		{
			var dispositivo = DispositivoEn(punto);
			var dm = new DEVMODEW { dmSize = (ushort)Marshal.SizeOf<DEVMODEW>() };
			for (var i = 0; EnumDisplaySettingsW(dispositivo, i, ref dm); i++)
				yield return ((int)dm.dmPelsWidth, (int)dm.dmPelsHeight);
		}

		// ---- macOS: CoreGraphics sobre la pantalla principal ----
		const string CG = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics", CF = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
		[DllImport(CG)] static extern uint CGMainDisplayID();
		[StructLayout(LayoutKind.Sequential)] struct CGPoint { public double X, Y; }
		[DllImport(CG)] static extern int CGGetDisplaysWithPoint(CGPoint punto, uint max, uint[] pantallas, out uint cuantas);
		[DllImport(CG)] static extern IntPtr CGDisplayCopyAllDisplayModes(uint pantalla, IntPtr opciones);
		[DllImport(CG)] static extern nuint CGDisplayModeGetPixelWidth(IntPtr modo);
		[DllImport(CG)] static extern nuint CGDisplayModeGetPixelHeight(IntPtr modo);
		[DllImport(CF)] static extern nint CFArrayGetCount(IntPtr arreglo);
		[DllImport(CF)] static extern IntPtr CFArrayGetValueAtIndex(IntPtr arreglo, nint i);
		[DllImport(CF)] static extern void CFRelease(IntPtr objeto);

		// la pantalla del punto (las coordenadas globales de CoreGraphics tienen el origen en la esquina de la principal), o la principal
		static uint PantallaEn((double X, double Y)? punto)
		{
			var ids = new uint[1];
			return punto is { } q && CGGetDisplaysWithPoint(new CGPoint { X = q.X, Y = q.Y }, 1, ids, out var n) == 0 && n > 0 ? ids[0] : CGMainDisplayID();
		}

		static List<(int, int)> MacOS((double X, double Y)? punto)
		{
			var r = new List<(int, int)>();
			var a = CGDisplayCopyAllDisplayModes(PantallaEn(punto), IntPtr.Zero);
			if (a == IntPtr.Zero)
				return r;
			for (nint i = 0; i < CFArrayGetCount(a); i++)
			{
				var m = CFArrayGetValueAtIndex(a, i);
				r.Add(((int)CGDisplayModeGetPixelWidth(m), (int)CGDisplayModeGetPixelHeight(m)));
			}

			CFRelease(a);
			return r;
		}

		// ---- Linux: xrandr (X11 o XWayland), los modos de la salida principal (o de la primera conectada) ----
		static List<(int, int)> Linux((double X, double Y)? punto)
		{
			var salida = new global::Godot.Collections.Array();
			if (global::Godot.OS.Execute("xrandr", new[] { "--query" }, salida) != 0 || salida.Count == 0)
				return new List<(int, int)>();
			return OpenArsenal.Presentacion.Widgets.Xrandr.Modos(salida[0].AsString(), punto is { } q ? ((int)q.X, (int)q.Y) : null);
		}
	}
}
