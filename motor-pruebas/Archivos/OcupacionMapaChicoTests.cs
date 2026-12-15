using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Generador;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Un mapa que no es de 256 × 256: la rejilla de ids por celda del archivo (FUN_00459297) es fila mayor del ANCHO del mapa, y la celda empaquetada del
	// exe es x | y << 8.
	public class OcupacionMapaChicoTests
	{
		static string Partida04()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
			{
				var r = Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam");
				if (File.Exists(r))
					return r;
			}

			return null;
		}

		/// <summary>En un mapa de 100 × 80, la celda reservada en (90, 70) se guarda en el id 7090 (70 · 100 + 90) y al cargar el archivo vuelve a su celda.</summary>
		[ConRecursosFact]
		public void LaReservaDeUnMapaChicoSeGuardaYVuelveASuCelda()
		{
			var ruta = Partida04();
			Assert.NotNull(ruta);
			var esc = new Partida(Escenario.Leer(ruta)).EscenarioDeImagen(Pcx.Escribir(new byte[100 * 80], 100, 80, Pcx.PaletaDeBandas()));
			var p = new Partida(esc);
			Assert.Equal(100, p.Mundo.Ancho);
			var celda = 90 | 70 << 8;
			p.Ocupacion.Reservar(celda);

			var guardado = Escenario.Leer(p.GuardarEnCurso("Ana"));

			Assert.Equal(100 * 80, guardado.IdsObjeto.Length);
			Assert.Equal(0xffffffffu, guardado.IdsObjeto[70 * 100 + 90]);
			Assert.Equal(1, System.Linq.Enumerable.Count(guardado.IdsObjeto, v => v != 0));
			Assert.True(new Partida(guardado).Ocupacion.EsReserva(celda));
		}
	}
}
