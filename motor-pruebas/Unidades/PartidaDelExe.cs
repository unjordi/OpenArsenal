using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>La partida 04 de recursos/V2 tal como la cargan los diferenciales del exe, para los bancos de unidades (los llaman pruebas [ConRecursosFact]).</summary>
	static class PartidaDelExe
	{
		public static string V2()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
				if (File.Exists(Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
					return Path.Combine(d.FullName, "recursos", "V2");
			throw new FileNotFoundException("falta recursos/V2 (submódulo privado)");
		}

		public static string Raiz() => Path.GetDirectoryName(Path.GetDirectoryName(V2()));

		/// <summary>La partida 04 con los roles de camión del arnés; <paramref name="corren"/> = los ids que corren (null = los que corre la partida por omisión).</summary>
		public static Partida Cargar(uint[] corren = null)
		{
			var v2 = V2();
			return new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")), corren);
		}

		/// <summary>Dos unidades creadas con FUN_0041adfe en celdas contiguas, en guerra y cada una con la otra en el enlace 0 (el escenario de prueba_duelo.py).</summary>
		public static (Partida, Unidad, Unidad) Duelo(int tipoA = 9, int tipoB = 8, int celdaA = 13 | 8 << 8, int duenoA = 4, int duenoB = 3)
		{
			var p = Cargar();
			var a = ((IPartidaFabrica)p).CrearUnidad(tipoA, duenoA, duenoA, celdaA, 0);
			var b = ((IPartidaFabrica)p).CrearUnidad(tipoB, duenoB, duenoB, celdaA + 2, 0);
			p.Diplomacia[duenoB * 8 + duenoA] |= 2;
			p.Diplomacia[duenoA * 8 + duenoB] |= 2;
			a.Trabajos.Enlazar(0, b.Movil);
			b.Trabajos.Enlazar(0, a.Movil);
			return (p, a, b);
		}

		/// <summary>La partida 04 con una orden del jugador al empezar el tick 5.</summary>
		public static Partida ConOrden(System.Action<Partida> orden, uint[] corren = null)
		{
			var p = Cargar(corren);
			var t = 0;
			p.AlEmpezarTick = () =>
			{
				if (t++ == 5)
					orden(p);
			};
			return p;
		}
	}
}
