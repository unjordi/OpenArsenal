using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	// datos/cursor-mapa.json: `seleccion-exe.py cursor-mapa … --casos 600 --semilla 5`: FUN_004739d8 real con la selección, el grupo activo,
	// los dominios, la rejilla, la capa de zonas y el agua profunda del caso; la celda del ratón, el ocupante y el sumergido de cada celda
	// enganchados, y la vslot 0x194 de los objetos reemplazada por un cursor y unas elegidas al azar (anotados). El remake corre
	// GruposDeControl.CursorDelMapa con un IMapaCursor que lee lo mismo y repite esas 0x194.
	public class CursorMapaTests
	{
		sealed class Objeto : ISeleccionable
		{
			public int Tipo { get; init; }
			public byte Grupo { get; set; } = GruposDeControl.Ninguno;
			public bool Marcada { get; set; }
			public byte Dueno { get; init; }
			public bool EsUnidad { get; init; }
		}

		sealed record Llamada(int objeto, int cursor_antes, uint[] posibles, uint[] elegidas_antes, int cursor, uint[] elegidas);
		sealed record Caso(int[] tipos, int[] duenos, int[] unidad, int[] marcadas, int[] seleccion, int? grupo, int[] miembros, int activo,
			uint[][] dominios, uint[] tipos_sel, int[] rejilla, int[] zonas, uint[] agua, int?[] ocupantes, int[] sumergidos, int[] celda,
			int opciones, int[] marco, int[] raton, int teclas, bool reunion, int? enfocada, int? punto, int? cursor, int bajo, int celda_raton,
			uint[] elegidas_despues, int[] marcadas_despues, Llamada[] llamadas);

		static ulong U(uint[] v) => v[0] | (ulong)v[1] << 32;

		sealed class Mapa : IMapaCursor
		{
			public Caso C;
			public Objeto[] Obs;
			public int Siguiente;
			public int Palabra(int x, int y) => C.rejilla[(y & 15) * 16 + (x & 15)];
			public ISeleccionable Ocupante(int x, int y) => C.ocupantes[y * 16 + x] is int i && i >= 0 ? Obs[i] : null;
			public bool AguaProfunda(int tile) => (C.agua[tile >> 5] >> (tile & 31) & 1) != 0;
			public ISeleccionable Sumergido(int x, int y) => C.sumergidos[y * 16 + x] >= 0 ? Obs[C.sumergidos[y * 16 + x]] : null;
			public int PuntoReunion(ISeleccionable o) => C.punto.Value;
			public bool MismaZona(int a, int b) => (byte)C.zonas[(a >> 8 & 15) * 16 + (a & 15)] == (byte)C.zonas[(b >> 8 & 15) * 16 + (b & 15)];

			public void SobreObjeto(ISeleccionable o, ref byte cursor, ulong posibles, ref ulong elegidas)
			{
				var l = C.llamadas[Siguiente++];
				Assert.Equal(l.objeto, System.Array.IndexOf(Obs, o));
				Assert.Equal(l.cursor_antes, cursor);
				Assert.Equal(U(l.posibles), posibles);
				Assert.Equal(U(l.elegidas_antes), elegidas);
				cursor = (byte)l.cursor;
				elegidas = U(l.elegidas);
			}
		}

		/// <summary>Moviendo el ratón sobre el mapa, el cursor, el objeto bajo el ratón, las órdenes elegidas y las marcas de la selección son
		/// los del exe: sobre el minimapa, poniendo el punto de reunión, con Shift/Ctrl y grupo activo, sin objeto con y sin formación, y
		/// sobre un objeto (su 0x194).</summary>
		[Fact]
		public void ElCursorDelMapaEsElDelExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Seleccion", "datos", "cursor-mapa.json")));
			Assert.NotEmpty(casos);
			foreach (var cur in new[] { 0xd, 0x2f, 5, 0x22, 0x23, 8, 0x2a, 0x28, 0x29, 0xb })
				Assert.Contains(casos, c => c.cursor == cur && c.llamadas.Length == 0);
			Assert.Contains(casos, c => c.llamadas.Length == 1);
			Assert.Contains(casos, c => c.bajo >= 0 && c.ocupantes[c.celda[1] * 16 + c.celda[0]] == -1);   // el sumergido
			for (var n = 0; n < casos.Length; n++)
			{
				var c = casos[n];
				var obs = c.tipos.Select((t, i) => new Objeto { Tipo = t, Dueno = (byte)c.duenos[i], EsUnidad = c.unidad[i] != 0, Marcada = c.marcadas[i] != 0 }).ToArray();
				byte? puesto = null;
				var g = new GruposDeControl { JugadorLocal = 2, PonerCursor = k => puesto = k };
				for (var d = 0; d < 3; d++)
					g.Dominios[d] = U(c.dominios[d]);
				foreach (var i in c.seleccion)
					g.Seleccion.Add(obs[i]);
				g.TiposSeleccion = U(c.tipos_sel);
				if (c.grupo is int k)
				{
					foreach (var i in c.miembros)
						g.Miembros[k].Add(obs[i]);
					g.Recalcular(k);
				}
				g.Activo = (byte)c.activo;
				g.Enfocada = c.enfocada is int e ? obs[e] : null;
				var mapa = new Mapa { C = c, Obs = obs };
				var encima = Minimapa.RatonEncima(c.opciones, new Minimapa.Marco(c.marco[0], c.marco[1], c.marco[2], c.marco[3], 0, 0),
					c.raton[0] & 0xffff, c.raton[1] & 0xffff);
				g.CursorDelMapa(encima, (c.celda[0], c.celda[1]), c.reunion, c.teclas, mapa);
				Assert.True(c.cursor == puesto, $"caso {n}: cursor exe {c.cursor} remake {puesto}");
				Assert.Equal(c.llamadas.Length, mapa.Siguiente);
				if (encima || c.reunion && c.enfocada != null)
					continue;
				Assert.True(c.bajo == (g.BajoRaton == null ? -1 : System.Array.IndexOf(obs, g.BajoRaton)), $"caso {n}: bajo el ratón");
				Assert.Equal(c.celda_raton, g.CeldaRaton);
				Assert.True(U(c.elegidas_despues) == g.Elegidas, $"caso {n}: elegidas");
				Assert.Equal(c.marcadas_despues, obs.Select(o => o.Marcada ? 1 : 0).ToArray());
			}
		}
	}
}
