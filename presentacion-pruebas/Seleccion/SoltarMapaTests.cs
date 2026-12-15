using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	// datos/soltar-mapa.json: `seleccion-exe.py soltar-mapa … --casos 1200 --semilla 7`: FUN_00474b6d real con opciones, pincel, generado, teclas,
	// botones, jugador local, finanzas, costo, baldosa y enfocada (vslot 0x5c) al azar; lo que hace (generado, edificio nuevo, mina, aviso,
	// baldosa, PutMedia, orden de obra, terminar de colocar, deseleccionar, cursor del mapa, cursor, rearmar) anotado en orden, y la vslot
	// 0x5c de cada unidad y edificio. El remake: GruposDeControl.SoltarEnMapa.
	public class SoltarMapaTests
	{
		sealed record Caso(int opciones, int pincel, int generado, int teclas, int botones, int local, long finanzas, int costo, int baldosa, uint huella,
			int[] celda, int[] raton, bool enfocada, bool constructor, int pincel_despues, JsonElement[][] llamadas);

		sealed record Constructores_(int[] unidades, int[] edificios);

		sealed record Datos(Constructores_ constructores, Caso[] casos);

		sealed class Enfocada : ISeleccionable
		{
			public readonly List<string> L;
			public Enfocada(List<string> l, bool constructor) { L = l; Constructor = constructor; }
			public int Tipo => 0;
			public byte Grupo { get; set; } = GruposDeControl.Ninguno;
			public bool Marcada { get; set; }
			public byte Dueno => 0;
			public bool EsUnidad => true;
			public bool Constructor { get; }
			public void Recuadro() => L.Add("rearmar");
		}

		sealed class Acciones : ISoltarMapa
		{
			readonly Caso c;
			public readonly List<string> L;
			public Acciones(Caso c, List<string> l) { this.c = c; L = l; }
			public void AplicarGenerado() => L.Add("generado");
			public int Celda(out int x, out int y) { x = (short)c.celda[1]; y = (short)c.celda[2]; return c.celda[0]; }
			public object CrearEdificio(int tipo, int dueno, int x, int y) { L.Add($"crear {tipo} {dueno} {dueno} {x} {y}"); return this; }
			public int Huella(object e) { L.Add("huella"); return (int)c.huella; }
			public void RestaurarMina(int x, int y, int huella) => L.Add($"mina {x} {y} {(uint)huella}");
			public void CrearPutMedia() => L.Add("putmedia");
			public (int X, int Y) CeldaDelRaton() => ((short)c.raton[0], (short)c.raton[1]);
			public void PonerBaldosa(int x, int y) => L.Add($"baldosa {x} {y} {c.baldosa}");
			public void Aviso(int clase, int jugador, int mensaje, int argumento) => L.Add($"aviso {clase} {jugador} {mensaje} {argumento}");
			public void CursorDelMapa() => L.Add("cursor-mapa");
		}

		static Datos Cargar() => JsonSerializer.Deserialize<Datos>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Seleccion", "datos", "soltar-mapa.json")));

		/// <summary>Soltar el ratón sobre el mapa hace lo mismo que en el exe en el editor (edificio, mina, pincel, generado) y en la partida
		/// (el bulldozer coloca con fondos o avisa sin ellos; el resto termina de colocar y rearma el recuadro).</summary>
		[Fact]
		public void SoltarElRatonSobreElMapaEsComoElExe()
		{
			var casos = Cargar().casos;
			Assert.NotEmpty(casos);
			string Texto(JsonElement[] l)
			{
				var t = l.Select(x => x.ToString()).ToList();
				if (t[0] == "baldosa")
				{
					t.RemoveAt(1);
				}
				return string.Join(" ", t);
			}

			foreach (var a in new[] { "generado", "crear", "huella", "mina", "putmedia", "baldosa", "aviso", "obra", "terminar", "deseleccionar", "cursor-mapa", "rearmar" })
				Assert.Contains(casos, c => c.llamadas.Any(l => l[0].GetString() == a));
			Assert.Contains(casos, c => c.llamadas.Any(l => l[0].GetString() == "cursor" && l[1].GetInt32() == 0));
			Assert.Contains(casos, c => c.pincel != 0 && c.pincel_despues == 0);
			for (var n = 0; n < casos.Length; n++)
			{
				var c = casos[n];
				var log = new List<string>();
				var g = new GruposDeControl
				{
					Colocando = (c.opciones & 1) != 0, Editor = (c.opciones & 8) != 0,
					PonerCursor = v => log.Add($"cursor {v}"), MostrarMinimapa = () => log.Add("terminar"), OrdenDeObraPorRed = (t, x, y) => log.Add("obra"),
					CerrarMenu = () => log.Add("deseleccionar"),
				};
				if (c.enfocada)
					g.Enfocada = new Enfocada(log, c.constructor);
				var pincel = c.pincel != 0;
				g.SoltarEnMapa(c.teclas, c.botones, c.generado != 0, ref pincel, c.local, (uint)c.finanzas, _ => c.costo, new Acciones(c, log));
				var exe = c.llamadas.Select(Texto).ToList();
				Assert.True(exe.SequenceEqual(log), $"caso {n} (opciones 0x{c.opciones:x}, botones 0x{c.botones:x}): exe [{string.Join(", ", exe)}] · remake [{string.Join(", ", log)}]");
				Assert.Equal(c.pincel_despues != 0, pincel);
			}
		}

		/// <summary>Solo el bulldozer (unidad 0) es constructor, como la vslot 0x5c de las 53 unidades y los 15 edificios del exe.</summary>
		[Fact]
		public void SoloElBulldozerEsConstructorComoElExe()
		{
			var k = Cargar().constructores;
			Assert.NotEmpty(k.unidades);
			Assert.NotEmpty(k.edificios);
			for (var t = 0; t < k.unidades.Length; t++)
				Assert.Equal(k.unidades[t] != 0, Constructores.De(true, t));
			for (var t = 0; t < k.edificios.Length; t++)
				Assert.Equal(k.edificios[t] != 0, Constructores.De(false, t));
			Assert.Single(k.unidades, v => v != 0);
		}
	}
}
