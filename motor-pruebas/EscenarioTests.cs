using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenArsenal.Motor.Archivos;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// El cargador del Motor contra el lector de referencia (herramientas/escenario-jugadores.py → docs/escenarios-*.csv) en los 25
	// escenarios "ARSENAL 2.0" del submódulo privado recursos/V2/mapas, y la partida 04 (.gam).
	public class EscenarioTests
	{
		static string Raiz()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
				if (File.Exists(Path.Combine(d.FullName, "docs", "escenarios-jugadores.csv")) && Directory.Exists(Path.Combine(d.FullName, "recursos", "V2", "mapas")) &&
					Directory.EnumerateFiles(Path.Combine(d.FullName, "recursos", "V2", "mapas"), "*.agf").Any())
					return d.FullName;
			Assert.Fail("faltan recursos/V2/mapas (submódulo privado) o docs/escenarios-*.csv");
			return null;
		}

		static List<string[]> Csv(string ruta)
		{
			var filas = new List<string[]>();
			foreach (var linea in File.ReadLines(ruta).Skip(1))
			{
				var campos = new List<string>();
				var sb = new StringBuilder();
				var comillas = false;
				foreach (var c in linea)
				{
					if (c == '"')
						comillas = !comillas;
					else if (c == ',' && !comillas)
					{
						campos.Add(sb.ToString());
						sb.Clear();
					}
					else
						sb.Append(c);
				}

				campos.Add(sb.ToString());
				filas.Add(campos.ToArray());
			}

			return filas;
		}

		static Dictionary<string, Escenario> Escenarios20(string raiz) =>
			Directory.EnumerateFiles(Path.Combine(raiz, "recursos", "V2", "mapas"), "*.agf")
				.Where(f => Encoding.ASCII.GetString(File.ReadAllBytes(f), 0, 12) == "ARSENAL 2.0\0")
				.ToDictionary(f => Path.GetFileNameWithoutExtension(f), f => Escenario.Leer(f));

		static string Pos(int p) => p == 0xffff ? "" : $"{p & 0xff},{p >> 8}";

		static string Bits(ulong v) => string.Join(";", Enumerable.Range(0, 46).Where(i => (v >> i & 1) != 0));

		[ConRecursosFact]
		public void LeeLos25EscenariosEnteros()
		{
			var es = Escenarios20(Raiz());
			Assert.Equal(25, es.Count);
			Assert.All(es.Values, e =>
			{
				Assert.True(e.Diplomacia.Length == 64);
				Assert.Equal(228, e.FirmaFinal);   // bloque final que el cargador no lee (docs/formatos.md)
			});
		}

		[ConRecursosFact]
		public void JugadoresYPlanesComoLaReferencia()
		{
			var raiz = Raiz();
			var es = Escenarios20(raiz);
			var filas = Csv(Path.Combine(raiz, "docs", "escenarios-jugadores.csv")).Where(f => es.ContainsKey(f[0])).ToList();
			Assert.Equal(25 * 8, filas.Count);
			foreach (var f in filas)
			{
				var j = es[f[0]].Jugadores[int.Parse(f[1])];
				var e = es[f[0]];
				Assert.Equal(new[] { f[2], f[3], f[4], f[5], f[7], f[8], f[9], f[10], f[11], f[12], f[13], f[15], f[16], f[17], f[18], f[19], f[20] },
					new[] { $"{j.Presente}", $"{j.Cpu}", $"{j.Color}", $"{j.Nacion}", $"{j.Comandante}", j.Nacionalidad, j.Nombre, $"{j.Finanzas}",
						$"{j.Metal}", $"{j.Combustible}", $"{j.B3c[2]}", j.Ciudad, Pos(j.CiudadPos), $"{j.Plan.Count}", $"{j.Lista2.Count}",
						Bits(e.Investigable[j.Indice]), Bits(e.Investigado[j.Indice]) });
			}

			var planes = Csv(Path.Combine(raiz, "docs", "escenarios-planes.csv")).Where(f => es.ContainsKey(f[0])).ToList();
			Assert.Equal(es.Values.Sum(e => e.Jugadores.Sum(j => j.Plan.Count)), planes.Count);
			foreach (var f in planes)
			{
				var p = es[f[0]].Jugadores[int.Parse(f[1])].Plan[int.Parse(f[2])];
				Assert.Equal((f[3], f[4], f[5]), ($"{p.Tipo}", $"{p.Variante}", Pos(p.Pos)));
			}
		}

		[ConRecursosFact]
		public void EdificiosYUnidadesComoLaReferencia()
		{
			var raiz = Raiz();
			var es = Escenarios20(raiz);
			var edif = Csv(Path.Combine(raiz, "docs", "escenarios-edificios.csv"));
			Assert.Equal(es.Values.Sum(e => e.Edificios.Count), edif.Count);
			foreach (var (mapa, filas) in edif.GroupBy(f => f[0]).Select(g => (g.Key, g.ToList())))
				Assert.Equal(filas.Select(f => string.Join(",", f.Skip(1))),
					es[mapa].Edificios.Select(e => $"{e.Tipo},{e.Dueno},{e.X},{e.Y},{e.Px},{e.Py},{e.Sprite},{e.B48},{e.B49},{e.Extra}"));

			var unid = Csv(Path.Combine(raiz, "docs", "escenarios-unidades.csv"));
			Assert.Equal(es.Values.Sum(e => e.Unidades.Count), unid.Count);
			foreach (var (mapa, filas) in unid.GroupBy(f => f[0]).Select(g => (g.Key, g.ToList())))
				Assert.Equal(filas.Select(f => string.Join(",", f.Skip(1))),
					es[mapa].Unidades.Select(u => $"{u.Lista},{u.Tipo},{u.Dueno},{u.X},{u.Y},{u.Px},{u.Py},{u.Sprite}"));
		}

		[ConRecursosFact]
		public void PartidaGuardadaConGruposYMisiles()
		{
			var raiz = Raiz();
			var p = Escenario.Leer(Path.Combine(raiz, "recursos", "V2", "partidas", "partida04-unjordi.gam"));
			var grupos = Csv(Path.Combine(raiz, "docs", "escenarios-grupos.csv")).Where(f => f[0] == "partida04-unjordi").ToList();
			var mios = p.Edificios.Where(e => e.Tipo == 14).ToList();
			Assert.Equal(grupos.Count, mios.Count);
			Assert.Equal(grupos.Select(f => (f[1], f[2], f[3], f[4], f[8], f[9])),
				mios.Select(e => ($"{e.Dueno}", $"{e.X}", $"{e.Y}", $"{e.Miembros.Count}", $"{e.Reunion[0] & 0xff}", $"{e.Reunion[0] >> 8}")));
			Assert.Equal(16, p.Misiles.Length);
			Assert.Equal(1300, p.Arboles.Count);
			Assert.All(Enumerable.Range(0, 8), i => Assert.True((p.Diplomacia[9 * i] & 1) != 0));   // cada uno aliado de sí mismo
		}

		// Los camiones de la partida 04 traen su pila de trabajos (cima primero) y sus enlaces por id: rol 8 = una mina, rol 10 = una fundición.
		[ConRecursosFact]
		public void CamionesDeLaPartidaEnlazadosASuMinaYFundicion()
		{
			var e = Escenario.Leer(Path.Combine(Raiz(), "recursos", "V2", "partidas", "partida04-unjordi.gam"));
			var porId = e.Edificios.GroupBy(b => b.Id).ToDictionary(g => g.Key, g => g.First());
			var camiones = e.Unidades.Where(u => u.Tipo == 1).ToList();
			Assert.Equal(27, camiones.Count);
			var conCiclo = camiones.Where(u => u.Trabajos.Count > 0 && u.Trabajos[^1] == 0x29).ToList();
			Assert.NotEmpty(conCiclo);
			foreach (var u in conCiclo)
			{
				var mina = u.Enlaces.Single(x => x.Rol == 8).Id;
				var fundicion = u.Enlaces.Single(x => x.Rol == 10).Id;
				Assert.Equal(12, porId[mina].Tipo);
				Assert.Equal(2, porId[fundicion].Tipo);
			}
		}
	}
}
