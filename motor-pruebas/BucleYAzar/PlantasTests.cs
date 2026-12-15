using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// LISTA DE PLANTAS (DAT_004d6610) de la partida 04: 1300 plantas del archivo (FUN_00472b4a) que corren en cada tick tras los proyectiles
	// (FUN_004727f1: latido, crecer con D = 0xea6, sembrar, talar, morir). Valores leídos del exe (diferencial/prueba_plantas.py) tras 40
	// ticks: una planta nueva sembrada (1301), las sumas de su estado y la del terreno (el tile de la semilla nueva).
	public class PlantasTests
	{
		static Partida Partida04()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			return new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
		}

		static (int, uint, uint) Sumas(Partida p)
		{
			uint a1 = 0, a2 = 0, i = 0;
			foreach (var q in p.Plantas)
			{
				i++;
				a1 += i * (uint)(q.X | q.Y << 8 | (q.Etapa & 0xff) << 16 | (q.Cuadro & 0xff) << 24);
				a2 += i * (uint)((q.B1f & 0xff) | (q.Vaiven & 0xff) << 8 | (q.Espera & 0xffff) << 16);
			}

			return (p.Plantas.Count, a1, a2);
		}

		static uint SumaTerreno(Partida p)
		{
			uint s = 0, i = 0;
			foreach (var x in p.Mundo.Celdas)
				s += ++i * (uint)x;
			return s;
		}

		[ConRecursosFact]
		public void LasPlantasCrecenYSiembranComoElExe()
		{
			var p = Partida04();
			Assert.Equal((1300, 296990938u, 2613640043u), Sumas(p));   // cargadas como FUN_00472b4a
			for (var t = 0; t < 40; t++)
				p.Tick();
			Assert.Equal((1301, 4020565196u, 2287969066u), Sumas(p));
			Assert.Equal(1014212277u, SumaTerreno(p));
		}

		[ConRecursosFact]
		public void SinPlantasNadaCambia()
		{
			var p = Partida04();
			p.ConPlantas = false;
			for (var t = 0; t < 40; t++)
				p.Tick();
			Assert.Equal((1300, 296990938u), (Sumas(p).Item1, Sumas(p).Item2));
			Assert.Equal(1014097229u, SumaTerreno(p));
		}
	}
}
