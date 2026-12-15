using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	// Formación del jugador (comandos 0x2a mover / 0x29 girar → FUN_00422bb9) con unidades del dueño 2 que corren, al empezar el tick 5
	// (diferencial: CORREN=1144,1604,1545,2005 ORDEN=5,0x2a,1144:1604:1545:2005,34655 y CORREN=2035,2115,2012,2080
	// ORDEN=5,0x29,2035:2115:2012:2080,8824 prueba_partida_todos.py). Valores medidos en el exe con partida_exe.py: el líder es el de más
	// fuerza (+0x31 |= 0x20); todos quedan con GoGroup (6), la variable 2 = su puesto (bytes cambiados) y la 0x1c = el rumbo, y van a su
	// puesto y giran.
	public class FormacionTests
	{
		static (Partida, System.Func<uint, Unidad>) Formar(uint[] ids, int celda, int comando)
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Archivos.Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")), ids);
			var t = 0;
			p.AlEmpezarTick = () =>
			{
				if (t++ == 5)
					p.OrdenFormacion(ids.Select(i => p.PorId(i)).ToList(), celda, comando);
			};
			return (p, id => p.Unidades.Find(x => x.Id == id));
		}

		static void Ver(Unidad u, int var2, bool lider)
		{
			Assert.Equal(new[] { 6 }, u.Trabajos.Pila());
			Assert.Equal((var2, 8), (u.Trabajos.Leer(2), u.Trabajos.Leer(0x1c)));
			Assert.Equal(lider, ((int)u.Movil.Banderas & 0x2000) != 0);
		}

		[ConRecursosFact]
		public void MoverEnFormacionComoElExe()
		{
			var (p, U) = Formar(new uint[] { 1144, 1604, 1545, 2005 }, 95 | 135 << 8, 0x2a);
			for (var t = 0; t < 6; t++)
				p.Tick();
			Ver(U(1144), 23437, false);
			Ver(U(1604), 23690, false);
			Ver(U(1545), 23692, false);
			Ver(U(2005), 23435, true);
			for (var t = 6; t < 80; t++)
				p.Tick();
			Assert.Equal((86 | 132 << 8, 11), (U(1144).Movil.Celda, U(1144).Movil.Rumbo));
			Assert.Equal((87 | 136 << 8, 11), (U(1604).Movil.Celda, U(1604).Movil.Rumbo));
			Assert.Equal(0, p.FronteraOrdenes);
		}

		// 0x47c de GoGroup en las clases de servicio (diferencial: CORREN=2428,2413,2399,1135,1067
		// ORDEN=5,0x2a,2428:2413:2399:1135:1067,25710;5,0x2a,1470:1457,36442): el camión 1470 y el Gas Truck 1135 llegan a su puesto y
		// quedan ociosos (+0x33 |= 2), el 1135 sin la variable 2; ninguna cae en frontera.
		[ConRecursosFact]
		public void GoGroupDeLasClasesDeServicioComoElExe()
		{
			var ids = new uint[] { 2428, 2413, 2399, 1135, 1067 };
			var (p, U) = Formar(ids, 110 | 100 << 8, 0x2a);
			var t5 = 0;
			p.AlEmpezarTick += () =>
			{
				if (t5++ == 5)
					p.OrdenFormacion(new[] { p.PorId(1470), p.PorId(1457) }, 90 | 142 << 8, 0x2a);
			};
			for (var t = 0; t < 300; t++)
				p.Tick();
			var c1470 = p.Camiones.Find(c => c.Id == 1470).Cuerpo;
			Assert.Equal((90 | 142 << 8, 0x2000000), (c1470.Movil.Celda, (int)c1470.Movil.Banderas & 0x2000000));
			Assert.Equal((105 | 96 << 8, 0, true), (U(1135).Movil.Celda, (int)U(1135).Movil.Banderas & 0x2000000, U(1135).Trabajos.TryLeer(2, out _)));
			Assert.Equal(0, p.FronteraCombate);
		}

		[ConRecursosFact]
		public void GirarEnFormacionComoElExe()
		{
			var (p, U) = Formar(new uint[] { 2035, 2115, 2012, 2080 }, 120 | 34 << 8, 0x29);
			for (var t = 0; t < 6; t++)
				p.Tick();
			Ver(U(2035), 27940, false);
			Ver(U(2115), 28193, false);
			Ver(U(2012), 27938, true);
			Ver(U(2080), 28195, false);
			for (var t = 6; t < 80; t++)
				p.Tick();
			Assert.Equal((109 | 34 << 8, 8), (U(2012).Movil.Celda, U(2012).Movil.Rumbo));
			Assert.Equal((110 | 33 << 8, 8), (U(2115).Movil.Celda, U(2115).Movil.Rumbo));
		}
	}
}
