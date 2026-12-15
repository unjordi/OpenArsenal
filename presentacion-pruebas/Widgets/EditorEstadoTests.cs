using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Las acciones sin pantalla del editor contra el exe: Widgets/datos/editor-estado.json lo vuelca herramientas/widgets-exe.py editor-estado.</summary>
public class EditorEstadoTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "editor-estado.json"))).RootElement;
	static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

	/// <summary>Entrar al editor deja el nombre vacío, el modo de partida 3 y solo el bit 8 de los modos de pantalla, conservando los demás bits.</summary>
	[Fact]
	public void EntrarAlEditorPoneSuModoComoElExe()
	{
		foreach (var c in Datos.GetProperty("modo").EnumerateArray())
		{
			var a = Ints(c.GetProperty("antes"));
			byte m = (byte)a[0], n = (byte)a[1], p = (byte)a[2];
			EditorEstado.EntrarAlEditor(ref m, ref n, ref p);
			Assert.Equal(Ints(c.GetProperty("despues")), new int[] { m, n, p });
		}
	}

	/// <summary>Un color solo cambia sus tres bytes de la tabla.</summary>
	[Fact]
	public void UnColorEscribeSoloSusTresBytes()
	{
		foreach (var c in Datos.GetProperty("color").EnumerateArray())
		{
			var t = Ints(c.GetProperty("antes")).Select(v => (byte)v).ToArray();
			var rgb = Ints(c.GetProperty("rgb"));
			EditorEstado.PonerColor(t, 0, (byte)c.GetProperty("idx").GetInt32(), (byte)rgb[0], (byte)rgb[1], (byte)rgb[2]);
			Assert.Equal(Ints(c.GetProperty("despues")), t.Select(v => (int)v).ToArray());
		}
	}

	/// <summary>Centrar en el mapa deja la cámara donde el exe, también con la esquina envuelta por el toroide.</summary>
	[Fact]
	public void CentrarEnElMapaMueveLaCamaraComoElExe()
	{
		foreach (var c in Datos.GetProperty("centro").EnumerateArray())
		{
			var e = Ints(c.GetProperty("entrada")); var v = Ints(c.GetProperty("vista")); var m = Ints(c.GetProperty("mundo"));
			var cam = new Camara { Ancho = v[0], Alto = v[1], AnchoMundo = m[0], AltoMundo = m[1] };
			EditorEstado.CentrarEnElMapa(cam, e[0], e[1], (short)e[2], (short)e[3]);
			Assert.Equal(Ints(c.GetProperty("camara")), new[] { cam.Izquierda, cam.Arriba, cam.Derecha, cam.Abajo, cam.CentroX, cam.CentroY, cam.CeldaIzq, cam.CeldaArriba, cam.CeldaDer, cam.CeldaAbajo, cam.CeldaX, cam.CeldaY });
		}
	}
}
