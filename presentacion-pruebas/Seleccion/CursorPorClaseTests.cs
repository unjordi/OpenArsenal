using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	// datos/cursor-clase.json: `seleccion-exe.py cursor-clase … --casos 4000 --semilla 7`: la vslot 0x194 real de cada unidad (0–54) y edificio (0–14)
	// del exe con dueño, marcada, disparando, Shift/Ctrl, guerra, ¿dañado? (0x16c), órdenes posibles y elegidas al azar y los tres conjuntos de clase
	// (0x4c8cb8, 0x4c8b90, 0x4c8c08) como los arma FUN_0041b3d6. El remake elige la cadena por el tipo del objeto (CursorPorClase.SobreObjeto).
	public class CursorPorClaseTests
	{
		sealed record Caso(int tipo, int edificio, uint vslot, int propio, int marcada, int disparando, int shift, int guerra, int danado,
			int unidad, int entierra, uint[][] conjuntos, uint[] posibles, uint[] elegidas, int cursor_antes, int cursor, uint[] elegidas_despues);

		sealed record Datos(int[][] conjuntos, Caso[] casos);

		sealed class Objeto : ISeleccionable
		{
			public int Tipo { get; init; }
			public byte Grupo { get; set; } = GruposDeControl.Ninguno;
			public bool Marcada { get; set; }
			public byte Dueno { get; init; }
			public bool EsUnidad { get; init; }
			public bool EsEdificio { get; init; }
			public bool Disparando { get; init; }
			public bool EnTierra { get; init; }
			public bool NecesitaReparar { get; init; }
		}

		sealed class Contexto : IContextoCursor
		{
			public byte Local => 2;
			public bool Guerra(int dueno) => Enemigos;
			public bool Shift { get; init; }
			public bool Enemigos;
		}

		static ulong U(uint[] v) => v[0] | (ulong)v[1] << 32;

		static ulong Mascara(IEnumerable<int> t) => t.Aggregate(0UL, (m, b) => m | 1UL << b);

		/// <summary>Sobre un objeto, el cursor y las órdenes elegidas son los del exe para cada clase de unidad y edificio, con los conjuntos de
		/// clase de la partida; y esos conjuntos son los que arma el exe.</summary>
		[Fact]
		public void ElCursorPorClaseEsElDelExe()
		{
			var d = JsonSerializer.Deserialize<Datos>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Seleccion", "datos", "cursor-clase.json")));
			Assert.NotEmpty(d.casos);
			Assert.Equal(Mascara(d.conjuntos[0]), Mascara(CursorPorClase.Armados));
			Assert.Equal(Mascara(d.conjuntos[1]), Mascara(CursorPorClase.Tierra));
			Assert.Equal(Mascara(d.conjuntos[2]), Mascara(CursorPorClase.Mar));
			// cada clase del exe (vslot) y cada cursor de salida están en los casos
			Assert.Equal(16, d.casos.Select(c => c.vslot).Distinct().Count());
			foreach (var cur in new[] { 6, 7, 9, 10, 0x11, 0x12, 0x13, 0x14, 0x16, 0x22, 0x23, 0x24, 0x26, 0x27 })
				Assert.Contains(d.casos, c => c.cursor == cur);
			foreach (var (c, n) in d.casos.Select((c, n) => (c, n)))
			{
				var o = new Objeto
				{
					Tipo = c.tipo, Dueno = (byte)(c.propio != 0 ? 2 : 3), EsUnidad = c.unidad != 0, EsEdificio = c.edificio != 0, Marcada = c.marcada != 0,
					Disparando = c.disparando != 0, EnTierra = c.entierra != 0, NecesitaReparar = c.danado != 0
				};
				var cursor = (byte)c.cursor_antes;
				var ele = U(c.elegidas);
				CursorPorClase.SobreObjeto(o, new Contexto { Shift = c.shift != 0, Enemigos = c.guerra != 0 }, ref cursor, U(c.posibles), ref ele);
				Assert.True(cursor == c.cursor && ele == U(c.elegidas_despues),
					$"caso {n}: {(c.edificio != 0 ? "edificio" : "unidad")} {c.tipo} vslot 0x{c.vslot:x}: exe {c.cursor} {U(c.elegidas_despues):x} · remake {cursor} {ele:x}");
			}
		}
	}
}
