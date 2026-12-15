using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>La entrada de la pantalla de partida contra el exe: Widgets/datos/camara.json lo vuelca herramientas/widgets-exe.py camara
/// (FUN_0047a2c9 cada cuadro con teclas, modificadoras, foco, editor y ratón al azar sobre cámaras y mundos de varios tamaños).</summary>
public class CamaraTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "camara.json"))).RootElement;

	static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

	sealed class Entrada : IEntradaPartida
	{
		public int Estado { get; set; }
		public uint Banderas { get; set; }
		public ushort OpcionesPartida { get; set; }
		public bool Editor;
		public bool TeclaEditor() => Editor;
		public readonly List<string> Llamadas = new();
		public void Llamar(uint f, int a = 0)
		{
			bool conArg = f is 0x004220a2 or 0x00422145 or 0x004222ee or 0x00474df5;
			Llamadas.Add(conArg ? $"{f} {a}" : $"{f}");
		}
	}

	static int[] Valores(Camara c) => new[] { c.Izquierda, c.Arriba, c.Derecha, c.Abajo, c.CentroX, c.CentroY, c.CeldaIzq, c.CeldaArriba, c.CeldaDer, c.CeldaAbajo, c.CeldaX, c.CeldaY };

	/// <summary>Cada cuadro la tecla pendiente la toman el editor, las teclas (con su función y argumento) o el paneo como en el exe, y se
	/// borra; el ratón en el borde pone su cursor, marca las opciones y mueve la cámara con la velocidad suavizada, que envuelve el mundo;
	/// al dejar el borde el widget bajo el ratón repone su cursor.</summary>
	[Fact]
	public void LaEntradaYLaCamaraDeLaPartidaSonComoLasDelExe()
	{
		int tomadas = 0, paneos = 0, bordes = 0, repuestos = 0, k = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var g = c.GetProperty("datos");
			var p = Ints(g.GetProperty("pantalla"));
			var ui = new Interfaz { Animar = g.GetProperty("animar").GetInt32() != 0, AnchoPantalla = (short)p[0], AltoPantalla = (short)p[1] };
			var v = Ints(g.GetProperty("vista")); var m = Ints(g.GetProperty("mundo")); var ce = Ints(g.GetProperty("centro"));
			var cam = new Camara { Ancho = v[0], Alto = v[1], AnchoMundo = m[0], AltoMundo = m[1] };
			cam.Centrar((short)ce[0], (short)ce[1]);
			Assert.Equal(Ints(c.GetProperty("inicial")), Valores(cam));
			var bajo = new Button(ui, 0x33, 10, 10, 50, 20, null, 0, 0x400, 0, 6, 0, false, 0, 0, 0, 0, 0, 0);
			ui.Bajo = bajo;
			var d = new Entrada();
			var traza = new List<string>();
			ui.Traza = (id, s) => traza.Add($"{id}:{s}");
			int j = 0;
			foreach (var q in c.GetProperty("cuadros").EnumerateArray())
			{
				string donde = $"caso {k} cuadro {j}";
				var e = q.GetProperty("entrada");
				d.Estado = e.GetProperty("estado").GetInt32(); d.Banderas = (uint)e.GetProperty("banderas").GetInt32(); d.Editor = e.GetProperty("editor").GetInt32() != 0;
				ui.Foco = e.GetProperty("foco").GetBoolean() ? bajo : null;
				ui.Raton.X = (short)e.GetProperty("x").GetInt32(); ui.Raton.Y = (short)e.GetProperty("y").GetInt32(); ui.Raton.Palabra = (ushort)e.GetProperty("botones").GetInt32();
				d.Llamadas.Clear(); traza.Clear();
				int antes = d.Estado;
				var cx = cam.CentroX;
				EntradaPartida.Cuadro(ui, cam, d);
				Assert.True(q.GetProperty("llamadas").EnumerateArray().Select(l => string.Join(" ", Ints(l))).SequenceEqual(d.Llamadas), $"{donde}: llamadas");
				Assert.True(q.GetProperty("estado").GetInt32() == d.Estado, $"{donde}: estado");
				Assert.True(q.GetProperty("opciones").GetInt32() == d.OpcionesPartida, $"{donde}: opciones");
				Assert.True(q.GetProperty("cursor").GetInt32() == ui.Raton.Cursor, $"{donde}: cursor {q.GetProperty("cursor")} / {ui.Raton.Cursor}");
				Assert.True(Ints(q.GetProperty("camara")).SequenceEqual(Valores(cam)), $"{donde}: cámara");
				Assert.Equal(Ints(q.GetProperty("vel")), new int[] { cam.VelX, cam.VelY });
				if (antes != 0x100 && d.Estado == 0x100) tomadas++;
				if (antes >= 0x109 && antes <= 0x110 && !d.Editor && ui.Foco == null) paneos++;
				if (cam.VelX != 0 || cam.VelY != 0) bordes++;
				if (traza.Count > 0) repuestos++;
				j++;
			}
			k++;
		}
		Assert.True(tomadas > 200 && paneos > 50 && bordes > 200 && repuestos > 50, $"sin ejercer: {tomadas} tomadas, {paneos} paneos, {bordes} bordes, {repuestos} repuestos");
	}
}
