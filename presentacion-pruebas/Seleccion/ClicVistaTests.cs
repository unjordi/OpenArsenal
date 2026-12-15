using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	// datos/clic-vista.json: `seleccion-exe.py clic-vista … --casos 800 --semilla 6`: FUN_004748de real con opciones, botones, teclas, cursor,
	// marco del minimapa, ratón y mundo al azar; lo que hace (brochas, soltar, alternar, recuadro, órdenes, punto de reunión, deseleccionar,
	// cursor, centrar y mover el ratón con sus argumentos, cerrar el menú) anotado en orden. El remake: GruposDeControl.ClicEnVista.
	public class ClicVistaTests
	{
		sealed record Caso(int opciones, bool ocupado, int teclas, int botones, bool sin_ordenes, int cursor_antes, bool conservar, int[] marco,
			int[] mundo, int[] raton, JsonElement[][] llamadas);

		sealed class Acciones : IClicVista
		{
			public readonly List<string> L = new();
			public void Brocha(bool primera) => L.Add(primera ? "brocha1" : "brocha2");
			public void Soltar() => L.Add("soltar");
			public void Alternar(int botones) => L.Add($"alternar {botones}");
			public void EmpezarRecuadro() => L.Add("empezar");
			public void ArrastrarRecuadro() => L.Add("arrastrar");
			public void Ordenes() => L.Add("ordenes");
			public void PonerReunion() => L.Add("reunion");
			public void Deseleccionar() => L.Add("deseleccionar");
			public void Cursor(byte c) => L.Add($"cursor {c}");
			public void Centrar(int x, int y) => L.Add($"centrar {x} {y}");
			public void MoverRaton(int x, int y) => L.Add($"mover {x} {y}");
			public void CerrarMenu() => L.Add("cerrar");
		}

		/// <summary>Un clic sobre el mapa hace lo mismo que en el exe según el cursor y los botones: nada al colocar o sin órdenes, las brochas
		/// del editor, soltar, deseleccionar, el recuadro, las órdenes (y deseleccionar o no), alternar, el punto de reunión y el minimapa
		/// (centrar, con el ratón envuelto a su marco).</summary>
		[Fact]
		public void ElClicSobreLaVistaEsElDelExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Seleccion", "datos", "clic-vista.json")));
			Assert.NotEmpty(casos);
			string Texto(JsonElement[] l) => string.Join(" ", l.Select(x => x.ToString()));
			foreach (var a in new[] { "brocha1", "brocha2", "soltar", "alternar", "empezar", "arrastrar", "ordenes", "reunion", "deseleccionar", "centrar", "mover", "cerrar" })
				Assert.Contains(casos, c => c.llamadas.Any(l => l[0].GetString() == a));
			Assert.Contains(casos, c => c.llamadas.Any(l => l[0].GetString() == "ordenes") && c.llamadas.All(l => l[0].GetString() != "deseleccionar"));
			for (var n = 0; n < casos.Length; n++)
			{
				var c = casos[n];
				var g = new GruposDeControl { Colocando = (c.opciones & 1) != 0, Editor = (c.opciones & 8) != 0 };
				var a = new Acciones();
				g.ClicEnVista(c.teclas, c.botones, c.cursor_antes, c.ocupado, c.sin_ordenes, c.conservar,
					new Minimapa.Marco(c.marco[0], c.marco[1], c.marco[2], c.marco[3], c.marco[4], c.marco[5]), c.raton[0], c.raton[1], c.mundo[0], c.mundo[1], a);
				var exe = c.llamadas.Select(Texto).ToList();
				Assert.True(exe.SequenceEqual(a.L), $"caso {n} (cursor {c.cursor_antes}, botones 0x{c.botones:x}): exe [{string.Join(", ", exe)}] · remake [{string.Join(", ", a.L)}]");
			}
		}
	}
}
