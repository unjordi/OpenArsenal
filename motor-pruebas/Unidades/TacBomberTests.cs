using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using static OpenArsenal.Motor.Tests.PartidasDeUnidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Banco Tac Bomber (tipo 32, en vuelo 48): la llegada a su base, el aterrizaje y la plaza en el aeródromo. Cada caso cita el comando de diferencial/prueba_duelo.py que mide el exe; el Motor lo reproduce tick por tick.
	/// Sin el submódulo recursos/V2 se omite.</summary>
	public class TacBomberTests
	{
		[ConRecursosFact]
		public void ElAvionLlegaASuBaseYEmpiezaAAterrizar()
		{
			var p = Partida();
			var a = p.ActivarAvion(1704);
			Assert.NotNull(a);
			Assert.Equal(new[] { 0x16, 3 }, a.Trabajos.Pila());
			for (var t = 0; t < 1500 && a.Trabajos.Actual == 0x16; t++)
				p.Tick();
			Assert.Equal(3, a.Trabajos.Actual);
			Assert.Equal((1, 0), (a.Modo, (int)a.Rumbo));
			Assert.Equal(0x20000000u, a.Banderas & 0x78000000);
			Assert.True((p.EdificiosPorId[1295].Palabra22 & 0x80) != 0);
			Assert.Equal(0, p.FronteraCombate);
		}

		// Al terminar de aterrizar se posa (FUN_004076ad, rama aeródromo): el estacionado es una unidad del tipo 48 − 0x10 = 32 con el mismo
		// id, lleno de combustible y rodando a su plaza (+0x30 &amp; 8), entra segunda a la lista de tierra, el de vuelo sale y el campamento paga la falta de combustible (tabla 800 − 49) en ese tick (en la
		// partida 04 nada más mueve el combustible del dueño 7 en ese tick; si cambia, comparar con el exe).
		[ConRecursosFact]
		public void AlAterrizarSePosaEnElAerodromo()
		{
			var p = Partida();
			var a = p.ActivarAvion(1704);
			var antes = 0;
			for (var t = 0; t < 1500 && p.Vuelo.Contains(a); t++)
			{
				antes = p.Combustible[7];
				p.Tick();
			}
			Assert.DoesNotContain(a, p.Vuelo);
			var u = Assert.IsType<OpenArsenal.Motor.Unidades.Unidad>(p.Tierra[1]);
			Assert.Equal((32, 7, 1704u), (u.Tipo, u.Dueno, u.Id));
			Assert.Same(u.Movil, p.Objetos[1704]);
			Assert.Equal(Datos.Unidades.CostoCombustible[32], u.Movil.Combustible);
			Assert.True(((int)u.Movil.Banderas & 8) != 0);   // rueda a su plaza
			Assert.Equal(antes - 751, p.Combustible[7]);
			Assert.Equal(0, p.FronteraCombate);
		}

		// Al posarse el de vuelo sale del juego (0x240 = FUN_00418b84 → FUN_00455fb4): la 0x20c de cada campamento (IAobj = FUN_00423043) lo
		// saca de sus avistados +0x4c (por puntero: el estacionado es otro objeto aunque lleve su id); lo demás avistado se queda.
		[ConRecursosFact]
		public void AlPosarseSaleDeLosAvistados()
		{
			var p = Partida();
			var a = p.ActivarAvion(1704);
			p.Diplomacia[3 * 8 + 7] |= 2;   // en guerra con el dueño 7: el despacho del campamento 3 conserva sus avistados del 7
			p.Diplomacia[7 * 8 + 3] |= 2;
			var l = p.Avistados[3];
			const uint otro = 1295;   // la base del 1704, que sigue en pie
			l.Add(otro);
			l.Add(1704);
			for (var t = 0; t < 1500 && p.Vuelo.Contains(a); t++)
				p.Tick();
			Assert.DoesNotContain(a, p.Vuelo);
			Assert.DoesNotContain(1704u, l);
			Assert.Contains(otro, l);
		}

		// +0x30 de un miembro del grupo que es un avión en vuelo que corre: el grupo del 1704 suma sus banderas igual antes y después de
		// activarlo (el diferencial compara esa suma en la fila de cada grupo, DUELO_VUELO=1704).
		[ConRecursosFact]
		public void ElAvionQueCorreCuentaSusBanderasEnSuGrupo()
		{
			var p = Partida();
			var g = p.Edificios.First(e => e.Tipo == 14 && p.Grupos.TryGetValue(e.Id, out var l) && l.Contains(1704u));
			var antes = p.SumaBanderasMiembros(g);
			var a = p.ActivarAvion(1704);
			Assert.NotEqual(0u, a.Banderas);
			Assert.Equal(antes, p.SumaBanderasMiembros(g));
		}

		/// <summary>Estacionado, recibe las órdenes del jugador (ir a una celda, abordar un transporte, descargar en un edificio, atacar un edificio) y, una vez en vuelo, también:
		/// su fila «unidades» y la de los aviones en vuelo son las del exe en cada tick capturado. Ver <see cref="OrdenesDeTierra"/>
		/// (<c>datos/ordenes/aire-tac-bomber.json</c>; la unidad es la 1432 del archivo).</summary>
		[ConRecursosFact]
		public void RecibeLasOrdenesDelJugadorComoElExe() => OrdenesDeTierra.Verificar("aire-tac-bomber", 1432u, 0, aire: true);
	}
}
