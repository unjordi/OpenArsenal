using Xunit;
using static OpenArsenal.Motor.Tests.PartidasDeUnidades;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Banco Fortress (tipo 36, en vuelo 52): el Fighter estacionado 1787 de la partida 04 sembrado como este tipo despega con la orden de atacar la fábrica 1021
	/// y vuela, ataca y gasta combustible como el exe. Datos: <c>TIPO=1787,36 CORREN=1787 ORDEN=5,7,1787,1021 VOLCAR=motor-pruebas/datos/aire-fortress.json
	/// VOLCAR_TICKS=60,120,200,300,400,600 diferencial/prueba_partida_todos.py EXE 601</c>. Sin el submódulo recursos/V2 se omite.</summary>
	public class FortressTests
	{
		[ConRecursosFact]
		public void ElAvionSembradoComoElFortressVuelaComoElExe() => AvionComoElExe("fortress", 36);

		/// <summary>Estacionado, recibe las órdenes del jugador (ir a una celda, abordar un transporte, descargar en un edificio, atacar un edificio) y, una vez en vuelo, también:
		/// su fila «unidades» y la de los aviones en vuelo son las del exe en cada tick capturado. Ver <see cref="OrdenesDeTierra"/>
		/// (<c>datos/ordenes/aire-fortress.json</c>; la unidad es la 2346 del archivo, sembrada como el tipo 36).</summary>
		[ConRecursosFact]
		public void RecibeLasOrdenesDelJugadorComoElExe() => OrdenesDeTierra.Verificar("aire-fortress", 2346u, 36, aire: true);
	}
}
