using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// TANQUERO 19 del archivo que corre (diferencial: TANQUEROS=1628 prueba_partida_todos.py): el 1628 del dueño 2 llega a la plataforma 27
	// (GoDest con la pila 1, 0x2a, 0x1a, 0x2c, 0x29) y la carga (0x2a = FUN_00466276): +1000 cada 11 ticks (espera 10, la recarga del arma
	// 0x31) hasta 7000; con 8000 > 7999 saca el trabajo y va a la refinería (GoBack → GoDest). Valores medidos en el exe con partida_exe.py.
	public class GasTruckTanqueroTests
	{
		static Partida Partida()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			return new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")), new uint[] { 1628 });
		}

		[ConRecursosFact]
		public void ElTanqueroCargaEnLaPlataformaComoElExe()
		{
			var p = Partida();
			var t = p.Unidades.Single(u => u.Id == 1628);
			for (var i = 0; i < 235; i++)
				p.Tick();
			Assert.Equal(new[] { 0x2a, 0x1a, 0x2c, 0x29 }, t.Trabajos.Pila());   // llegó a la plataforma
			Assert.Equal((121, 155, 0, 1448), (t.Movil.Celda & 0xff, t.Movil.Celda >> 8, t.Torreta, (int)t.Movil.Combustible));
			p.Tick();
			Assert.Equal((1000, 10), (t.Torreta, t.Recarga));
			for (var i = 236; i < 302; i++)
				p.Tick();
			Assert.Equal((7000, 10), (t.Torreta, t.Recarga));
			for (var i = 302; i < 313; i++)
				p.Tick();
			Assert.Equal(new[] { 0x1a, 0x2c, 0x29 }, t.Trabajos.Pila());   // 8000 > 7999: saca el trabajo
			p.Tick();
			Assert.Equal(new[] { 1, 0x2c, 0x29 }, t.Trabajos.Pila());       // GoBack → GoDest hacia la refinería
			Assert.Equal(7000, t.Torreta);
		}
	}
}
