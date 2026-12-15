using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using static OpenArsenal.Motor.Tests.PartidasDeUnidades;

namespace OpenArsenal.Motor.Tests
{
	// Jet Fighter en vuelo (54): el Fighter estacionado 1787 de la partida 04 sembrado como Jet 38 (diferencial: TIPO=1787,38 CORREN=1787
	// ORDEN=5,7,1787,1021). Con la orden de atacar la fábrica 1021 despega como 54 y en la pasada (trabajo 8, 0x424 = FUN_00408108), con
	// carga y la etapa 3, lanza la ráfaga de cohetes del arma 0x19 desde la boca 0x4b7a55. Valores del exe.
	public class JetFighterTests
	{
		[ConRecursosFact]
		public void ElJetLanzaSusCohetesComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var esc = Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam"));
			esc.Unidades.First(x => x.Id == 1787).Tipo = 38;
			var p = new Partida(esc, new[] { Camion.RolMina, Camion.RolFundicion }, BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")), new uint[] { 1787 });
			var t = 0;
			p.AlEmpezarTick = () =>
			{
				if (t++ == 5)
					p.OrdenAtacar(p.PorId(1787), p.PorId(1021));
			};
			for (var i = 0; i < 326; i++)
				p.Tick();
			Assert.Equal(54, p.Vuelo.OfType<Avion>().Single(a => a.Id == 1787).Tipo);
			Assert.DoesNotContain(p.Proyectiles, d => d.Arma == 0x19);
			p.Tick();
			Assert.Equal(new[] { (5101, 4157) }, p.Proyectiles.Where(d => d.Arma == 0x19).Select(d => ((int)d.P.X, (int)d.P.Y)));   // tick 326: el primer cohete
		}

		/// <summary>La fila del avión en los ticks 60, 120, 200, 300, 326, 327 y 400 (<c>TIPO=1787,38 CORREN=1787 ORDEN=5,7,1787,1021 VOLCAR=motor-pruebas/datos/aire-jet-fighter.json
		/// VOLCAR_TICKS=60,120,200,300,326,327,400 diferencial/prueba_partida_todos.py EXE 401</c>).</summary>
		[ConRecursosFact]
		public void ElJetVuelaComoElExe() => AvionComoElExe("jet-fighter", 38);

		/// <summary>Estacionado, recibe las órdenes del jugador (ir a una celda, abordar un transporte, descargar en un edificio, atacar un edificio) y, una vez en vuelo, también:
		/// su fila «unidades» y la de los aviones en vuelo son las del exe en cada tick capturado. Ver <see cref="OrdenesDeTierra"/>
		/// (<c>datos/ordenes/aire-jet-fighter.json</c>; la unidad es la 1775 del archivo, sembrada como el tipo 38).</summary>
		[ConRecursosFact]
		public void RecibeLasOrdenesDelJugadorComoElExe() => OrdenesDeTierra.Verificar("aire-jet-fighter", 1775u, 38, aire: true);
	}
}
