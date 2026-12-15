using Xunit;
using static OpenArsenal.Motor.Tests.PartidasDeUnidades;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Banco Kamikaze (tipo 37, en vuelo 53): el Fighter estacionado 1787 de la partida 04 sembrado como este tipo despega con la orden de atacar la fábrica 1021
	/// y vuela, ataca y gasta combustible como el exe. Datos: <c>TIPO=1787,37 CORREN=1787 ORDEN=5,7,1787,1021 VOLCAR=motor-pruebas/datos/aire-kamikaze.json
	/// VOLCAR_TICKS=60,120,200,300,400,600 diferencial/prueba_partida_todos.py EXE 601</c>. Sin el submódulo recursos/V2 se omite.</summary>
	public class KamikazeTests
	{
		[ConRecursosFact]
		public void ElAvionSembradoComoElKamikazeVuelaComoElExe() => AvionComoElExe("kamikaze", 37);

		/// <summary>Estacionado, recibe las órdenes del jugador (ir a una celda, abordar un transporte, descargar en un edificio, atacar un edificio) y, una vez en vuelo, también:
		/// su fila «unidades» y la de los aviones en vuelo son las del exe en cada tick capturado. Ver <see cref="OrdenesDeTierra"/>
		/// (<c>datos/ordenes/aire-kamikaze.json</c>; la unidad es la 1815 del archivo, sembrada como el tipo 37).</summary>
		[ConRecursosFact]
		public void RecibeLasOrdenesDelJugadorComoElExe() => OrdenesDeTierra.Verificar("aire-kamikaze", 1815u, 37, aire: true);
	}
}
