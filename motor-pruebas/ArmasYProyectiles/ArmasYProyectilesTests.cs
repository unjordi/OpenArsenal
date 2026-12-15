using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Logica;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Banco modulo-motor/armas-y-proyectiles.
	// datos/proyectil-exe.json: CAPTURA=motor-pruebas/datos/proyectil-exe.json CAPTURA_CADA=25 diferencial/prueba_proyectil.py EXE 600
	// (FUN_004447fd / FUN_00444884 / FUN_00444fe7 del exe en Unicorn: por tick X Y restante sprite sprite2 rumbo vel cuadro altura escalón
	// y los efectos que pide, en el mundo toroidal de la partida 04, con las semillas del azar del exe y del rand() del CRT).
	// datos/area-exe.json: CAPTURA=motor-pruebas/datos/area-exe.json CAPTURA_CADA=30 diferencial/prueba_area.py EXE 1500 (FUN_0044520a: el
	// orden y el daño de los golpes de un impacto de área sobre unidades, edificios y las listas A y B, en un mundo toroidal de 64×64 celdas).
	public class ArmasYProyectilesTests
	{
		sealed record Caso(int arma, string nombre, int[] origen, int[] blanco, int semilla, int crt, bool fragmento, int dato, string[] ticks);
		sealed record Captura(int ancho, int alto, Caso[] casos);

		static Captura Leer()
		{
			var d = new DirectoryInfo(AppContext.BaseDirectory);
			while (!File.Exists(Path.Combine(d.FullName, "motor-pruebas", "datos", "proyectil-exe.json")))
				d = d.Parent;
			return JsonSerializer.Deserialize<Captura>(File.ReadAllText(Path.Combine(d.FullName, "motor-pruebas", "datos", "proyectil-exe.json")));
		}

		static IEnumerable<string> Vuelo(Captura c, Caso k)
		{
			var azar = new AzarExe(k.semilla);
			var crt = new RandCrt((uint)k.crt);
			var efectos = new List<string>();
			void Ef(Proyectil.Efecto e) => efectos.Add($"{e.Tipo},{e.X},{e.Y},{e.Capa}");
			var arma = Datos.Armas.Proyectil(k.arma);
			var p = k.fragmento
				? Proyectil.Fragmento(arma, k.origen[0], k.origen[1], k.dato, azar, Ef, c.ancho, c.alto, crt)
				: Proyectil.Disparar(arma, k.origen[0], k.origen[1], k.blanco[0], k.blanco[1], azar, Ef, c.ancho, c.alto);
			string Linea() => $"{p.X} {p.Y} {p.Restante} {p.Sprite} {p.Sprite2} {p.Rumbo} {p.Vel} {p.Cuadro} {p.Altura} {p.Escalon} | {string.Join(" ", efectos)}".Trim();
			yield return Linea();
			for (var t = 0; t < 2000 && !p.Llego; t++)
			{
				efectos.Clear();
				p.Paso(crt, Ef);
				yield return Linea();
			}
		}

		/// <summary>Un disparo, un fragmento de muerte y su vuelo, tick a tick, son los del exe: posición, recorrido que falta, sprites, rumbo,
		/// velocidad, cuadro, altura del arco, escalón y los efectos (estela, lanzamiento) en cada pulso, con casos que cruzan el borde del mundo.</summary>
		[Fact]
		public void ElVueloDeCadaProyectilEsElDelExe()
		{
			var c = Leer();
			Assert.NotEmpty(c.casos);
			Assert.Contains(c.casos, k => k.fragmento);
			Assert.Contains(c.casos, k => !k.fragmento);
			Assert.True(c.casos.Select(k => k.arma).Distinct().Count() >= 10, "pocas armas distintas en la captura");
			Assert.Contains(c.casos, k => k.ticks.Any(l => l.Split('|')[1].Trim().Length > 0));   // alguno pide efectos
			foreach (var k in c.casos)
			{
				var mio = Vuelo(c, k).ToArray();
				Assert.True(mio.SequenceEqual(k.ticks), $"arma {k.arma} ({k.nombre}) {k.origen[0]},{k.origen[1]}→{k.blanco[0]},{k.blanco[1]}: "
					+ $"primer tick distinto {Array.FindIndex(mio.Zip(k.ticks, (a, b) => a != b).ToArray(), x => x)} (exe {k.ticks.Length} ticks, remake {mio.Length})");
			}
		}

		sealed record CasoArea(int arma, int[] impacto, int ancho, int alto, JsonElement[] objetos, string golpes);

		/// <summary>Un impacto de área golpea a las mismas unidades, edificios (uno por celda) y listas, en el mismo orden y con el mismo daño que el exe.</summary>
		[Fact]
		public void ElDanioDeAreaGolpeaComoElExe()
		{
			var d = new DirectoryInfo(AppContext.BaseDirectory);
			while (!File.Exists(Path.Combine(d.FullName, "motor-pruebas", "datos", "area-exe.json")))
				d = d.Parent;
			var casos = JsonSerializer.Deserialize<CasoArea[]>(File.ReadAllText(Path.Combine(d.FullName, "motor-pruebas", "datos", "area-exe.json")));
			Assert.True(casos.Length >= 15);
			Assert.Contains(casos, c => c.golpes.Contains("m:"));
			foreach (var c in casos)
			{
				int w = c.ancho, h = c.alto;
				var tok = c.objetos.Select(x => x.ToString()).ToArray();
				var objs = new List<(string Clase, int Px, int Py)>();
				var rejilla = new int?[w * h];
				var listaA = new List<object>();
				var listaB = new List<object>();
				for (var i = 0; i < tok.Length;)
				{
					var cl = tok[i];
					if (cl == "e")
					{
						int cx = int.Parse(tok[i + 2]), cy = int.Parse(tok[i + 3]), n = int.Parse(tok[i + 4]);
						for (var dy = 0; dy < n; dy++)
							for (var dx = 0; dx < n; dx++)
								rejilla[(cy + dy) % h * w + (cx + dx) % w] = objs.Count;
						objs.Add(("e", 0, 0));
						i += 5;
						continue;
					}

					int ux = int.Parse(tok[i + 2]), uy = int.Parse(tok[i + 3]);
					if (cl == "u")
						rejilla[uy / 24 % h * w + ux / 24 % w] = objs.Count;
					else
						(cl == "A" ? listaA : listaB).Add(objs.Count);
					objs.Add((cl, ux, uy));
					i += 4;
				}

				var r = Datos.Armas.Registro[c.arma];
				var golpes = new List<string>();
				var mundo = new Logica.Unidades.DanioArea.Mundo<object>
				{
					AnchoCeldas = w, AltoCeldas = h, AnchoPx = w * 24, AltoPx = h * 24,
					EnCelda = (x, y) => rejilla[y * w + x] is { } o ? o : null,
					EsUnidad = o => objs[(int)o].Clase != "e",
					Posicion = o => (objs[(int)o].Px, objs[(int)o].Py),
					ListaA = listaA, ListaB = listaB,
				};
				Logica.Unidades.DanioArea.Aplicar(c.impacto[0], c.impacto[1], c.arma, r[0xb], (short)(r[8] | r[9] << 8), r[0x1a], mundo,
					(o, dmg) => golpes.Add($"{o}:{dmg}"), o => golpes.Add($"m:{o}"));
				Assert.True(string.Join(" ", golpes) == c.golpes, $"arma {c.arma} en {c.impacto[0]},{c.impacto[1]}: exe «{c.golpes}», remake «{string.Join(" ", golpes)}»");
			}
		}
	}
}
