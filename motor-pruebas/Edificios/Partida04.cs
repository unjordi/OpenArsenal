using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>La partida 04 del jugador (recursos/V2/partidas/partida04-unjordi.gam) con los roles de camión de la partida y los nombres
	/// del juego: el escenario de los bancos de edificio, el mismo que monta diferencial/partida_exe.py.</summary>
	static class Partida04
	{
		static string V2()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			return Path.Combine(raiz.FullName, "recursos", "V2");
		}

		public static Partida Cargar() =>
			new Partida(Escenario.Leer(Path.Combine(V2(), "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(V2(), "datos", "nombres")));

		/// <summary>Sin roles de camión ni nombres: la partida tal como la deja el archivo.</summary>
		public static Partida CargarDelArchivo() => new Partida(Escenario.Leer(Path.Combine(V2(), "partidas", "partida04-unjordi.gam")));
	}
}
