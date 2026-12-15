using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.SeleccionDelJugador;

using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	// datos/colocar.json: `seleccion-exe.py colocar … --casos 300 --semilla 4` (FUN_00458c93 directa; la vslot 0x19c del bulldozer con
	// trabajo y variable 0xb al azar; FUN_00456493 con y sin enfocada; las llamadas a cursor, red, cerrar menú y recuadro anotadas).
	public class ColocarTests
	{
		sealed record Caso(string op, int arg, int trabajo, int? var0b, int[] antes, long[] despues, JsonElement[][] llamadas, int pendiente = 0, int capturado = 0,
			int pendiente_despues = 0);

		sealed class Enfocada : ISeleccionable
		{
			public List<string> Llamadas;
			public int Tipo => 0;
			public byte Grupo { get; set; } = 0xff;
			public bool Marcada { get; set; }
			public void Recuadro() => Llamadas.Add("recuadro");
		}

		/// <summary>Empezar a colocar, el encargo de obra del bulldozer y la tecla del menú dejan el modo, el prototipo en mano, el minimapa y las
		/// llamadas del exe.</summary>
		[Fact]
		public void ColocarYElEncargoDeObraSonLosDelExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Seleccion", "datos", "colocar.json")));
			// el bulldozer con su variable ya en ese tipo (vuelve el minimapa), con trabajo (orden por red) y la tecla con y sin enfocada
			Assert.Contains(casos, c => c.op == "bulldozer" && c.var0b == c.arg);
			Assert.Contains(casos, c => c.op == "bulldozer" && c.trabajo != 0);
			Assert.Contains(casos, c => c.op == "tecla" && c.arg == 1);
			Assert.Contains(casos, c => c.op == "tecla" && c.arg == 0);
			// el editor: con y sin mapa generado pendiente, y el botón de edificio con y sin el botón capturado
			Assert.Contains(casos, c => c.op == "editar" && c.pendiente == 1 && c.llamadas.Any(l => l[0].GetString() == "f434ffc"));
			Assert.Contains(casos, c => c.op == "editar" && c.pendiente == 0);
			Assert.Contains(casos, c => c.op == "boton" && c.capturado == 1 && c.pendiente == 1 && c.llamadas.Any(l => l[0].GetString() == "f4320d1"));
			Assert.Contains(casos, c => c.op == "boton" && c.capturado == 0);
			foreach (var c in casos)
			{
				var llamadas = new List<string>();
				int opciones = c.antes[0], minimapa = c.antes[1];
				var g = new GruposDeControl
				{
					Colocando = (opciones & 1) != 0, Opcion2 = (opciones & 2) != 0, Editor = (opciones & 8) != 0,
					PonerCursor = k => llamadas.Add($"cursor {k}"), OcultarMinimapa = () => minimapa = Presentacion.Vista.Minimapa.Ocultar(minimapa),
					MostrarMinimapa = () => minimapa = Presentacion.Vista.Minimapa.Mostrar(minimapa), OrdenDeObraPorRed = (t, x, y) => llamadas.Add("red"),
					CerrarMenu = () => llamadas.Add("cerrar"),
				};
				var editor = new EditorDelMapa.AccionesEditor(g)
				{
					GeneradoPendiente = c.pendiente != 0,
					Fuera = (f, a) => { llamadas.Add(a.Length == 0 ? $"f{f:x}" : $"f{f:x} {string.Join(",", a)}"); return 0; },
				};
				switch (c.op)
				{
					case "editar": editor.Empezar((byte)c.arg); Assert.Equal(c.pendiente_despues != 0, editor.GeneradoPendiente); break;
					case "boton":
						editor.EmpezarDelBoton(c.capturado != 0 ? new OpenArsenal.Presentacion.Widgets.Button(new OpenArsenal.Presentacion.Widgets.Interfaz(), 0x6c, 0, 0, 1, 1, null, (ushort)c.arg, 0, 0, 7, 0, false, 0, 0, 0, 0, 0, 0) : null);
						Assert.Equal(c.pendiente_despues != 0, editor.GeneradoPendiente);
						break;
					case "colocar": g.EmpezarColocar(c.arg); break;
					case "bulldozer": g.EncargoDeObra(c.trabajo, c.var0b, c.arg); break;
					case "tecla": g.Enfocada = c.arg != 0 ? new Enfocada { Llamadas = llamadas } : null; g.RearmarRecuadro(); break;
				}
				var exe = c.llamadas.Select(l => l.Length > 1 ? $"{l[0].GetString()} {l[1]}" : l[0].GetString());
				Assert.Equal(exe, llamadas);
				var opcionesRemake = (opciones & ~0xb) | (g.Colocando ? 1 : 0) | (g.Opcion2 ? 2 : 0) | (g.Editor ? 8 : 0);
				Assert.Equal(c.despues[0], opcionesRemake);
				Assert.Equal(c.despues[1], g.EnMano < 0 ? 0 : 0x7000 + g.EnMano);   // la tabla de prototipos del arnés lleva 0x7000 + tipo
				Assert.Equal(c.despues[2], minimapa);
			}
		}
	}
}
