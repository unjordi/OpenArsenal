using System.Linq;
using OpenArsenal.Motor.Archivos;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Supr sobre la selección del editor (FUN_004743e6): las unidades quitadas salen de las listas sin correr un tick, así que la validación del escenario
	// (FUN_00433f69) deja de contarlas.
	public class QuitarSeleccionTests
	{
		[ConRecursosFact]
		public void LasUnidadesQuitadasDejanDeContarComoCedidasSinCorrerElTick()
		{
			var p = new Partida(Escenario.Leer(Gam()));
			var j = Enumerable.Range(0, 8).OrderByDescending(p.UnidadesCedidas).First();
			var antes = p.UnidadesCedidas(j);
			Assert.True(antes >= 3);
			var otros = Enumerable.Range(0, 8).Where(k => k != j).Select(p.UnidadesCedidas).ToArray();
			var elegidas = p.Tierra.Where(o => EsDe(p, o, j)).Take(3).ToList();
			Assert.Equal(3, elegidas.Count);

			p.QuitarSeleccion(elegidas);

			Assert.Equal(antes - 3, p.UnidadesCedidas(j));
			Assert.Equal(otros, Enumerable.Range(0, 8).Where(k => k != j).Select(p.UnidadesCedidas).ToArray());
		}

		static bool EsDe(Partida p, object o, int j) => o switch
		{
			Motor.Unidades.Camion c => (c.Cuerpo.DuenoOriginal & 0xff) == j,
			Motor.Unidades.Unidad u => (u.DuenoOriginal & 0xff) == j && Motor.Unidades.Unidad.DeTierra(u.Tipo),
			Motor.Unidades.Quieto { EsUnidad: true } q => (q.Dueno & 0xff) == j && Motor.Unidades.Unidad.DeTierra(q.Tipo) && (q.Tipo is < 39 or > 43),
			_ => false,
		};

		static string Gam()
		{
			for (var d = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
				if (System.IO.File.Exists(System.IO.Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
					return System.IO.Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam");
			Assert.Fail("falta recursos/V2");
			return null;
		}
	}
}
