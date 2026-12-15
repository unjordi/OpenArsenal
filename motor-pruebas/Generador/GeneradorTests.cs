using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Banco «Generador de escenarios» (motor/Generador y PartidaGenerador): optimización de campamentos y partida generada (herramientas/cierre-pasos.py --banco generador).
	public class GeneradorTests
	{
		/// <summary>Generar y optimizar los campamentos de un mapa de 128×128 no sale del arreglo de la capa de costes: la esquina que fija la 0x2c4 queda
		/// dentro del mapa (el exe, medido sobre este mapa, solo mide esquinas con x, y &lt; 128).</summary>
		[ConRecursosFact]
		public void OptimizarEnUnMapaDe128NoSaleDelArreglo()
		{
			var d = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (d != null && !Directory.Exists(Path.Combine(d.FullName, "recursos", "V2", "mapas")))
				d = d.Parent;
			if (d == null)
				return;   // sin el submódulo privado recursos/
			var ruta = Directory.GetFiles(Path.Combine(d.FullName, "recursos", "V2"), "a b c.agf", SearchOption.AllDirectories);
			if (ruta.Length == 0)
				return;
			var p = new Partida(Escenario.Leer(ruta[0]));
			Assert.Equal((128, 128), (p.Mundo.Ancho, p.Mundo.Alto));
			p.GenerarCampamentosDelGenerador(2, 24, new int[8]);
			p.OptimizarCampamentosDelGenerador(24);
			foreach (var e in p.Edificios)
				Assert.True(e.X < 128 && e.Y < 128, $"{e.Tipo} en {e.X},{e.Y}");
		}
	

		[ConRecursosFact]
		public void LaRejillaGuardadaLlevaElIdDelEdificioActivadoSinIdEnSuObjeto()
		{
			var p = new Partida(Escenario.Leer(Gam()));
			var ed = new Motor.Unidades.Edificio(0, 95, 81) { Dueno = 2, DuenoOriginal = 2, Id = 9000 };
			p.ActivarEdificio(ed, false, true);
			Assert.Equal(0u, ((Motor.Unidades.Quieto)ed.Objeto).Id);

			var e = p.ComoEscenario();
			var n = ed.Huella;
			var mascara = Datos.Edificios.Mascara(0, 0);
			var celdas = 0;
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
					if (mascara[j * n + i] != 0)
					{
						Assert.Equal(9000u, e.IdsObjeto[(81 + j) * e.Ancho + 95 + i]);
						celdas++;
					}

			Assert.True(celdas > 0);
		}

		static string Gam()
		{
			for (var d = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
				if (System.IO.File.Exists(System.IO.Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
					return System.IO.Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam");
			throw new System.IO.FileNotFoundException("[Generador] falta recursos/V2 (submódulo privado)");
		}
	
	}
}
