using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	// Unidades de servicio del ARCHIVO que corren (diferencial: CORREN=1641,1888 prueba_partida_todos.py, o CORREN_TIPOS=2,3,19), con
	// blancos que NO corren en el Motor (se atienden por su cuerpo):
	// · el Gas Truck 1888 (FuelAtak 0x27) reabastece al Super Tank 2405 del archivo: +200 cada 11 ticks (arma 46, el primero en el tick 14) hasta llenar 2000;
	// · el Fire Engine 1641 (trabajo 0x43) riega el aeródromo 2304, dañado y sin fuego: +2 de vida cada 5 ticks (248 a los 72 ticks, con los misiles del archivo).
	// Valores medidos en el exe con partida_exe.py.
	public class ServicioArchivoTests
	{
		[ConRecursosFact]
		public void ElGasTruckYElFireEngineDelArchivoAtiendenComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Archivos.Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")), new uint[] { 1641, 1888 });
			var aero = p.EdificiosPorId[2304];
			for (var t = 0; t < 15; t++)
				p.Tick();
			Assert.Equal(1144, (int)p.Cuerpo(2405).Movil.Combustible);
			p.Tick();
			Assert.Equal(1344, (int)p.Cuerpo(2405).Movil.Combustible);           // tick 16: el segundo impacto del arma 46 (el primero, en el 14)
			for (var t = 16; t < 72; t++)
				p.Tick();
			Assert.Equal(2000, (int)p.Cuerpo(2405).Movil.Combustible);           // lleno
			Assert.Equal((248, 0u), (aero.Vida, aero.Banderas >> 16 & 0x180));
			p.Tick();
			Assert.Equal(new[] { Unidad.TrabajoApagar }, p.Cuerpo(1641).Trabajos.Pila());
			for (var t = 73; t < 397; t++)
				p.Tick();
			Assert.Equal(378, aero.Vida);                                         // sigue regando mientras esté dañado
		}
	}
}
