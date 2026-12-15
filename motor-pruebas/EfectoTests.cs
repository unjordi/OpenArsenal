using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Efectos;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Efectos (FUN_00446558, FUN_00446073, FUN_004461ea, FUN_00446280); comparados con el exe en diferencial/prueba_efecto.py
	// y, los de la partida 04, en prueba_partida_todos.py.
	public class EfectoTests
	{
		[Fact]
		public void VaivenRecorreIdaYVueltaYSeDetiene()
		{
			// parte 0x4b (sprites 424–431, ritmo 2): 8 cuadros × 2 − 1 = 15 pasos, uno cada 3 ticks
			var lista = new List<Efecto>();
			var e = Efecto.Crear(lista, 0x4b, 1, 0, 0, 0, Efecto.Relativo | Efecto.Vaiven, 0, 3072, 3072);
			Assert.Equal(424, e.Sprite);
			var pasos = new List<int>();
			for (var t = 0; t < 60; t++)
			{
				var antes = e.Sprite;
				Efecto.TickLista(lista, 3072, 3072);
				if (e.Sprite != antes)
					pasos.Add(e.Sprite);
			}

			Assert.Equal(new[] { 425, 426, 427, 428, 429, 430, 431, 430, 429, 428, 427, 426, 425, 424, 425 }, pasos);
			Assert.Equal(0, e.Banderas & Efecto.Animando);
			Assert.Single(lista);   // sin Desechable se queda
		}

		[Fact]
		public void SiempreNoTerminaYDesechableSeQuitaAlTerminar()
		{
			var lista = new List<Efecto>();
			var bucle = Efecto.Crear(lista, 0x59, 0, 0, 0, 0, Efecto.Relativo | Efecto.Siempre, 0, 3072, 3072);
			var una = Efecto.Crear(lista, 0x4b, 1, 0, 0, 0, Efecto.Relativo | Efecto.Desechable, 0, 3072, 3072);
			Assert.Same(una, lista[0]);   // al frente
			for (var t = 0; t < 500; t++)
				Efecto.TickLista(lista, 3072, 3072);
			Assert.Equal(new[] { bucle }, lista);
			Assert.NotEqual(0, bucle.Banderas & Efecto.Animando);
		}

		[Fact]
		public void SinRelativoLaPosicionSeEnvuelve()
		{
			var lista = new List<Efecto>();
			var e = Efecto.Crear(lista, 0x72, 1, -5, 3100, 0, 0, 0, 3072, 3072);
			Assert.Equal((3067, 28), (e.X, e.Y));
			Assert.Equal((3072, 0), (Efecto.Envolver(3072, 3072), Efecto.Envolver(0, 3072)));   // el borde exacto no se envuelve
		}

		[ConRecursosFact]
		public void EfectosDeLaPartidaComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var esc = Escenario.Leer(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam"));
			Assert.True(esc.Efectos.All(b => Efecto.Leer(b).Escribir().SequenceEqual(b)));
			var p = new Partida(esc);
			Assert.Equal(122, p.EfectosGlobales.Count);
			for (var t = 0; t < 30; t++)
				p.Tick();
			Assert.Equal(CuentaA30, p.EfectosGlobales.Count);
			for (var t = 30; t < 100; t++)
				p.Tick();
			Assert.Equal(CuentaA100, p.EfectosGlobales.Count);
			// los 7 humos 0x40 de las descargas de los camiones y los 34 de la destrucción por el fuego del búnker 2326 (tick 51: 29 del 0x72,
			// 0x74, 0x75 y 0x7a; con las plantas y la 0x1a8 de las minas), el primero en (3944, 4580)
			Assert.Equal(7, p.EfectosGlobales.Count(e => e.Tipo == 0x40));
			Assert.Equal((2016, 3192), (p.EfectosGlobales.First(e => e.Tipo == 0x40).X, p.EfectosGlobales.First(e => e.Tipo == 0x40).Y));
			Assert.Equal((0x72, 3944, 4580), (p.EfectosGlobales[0].Tipo, p.EfectosGlobales[0].X, p.EfectosGlobales[0].Y));
		}

		const int CuentaA30 = 59, CuentaA100 = 61;   // el exe, en partida_exe.py (con sus efectos sin neutralizar)
	}
}
