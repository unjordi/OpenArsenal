using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Logica.Interfaz;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	// datos/cursor.json: `seleccion-exe.py cursor … --casos 3000 --semilla 3`: la vslot 0x194 real de unidades y edificios del exe con dueño,
	// marcada, disparando, Shift/Ctrl, guerra, órdenes posibles, elegidas al entrar y los conjuntos de clase al azar; ¿dañado? (0x16c)
	// enganchada y ¿unidad? (0x24) / ¿en tierra? (0x2c) reales, anotados. El remake compone Logica.Interfaz.Cursores por la vslot de la clase.
	public class CursorSobreObjetoTests
	{
		sealed record Caso(int tipo, int edificio, uint vslot, int propio, int marcada, int disparando, int shift, int guerra, int danado,
			int unidad, int entierra, uint[][] conjuntos, uint[] posibles, uint[] elegidas, int cursor_antes, int cursor, uint[] elegidas_despues);

		static HashSet<int> Bits(uint[] v) =>
			new(Enumerable.Range(0, 64).Where(b => (v[b >> 5] >> (b & 31) & 1) != 0));

		static uint[] Palabras(IEnumerable<int> s)
		{
			var v = new uint[2];
			foreach (var b in s)
				v[b >> 5] |= 1u << (b & 31);
			return v;
		}

		static (int Cursor, uint[] Elegidas) Remake(Caso c)
		{
			var pos = Bits(c.posibles);
			var ele = Bits(c.elegidas);
			var (cb8, b90, c08) = (Bits(c.conjuntos[0]), Bits(c.conjuntos[1]), Bits(c.conjuntos[2]));
			var cursor = c.cursor_antes;
			bool propio = c.propio != 0, marcada = c.marcada != 0;
			int Base() => Cursores.Base(propio, c.unidad != 0, c.shift != 0, marcada, c.guerra != 0, pos, ele, cb8);
			void Edificio()
			{
				if (!Cursores.Reparar(pos, c.danado != 0, propio, ele, ref cursor))
					cursor = Base();
			}
			void Unidad()
			{
				cursor = Base();
				Cursores.SobrePropia(ref cursor, marcada, c.entierra != 0, pos, ele);
			}
			void Especial(int orden, bool disparando)
			{
				var e = Cursores.OrdenEspecial(propio, disparando, pos.Contains, orden);
				if (e is { } x)
				{
					ele.Clear();
					ele.Add(x.Orden);
					cursor = x.Cursor;
				}
				else
					cursor = Base();
			}
			switch (c.vslot)
			{
				case 0x45576f: cursor = Base(); break;
				case 0x40c344: Edificio(); break;
				case 0x40c3b8: Edificio(); Cursores.LimitarOrdenes(9, Cursores.CursorNoPuede, ref cursor, pos, b90, ele); break;
				case 0x40d822: Edificio(); Cursores.LimitarOrdenes(9, Cursores.CursorNoPuede, ref cursor, pos, c08, ele); break;
				case 0x40c4de: Edificio(); Cursores.Fundicion(ref cursor, pos, ele); break;
				case 0x40cfbe: Edificio(); Cursores.Refineria(ref cursor, pos, ele, b90, c08); break;
				case 0x40da6f: Edificio(); Cursores.Aerodromo(ref cursor, pos, ele); break;
				case 0x40df8f: Cursores.PlataformaOMina(ref cursor, pos, ele, Cursores.RepararPlataforma, Cursores.OrdenTanquero, c.danado != 0, cb8); break;
				case 0x40e27f: Cursores.PlataformaOMina(ref cursor, pos, ele, Cursores.RepararMina, Cursores.OrdenCamion, c.danado != 0, cb8); break;
				case 0x461cf2:
					if (Cursores.OrdenHQ(c.guerra != 0, pos.Contains) is { } h)
					{
						ele.Add(h.Orden);
						cursor = h.Cursor;
					}
					else
						Edificio();
					break;
				case 0x42c55c: Unidad(); break;
				case 0x466a73: Unidad(); Cursores.LimitarOrdenes(6, Cursores.CursorNoCabe, ref cursor, pos, b90, ele, !marcada); break;
				case 0x4664c0:
					Unidad();
					if (cursor == 6 && !marcada)
					{
						ele.Clear();
						ele.UnionWith(Cursores.OrdenesPortaaviones);
						Cursores.LimitarOrdenes(6, 0xe, ref cursor, pos, pos, ele);
					}
					break;
				case 0x404c9e: Especial(0xf, c.disparando != 0); break;
				case 0x416e5d: Especial(0x11, false); break;
				case 0x47156b: Especial(0x10, false); break;
				default: Assert.Fail($"vslot 0x{c.vslot:x} sin composición en el remake"); break;
			}
			return ((byte)cursor, Palabras(ele));
		}

		/// <summary>El cursor y las órdenes elegidas sobre un objeto son los del exe para cada clase (vslot 0x194).</summary>
		[Fact]
		public void ElCursorSobreUnObjetoEsElDelExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "datos", "cursor.json")));
			Assert.NotEmpty(casos);
			// cada clase y cada salida de cursor del exe están en los casos
			Assert.Equal(16, casos.Select(c => c.vslot).Distinct().Count());
			foreach (var cur in new[] { 6, 7, 9, 10, 0x11, 0x12, 0x13, 0x14, 0x16, 0x22, 0x23, 0x24, 0x26, 0x27 })
				Assert.Contains(casos, c => c.cursor == cur);
			foreach (var c in casos)
			{
				var (cursor, ele) = Remake(c);
				Assert.True(cursor == c.cursor && ele.SequenceEqual(c.elegidas_despues),
					$"tipo {c.tipo} vslot 0x{c.vslot:x}: exe {c.cursor} [{string.Join(",", c.elegidas_despues)}] · remake {cursor} [{string.Join(",", ele)}]");
			}
		}
	}
}
