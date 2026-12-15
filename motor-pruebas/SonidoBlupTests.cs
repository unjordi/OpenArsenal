using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Cableado de la bolsa del {blup} (FUN_004647b0) a la partida: con el rand() del CRT de la Partida en la semilla del primer caso de
	// presentacion-pruebas/Sonido/datos/blup.json (`herramientas/sonido-exe.py <exe> blup`), sus ids salen en el orden del exe. La regla de la
	// bolsa se prueba completa en logica-pruebas/BolsaSonidosTests.
	public class SonidoBlupTests
	{
		[ConRecursosFact]
		public void ElBlupSacaLosSonidosDelExe()
		{
			var ids = new[] { 23, 24, 26, 28, 29, 25, 22, 27, 26, 25, 27, 29, 28, 23, 22, 24, 24, 29, 27 };   // el primer caso de blup.json (semilla 577090037)
			var p = Cargar();
			p.Crt.Semilla = 577090037u;
			Assert.Equal(ids, Enumerable.Range(0, ids.Length).Select(_ => p.SonidoBlup()).ToArray());
		}

		static Partida Cargar()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			return new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
		}
	}
}
