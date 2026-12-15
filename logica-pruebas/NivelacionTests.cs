using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Logica.Construccion;
using OpenArsenal.Logica.Terreno;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class NivelacionTests
	{
		// FUN_00432b90 contra el exe: datos/zona-nivelada.json lo vuelca `VOLCAR=logica-pruebas/datos/zona-nivelada.json python3 diferencial/prueba_zona_nivelada.py $EXE`
		// ([x0, y0, x1, y1, [[x, y, palabra de la rejilla]…], resultado del exe]).
		/// <summary>Una zona está nivelada si ninguna de sus celdas es construible (bit 0x800) con un tile distinto del pasto, como el exe; incluye rectángulos
		/// de una celda y vacíos.</summary>
		[Fact]
		public void LaZonaNiveladaEsLaDelExe()
		{
			var casos = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement[][]>(System.IO.File.ReadAllText(System.IO.Path.Combine(System.AppContext.BaseDirectory, "datos", "zona-nivelada.json")));
			Assert.NotEmpty(casos);
			foreach (var c in casos)
			{
				var rej = c[4].EnumerateArray().ToDictionary(v => (v[0].GetInt32(), v[1].GetInt32()), v => v[2].GetInt32());
				var exe = c[5].GetInt32() != 0;
				Assert.True(Nivelacion.ZonaNivelada(c[0].GetInt32(), c[1].GetInt32(), c[2].GetInt32(), c[3].GetInt32(), (x, y) => rej.TryGetValue((x, y), out var w) ? w : 0) == exe,
					$"({c[0]},{c[1]})-({c[2]},{c[3]}): exe {exe}");
			}

			Assert.Contains(casos, c => c[5].GetInt32() == 0);
			Assert.Contains(casos, c => c[5].GetInt32() != 0 && c[4].GetArrayLength() > 1);
			Assert.Contains(casos, c => c[2].GetInt32() < c[0].GetInt32() || c[3].GetInt32() < c[1].GetInt32());   // rectángulo vacío
		}

		// FUN_0040fea8 contra el exe: datos/nivelacion-paso.json lo vuelca `VOLCAR=logica-pruebas/datos/nivelacion-paso.json python3
		// diferencial/prueba_nivelacion_paso.py $EXE` ([cx, cy, índice guardado, [[x, y] celdas erodibles], ¿hallada?, índice donde la halló]).
		/// <summary>El paso de nivelación busca desde el índice guardado hacia dentro de la espiral y, si no, con el índice siguiente: halla la misma celda que el
		/// exe, deja guardado el índice anterior y termina si la espiral se agota.</summary>
		[Fact]
		public void ElPasoDeNivelacionBuscaComoElExe()
		{
			var casos = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement[][]>(System.IO.File.ReadAllText(
				System.IO.Path.Combine(System.AppContext.BaseDirectory, "datos", "nivelacion-paso.json")));
			Assert.NotEmpty(casos);
			foreach (var c in casos)
			{
				int cx = c[0].GetInt32(), cy = c[1].GetInt32(), i0 = c[2].GetInt32(), k = c[5].GetInt32();
				var ero = c[3].EnumerateArray().Select(v => (v[0].GetInt32(), v[1].GetInt32())).ToHashSet();
				var indice = i0;
				var accion = Nivelacion.Paso(false, ref indice, cx, cy, (-1, -1), (x, y) => ero.Contains((x, y)), Id, out var meta);
				if (c[4].GetInt32() == 0)
				{
					Assert.True(accion == Nivelacion.Accion.Terminar, $"({cx},{cy}) desde {i0}: el exe no halla celda");
					continue;
				}

				Assert.True(accion != Nivelacion.Accion.Terminar, $"({cx},{cy}) desde {i0}: el exe la halla en {k}");
				Assert.Equal((cx + Espiral.Celdas[k].X, cy + Espiral.Celdas[k].Y), meta);
				Assert.Equal(k >= 1 ? k - 1 : i0, indice);
				var otra = i0;   // ya sobre la celda hallada: la baja en vez de rodar
				Assert.Equal(Nivelacion.Accion.BajarAqui, Nivelacion.Paso(false, ref otra, cx, cy, meta, (x, y) => ero.Contains((x, y)), Id, out _));
				Assert.Equal(indice, otra);
				otra = i0;
				Assert.Equal(Nivelacion.Accion.Terminar, Nivelacion.Paso(true, ref otra, cx, cy, meta, (x, y) => ero.Contains((x, y)), Id, out _));   // nivelada: termina
			}

			Assert.Contains(casos, c => c[4].GetInt32() == 0);
			Assert.Contains(casos, c => c[4].GetInt32() != 0 && c[5].GetInt32() > c[2].GetInt32());   // tuvo que probar con el índice siguiente
			Assert.Contains(casos, c => c[4].GetInt32() != 0 && c[5].GetInt32() == c[2].GetInt32());
			Assert.Contains(casos, c => c[4].GetInt32() != 0 && c[5].GetInt32() == 0);
		}

		static (int, int) Id((int X, int Y) c) => c;
	}
}
