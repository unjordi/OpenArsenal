using Xunit;
using static OpenArsenal.Motor.Tests.PartidasDeUnidades;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Banco Heavy Bomber (tipo 35, en vuelo 51): el Fighter estacionado 1787 de la partida 04 sembrado como este tipo despega con la orden de atacar la fábrica 1021
	/// y vuela, ataca y gasta combustible como el exe. Datos: <c>TIPO=1787,35 CORREN=1787 ORDEN=5,7,1787,1021 VOLCAR=motor-pruebas/datos/aire-heavy-bomber.json
	/// VOLCAR_TICKS=60,120,200,300,400,600 diferencial/prueba_partida_todos.py EXE 601</c>. Sin el submódulo recursos/V2 se omite.</summary>
	public class HeavyBomberTests
	{
		[ConRecursosFact]
		public void ElAvionSembradoComoElHeavyBomberVuelaComoElExe() => AvionComoElExe("heavy-bomber", 35);

		/// <summary>Estacionado, recibe las órdenes del jugador (ir a una celda, abordar un transporte, descargar en un edificio, atacar un edificio) y, una vez en vuelo, también:
		/// su fila «unidades» y la de los aviones en vuelo son las del exe en cada tick capturado. Ver <see cref="OrdenesDeTierra"/>
		/// (<c>datos/ordenes/aire-heavy-bomber.json</c>; la unidad es la 1779 del archivo).</summary>
		[ConRecursosFact]
		public void RecibeLasOrdenesDelJugadorComoElExe() => OrdenesDeTierra.Verificar("aire-heavy-bomber", 1779u, 0, aire: true);
	}
}
