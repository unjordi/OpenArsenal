using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Proyectil contra el exe: datos/proyectil.json lo genera `herramientas/vista-capas.py <exe> proyectil … --casos 200 --semilla 13`
	// (FUN_00444bda sobre un objeto con la vtable del Missile y los campos al azar; anota los sprites y el contador +0x22 al terminar).
	public class VistaProyectilTests
	{
		sealed record Caso(int x, int y, int sprite, int color, int rumbo, int cuadro, int contador, int escalon, int ex, int ey, int ez, int estela,
			int contador_final, int[][] dibujados);

		[Fact]
		public void ElProyectilYSuEstelaSeDibujanComoElExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Vista", "datos", "proyectil.json")));
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => c.estela == 0);
			Assert.Contains(casos, c => c.estela != 0 && c.rumbo <= 8);
			Assert.Contains(casos, c => c.estela != 0 && c.rumbo > 8);
			Assert.Contains(casos, c => c.estela != 0 && c.contador == 3);
			foreach (var c in casos)
			{
				var p = VistaProyectil.Piezas(c.sprite, c.cuadro, c.x, c.y, c.color, c.rumbo, c.estela, c.contador, c.escalon, c.ex, c.ey, c.ez, out var sig);
				Assert.Equal(c.dibujados.Select(d => string.Join(",", d)), p.Select(q => $"{q.Frame},{q.X},{q.Y},{q.Color}"));
				Assert.Equal(c.contador_final, sig);
			}
		}

		sealed record CasoAlta(int x, int y, int sprite, int capa, int arma, int color, int rumbo, int cuadro, int contador, int escalon, int ex, int ey,
			int ez, int estela, int alt, int altura, bool con_sombra, Dictionary<string, int[]> cabeceras, int[] limites, int[] punto, JsonElement[][] dibujados);

		/// <summary>Cada cuadro el proyectil se da de alta en la vista: con la bandera 0x10 de su arma, su sombra en vuelo bajo él (desplazada un
		/// tercio de la altura) en la capa 3, y su cuerpo en su capa; cada uno solo si su cuadro toca la vista; lo dibujado (sombra, cuerpo y
		/// estela, relativo al punto proyectado) en el orden del exe.</summary>
		[Fact]
		public void LaSombraYElCuerpoDelProyectilEntranALaVistaComoEnElExe()
		{
			// datos/proyectil-alta.json: `vista-capas.py <exe> proyectil-alta … --casos 300 --semilla 11` (FUN_00444f8a y el cuadro con la vista
			// acotada y cabeceras al azar del sprite y del de la sombra; las demás, las del arnés: 10×10 con el ancla en la esquina)
			var casos = JsonSerializer.Deserialize<CasoAlta[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Vista", "datos", "proyectil-alta.json")));
			var visto = new Dictionary<string, int>();
			foreach (var c in casos)
			{
				bool EnVista(int f, int x, int y)
				{
					var h = c.cabeceras.TryGetValue(f.ToString(), out var v) ? v : new[] { 10, 10, 0, 0 };
					return VistaEdificio.EnVista((short)h[0], (short)h[1], (short)h[2], (short)h[3], (short)(c.punto[0] + x - c.x), (short)(c.punto[1] + y - c.y),
						(short)c.limites[0], (short)c.limites[1], (short)c.limites[2], (short)c.limites[3]);
				}
				var (sombra, cuerpo) = VistaProyectil.Alta(c.con_sombra, c.sprite, c.cuadro, c.x, c.y, c.alt, c.altura, EnVista);
				// lo encolado: la sombra (capa 3) y luego el cuerpo (su capa) entran por su y; el cuerpo dibuja su estela (FUN_00444bda)
				var piezas = new List<(int Capa, int Y, string[] Lineas)>();
				if (sombra is { } s)
					piezas.Add((s.Capa, s.Y - c.y, new[] { $"sombra,{s.Frame},{s.X - c.x},{s.Y - c.y}" }));
				if (cuerpo)
					piezas.Add((c.capa, 0, VistaProyectil.Piezas(c.sprite, c.cuadro, 0, 0, c.color, c.rumbo, c.estela, c.contador, c.escalon, c.ex, c.ey, c.ez, out _)
						.Select(q => $"{q.Frame},{q.X},{q.Y},{q.Color}").ToArray()));
				var orden = OrdenDeDibujo.Ordenar(piezas.Select(p => (p.Capa, p.Y)).ToArray());
				var remake = orden.SelectMany(i => piezas[i].Lineas);
				var exe = c.dibujados.Select(d => d[0].ValueKind == JsonValueKind.String
					? $"sombra,{d[1]},{d[2].GetInt32() - c.punto[0]},{d[3].GetInt32() - c.punto[1]}"
					: $"{d[0]},{d[1].GetInt32() - c.punto[0]},{d[2].GetInt32() - c.punto[1]},{d[3]}");
				Assert.Equal(exe, remake);
				if (c.con_sombra) visto[sombra != null ? "sombra" : "sombra fuera"] = visto.GetValueOrDefault(sombra != null ? "sombra" : "sombra fuera") + 1;
				else visto["arma sin sombra"] = visto.GetValueOrDefault("arma sin sombra") + 1;
				visto[cuerpo ? "cuerpo" : "cuerpo fuera"] = visto.GetValueOrDefault(cuerpo ? "cuerpo" : "cuerpo fuera") + 1;
				if (sombra != null && cuerpo) visto["los dos"] = visto.GetValueOrDefault("los dos") + 1;
			}
			Assert.True(new[] { "sombra", "sombra fuera", "arma sin sombra", "cuerpo", "cuerpo fuera", "los dos" }.All(v => visto.GetValueOrDefault(v) > 5),
				$"sin ejercer: {string.Join(", ", visto)}");
		}
	}
}
