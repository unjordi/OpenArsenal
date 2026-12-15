using System.IO;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets
{
	/// <summary>La lista de «Display Size» en Linux sale de <c>xrandr --query</c> (Xrandr.Modos). Widgets/datos/xrandr-gamescope.txt es una salida real
	/// (XWayland, la salida «gamescope connected» con 28 modos).</summary>
	public class XrandrTests
	{
		[Fact]
		public void LosModosDeLaSalidaConectadaEnSuOrden()
		{
			var modos = Xrandr.Modos(File.ReadAllText(Path.Combine("Widgets", "datos", "xrandr-gamescope.txt")));
			Assert.Equal(28, modos.Count);
			Assert.Equal((1920, 1080), modos[0]);
			Assert.Equal((640, 350), modos[^1]);
			Assert.Contains((640, 480), modos);
		}

		/// <summary>Sin salida conectada no hay modos (la lista vuelve a los estándar).</summary>
		[Fact]
		public void SinSalidaConectadaNoHayModos()
		{
			Assert.Empty(Xrandr.Modos("Screen 0: minimum 16 x 16, current 1920 x 1080, maximum 32767 x 32767\nHDMI-1 disconnected (normal left inverted right x axis y axis)\n   1920x1080     60.00\n"));
		}

		/// <summary>Con dos monitores, los modos son los del monitor donde está la ventana (el punto, relativo a la esquina de la principal); sin
		/// punto, los de la principal.</summary>
		[Fact]
		public void LosModosDelMonitorDeLaVentana()
		{
			const string dos = "Screen 0: minimum 8 x 8, current 4480 x 1440, maximum 32767 x 32767\n"
			                   + "DP-1 connected primary 2560x1440+0+0 (normal left inverted right x axis y axis) 597mm x 336mm\n"
			                   + "   2560x1440     59.95*+\n   1920x1080     60.00\n"
			                   + "HDMI-1 connected 1920x1080+2560+0 (normal left inverted right x axis y axis) 527mm x 296mm\n"
			                   + "   1920x1080     60.00*+\n   1280x720      60.00\n   800x600       60.32\n";
			Assert.Equal(new[] { (1920, 1080), (1280, 720), (800, 600) }, Xrandr.Modos(dos, (3000, 500)));
			Assert.Equal(new[] { (2560, 1440), (1920, 1080) }, Xrandr.Modos(dos, (1000, 500)));
			Assert.Equal(new[] { (2560, 1440), (1920, 1080) }, Xrandr.Modos(dos));
		}
	}
}
