using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Árbol contra el exe: datos/arbol.json lo genera `herramientas/vista-capas.py <exe> arbol` (FUN_004724e0 con FUN_0046fbad anotada y
	// la vslot 0x18 FUN_0046fd07 con el blit de sombra anotado, sobre árboles creados con FUN_004721cb y base/cuadro/px al azar).
	public class ArbolTests
	{
		sealed record Caso(int @base, int cuadro, int x, int y, int[][] encolados, int sombra);

		[Fact]
		public void LaPlantaDibujaSuSombraYEncolaCopaYTroncoComoElExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "arbol.json")));
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => c.cuadro != 1);
			foreach (var c in casos)
			{
				var p = Arbol.Piezas(c.x, c.y, c.@base, c.cuadro);
				Assert.Equal(new SpriteEnCapa(Arbol.Capa, c.sombra, c.x, c.y, true), p[0]);
				Assert.Equal(c.encolados.Select(e => string.Join(",", e)),
					p.Skip(1).Select(s => $"{s.Frame},{s.X},{s.Y},{s.Capa}"));
				Assert.All(p.Skip(1), s => Assert.False(s.Sombra));
			}
		}

		sealed record CasoRecorte(int @base, int cuadro, int x, int y, Dictionary<string, int[]> cabeceras, int[] limites, int[] punto,
			JsonElement[][] dibujados);

		/// <summary>La planta que asoma al borde de la vista (FUN_004724e0 con FUN_0046fb19 / FUN_0046fbad): sin la sombra en la vista no
		/// se dibuja nada, sin la copa solo la sombra, y el tronco solo si la copa y él tocan la vista; lo dibujado y su orden, iguales al
		/// exe.</summary>
		[Fact]
		public void LaPlantaAlBordeDeLaVistaSeRecortaComoEnElExe()
		{
			// datos/arbol-recorte.json: `vista-capas.py <exe> arbol-recorte --casos 300 --semilla 3` (cabeceras de la sombra, el tronco y la
			// copa y bordes de la vista al azar alrededor del punto proyectado)
			var casos = JsonSerializer.Deserialize<CasoRecorte[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "arbol-recorte.json")));
			var visto = new Dictionary<int, int>();
			foreach (var c in casos)
			{
				bool EnVista(int f, int x, int y)
				{
					var h = c.cabeceras[f.ToString()];
					return VistaEdificio.EnVista((short)h[0], (short)h[1], (short)h[2], (short)h[3], (short)(c.punto[0] + x - c.x),
						(short)(c.punto[1] + y - c.y), (short)c.limites[0], (short)c.limites[1], (short)c.limites[2], (short)c.limites[3]);
				}
				var piezas = Arbol.Piezas(c.x, c.y, c.@base, c.cuadro, EnVista);
				var orden = OrdenDeDibujo.Ordenar(piezas.Select(p => (p.Capa, p.Y)).ToArray());
				var remake = orden.Select(i => piezas[i]).Select(p => p.Sombra ? $"sombra {p.Frame}" : $"{p.Frame}");
				var exe = c.dibujados.Select(d => d[0].ValueKind == JsonValueKind.String ? $"sombra {d[1].GetInt32()}" : $"{d[0].GetInt32()}");
				Assert.Equal(exe, remake);
				visto[piezas.Count] = visto.GetValueOrDefault(piezas.Count) + 1;
			}
			Assert.True(Enumerable.Range(0, 4).All(n => visto.GetValueOrDefault(n) > 20), $"sin ejercer: {string.Join(", ", visto)}");
		}

		/// <summary>La planta nace en la capa que trae su raíz en el archivo (byte +9, FUN_00468ec6, tras los 2 bytes de FUN_004542bb): la de
		/// todas las plantas de los escenarios 2.0 y de la partida 04 es <see cref="Arbol.Capa"/>.</summary>
		[ConRecursosFact]
		public void LasPlantasDeLosArchivosNacenEnLaCapaDelArbol()
		{
			var v2 = Recursos.V2();
			var archivos = Directory.EnumerateFiles(Path.Combine(v2, "mapas"), "*.agf")
				.Where(f => System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(f), 0, 12) == "ARSENAL 2.0\0")
				.Append(Path.Combine(v2, "partidas", "partida04-unjordi.gam")).ToList();
			var plantas = archivos.SelectMany(f => Motor.Archivos.Escenario.Leer(f).Arboles).ToList();
			Assert.True(archivos.Count > 20 && plantas.Count > 1000, $"{archivos.Count} archivos, {plantas.Count} plantas");
			Assert.All(plantas, a => Assert.Equal(Arbol.Capa, a.Raiz[3]));
		}

		sealed record CasoLista(int[][] plantas, JsonElement[][] dibujados);

		/// <summary>Las plantas de la lista se dibujan en el orden del exe: cada una encola sus piezas en el orden de la lista (FUN_00472832) y el
		/// cuadro las dibuja por capa e y.</summary>
		[Fact]
		public void LasPlantasDeLaListaSeDibujanEnElOrdenDelExe()
		{
			// datos/arboles.json: `vista-capas.py <exe> arboles … --casos 30 --semilla 4` (1–40 plantas en la lista, con empates de y)
			var casos = JsonSerializer.Deserialize<CasoLista[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "arboles.json")));
			Assert.True(casos.Count(c => c.plantas.Length > 10) > 10);
			foreach (var c in casos)
			{
				var piezas = Arbol.PiezasDeTodas(c.plantas.Select(p => (p[0], p[1], p[2], p[3]))).Select(t => t.Pieza).ToList();
				var orden = OrdenDeDibujo.Ordenar(piezas.Select(p => (p.Capa, p.Y)).ToArray());
				var remake = orden.Select(i => piezas[i]).Select(p => p.Sombra ? $"sombra {p.Frame}" : $"{p.Frame}");
				var exe = c.dibujados.Select(d => d[0].ValueKind == JsonValueKind.String ? $"sombra {d[1].GetInt32()}" : $"{d[0].GetInt32()}");
				Assert.Equal(exe, remake);
			}
		}
	}
}
