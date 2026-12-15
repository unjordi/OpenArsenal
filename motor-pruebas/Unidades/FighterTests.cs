using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using static OpenArsenal.Motor.Tests.PartidasDeUnidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Banco Fighter (tipo 30, en vuelo 46): la defensa del aeródromo del estacionado y el combate aéreo y a tierra del caza en vuelo, con el golpe que recibe. Cada caso cita el comando de diferencial/prueba_duelo.py que mide el exe; el Motor lo reproduce tick por tick.
	/// Sin el submódulo recursos/V2 se omite.</summary>
	public class FighterTests
	{
		// Defensa del aeródromo (0x4d4 = FUN_00404717) del Fighter estacionado 1406 (tipo 30) en el aeródromo 1295: con el enlace 0x17 de la
		// base a < 15 celdas del centro de la base, medido hasta la celda +0x34 del blanco, aborta y lo ataca (0x2f4: despega). El edificio
		// 2334 tiene su esquina a 16 (su centro a 14): no despega; el 1541, a 12: despega.
		[ConRecursosTheory]
		[InlineData(2334u, false)]
		[InlineData(1541u, true)]
		public void ElEstacionadoDefiendeSuAerodromoMidiendoHastaLaCeldaDelBlanco(uint blanco, bool despega)
		{
			var p = PartidaQueCorre(new uint[] { 1406 });
			var u = p.Cuerpo(1406);
			var aerodromo = (OpenArsenal.Motor.Unidades.Edificio)p.PorId(1295);
			Assert.Same(aerodromo, u.Trabajos.Enlace<object>(4));
			Assert.Empty(u.Trabajos.Pila());
			aerodromo.Trabajos.Enlazar(0x17, p.PorId(blanco));
			p.Tick();
			Assert.Equal(despega, u.Trabajos.Pila().Any());
		}

		// El caza 1446 (tipo 46, dueño 7) en ocio (DUELO_VUELO=1446 DUELO_VUELO_OCIO=1): su 0x418 (FUN_00407350) halla con la 0x410 el
		// avión enemigo enfrentable más cercano, el 2418 (tipo 50, dueño 2), se detiene y la 0x2f4 lo liga al enlace 3 con el combate aéreo
		// 0x17; el punto +0x68 queda en la puntería adelantada. Sin la guerra entre 7 y 2 no ataca y sigue contando su ocio.
		[ConRecursosTheory]
		[InlineData(true)]
		[InlineData(false)]
		public void EnOcioElCazaAtacaAlAvionEnemigo(bool guerra)
		{
			var p = Partida();
			var a = p.ActivarAvion(1446);
			while (a.Trabajos.Actual != 0)
				a.Trabajos.Sacar();
			if (!guerra)
				(p.Diplomacia[7 * 8 + 2], p.Diplomacia[2 * 8 + 7]) = (0, 0);
			p.Tick();
			if (guerra)
			{
				Assert.Equal(new[] { 0x17 }, a.Trabajos.Pila());
				Assert.Equal(2418u, Assert.IsType<Quieto>(a.Trabajos.Enlace<object>(3)).Id);
			}
			else
			{
				Assert.Equal(0, a.Trabajos.Actual);
				Assert.Null(a.Trabajos.Enlace<object>(3));
			}
		}

		// Duelo (0x420 = FUN_00406bab) del caza 1446 contra el 2418: persigue el punto adelantado (+0x32 &amp; 0x10) y, mirando exactamente a
		// él y a tiro de su arma aire-aire (2), dispara (0x3fc → 0x338 = FUN_0041a081): un proyectil del arma 2 con el avión de atacante y la
		// recarga +0x54 del arma (+0xc). Hasta el primer impacto no hay fronteras.
		[ConRecursosFact]
		public void EnElDueloElCazaDisparaAlAvionEnemigo()
		{
			var p = Partida();
			var a = p.ActivarAvion(1446);
			while (a.Trabajos.Actual != 0)
				a.Trabajos.Sacar();
			Partida.Disparo d = null;
			for (var t = 0; t < 300 && d == null; t++)
			{
				p.Tick();
				d = p.Proyectiles.FirstOrDefault(x => x.AtacanteAvion == a);
			}

			Assert.NotNull(d);
			Assert.Equal(2, d.Arma);
			Assert.Equal(0x17, a.Trabajos.Actual);
			Assert.True((a.Banderas & 0x100000) != 0);
			var r = Datos.Armas.Registro[2];
			Assert.Equal((ushort)(r[0xc] | r[0xd] << 8), a.Espera54);
			Assert.Equal(0, p.FronteraCombate);
		}

		// GOLPE a un avión en vuelo que corre (0x178 = FUN_00419724): el caza 1446 (dueño 7) derriba al 2418 (dueño 2, con vida 1); al matarlo el
		// atacante puntúa (FUN_004628d2(7, 5, tipo 50, …, 2)); mientras no lo mata, ningún evento de esa categoría.
		[ConRecursosFact]
		public void AlDerribarUnAvionQueCorreSuAtacantePuntua()
		{
			var p = Partida();
			var a = p.ActivarAvion(1446);
			while (a.Trabajos.Actual != 0)
				a.Trabajos.Sacar();
			var b = p.ActivarAvion(2418);
			b.Vida = 1;
			int Eventos() => p.EventosPuntos[7].Count(e => e.Cat == 5 && e.Victima == 2);
			var t = 0;
			for (; t < 600 && b.Vida != 0; t++)
			{
				Assert.Equal(0, Eventos());
				p.Tick();
			}

			Assert.Equal(0, b.Vida);
			Assert.Equal(1, Eventos());
		}

		// Ataque a tierra del caza 1446 (DUELO_VUELO=1446 DUELO_VUELO_OCIO=1 DUELO_VUELO_PAZ=2 DUELO_VUELO_GUERRA=4, unidad A tipo 9 del dueño
		// 4 en (167, 160)): la 0x414 la halla delante y la 0x2f4 empuja la pasada (0x18); 0x434 le pone el punto de entrada y pasa a 0x19;
		// 0x428 con el blanco quieto pasa al modo 0 y a la ráfaga (8), y la 0x424 dispara el arma de tierra (byte +1 de la tabla de vuelo).
		[ConRecursosFact]
		public void ElCazaAtacaEnTierraConPasadaYRafaga()
		{
			var p = Partida();
			var a = p.ActivarAvion(1446);
			while (a.Trabajos.Actual != 0)
				a.Trabajos.Sacar();
			(p.Diplomacia[7 * 8 + 2], p.Diplomacia[2 * 8 + 7]) = (0, 0);
			p.Diplomacia[7 * 8 + 4] |= 2;
			p.Diplomacia[4 * 8 + 7] |= 2;
			var blanco = ((IPartidaFabrica)p).CrearUnidad(9, 4, 4, 167 | 160 << 8, 0);
			var vistos = new System.Collections.Generic.List<int>();
			Partida.Disparo d = null;
			for (var t = 0; t < 300 && d == null; t++)
			{
				p.Tick();
				if (vistos.Count == 0 || vistos[^1] != a.Trabajos.Actual)
					vistos.Add(a.Trabajos.Actual);
				d = p.Proyectiles.FirstOrDefault(x => x.AtacanteAvion == a);
			}

			Assert.NotNull(d);
			Assert.Equal(Datos.VueloModos.Registro[46 - 45][1], d.Arma);
			Assert.Equal(new[] { 0, 0x18, 0x19, 8 }, vistos);
			Assert.Same(blanco.Movil, a.Trabajos.Enlace<object>(3));
			Assert.Equal(0, p.FronteraCombate);
		}

		// GOLPE CON UN AVIÓN DE ATACANTE (IAtacante): en el ataque a tierra del caza 1446 (DUELO_CELDA=167,160 DUELO_VUELO=1446
		// DUELO_VUELO_OCIO=1 DUELO_VUELO_PAZ=2 DUELO_VUELO_GUERRA=4 … 9 9) el primer impacto de su ráfaga golpea al tanque (FUN_00419724): le
		// resta vida y, en guerra, lo anota como su agresor en el enlace 0x17 (0x174 = FUN_00454dda: rol aéreo, 0x38), sin fronteras.
		[ConRecursosFact]
		public void ElGolpeDelCazaLoAnotaComoAgresor()
		{
			var p = Partida();
			var a = p.ActivarAvion(1446);
			while (a.Trabajos.Actual != 0)
				a.Trabajos.Sacar();
			(p.Diplomacia[7 * 8 + 2], p.Diplomacia[2 * 8 + 7]) = (0, 0);
			p.Diplomacia[7 * 8 + 4] |= 2;
			p.Diplomacia[4 * 8 + 7] |= 2;
			var blanco = ((IPartidaFabrica)p).CrearUnidad(9, 4, 4, 167 | 160 << 8, 0);
			var vida = blanco.Vida;
			for (var t = 0; t < 300 && blanco.Vida == vida; t++)
				p.Tick();
			Assert.True(blanco.Vida < vida);
			Assert.Same(a, blanco.Trabajos.Enlace<object>(0x17));
			Assert.Equal(0, p.FronteraCombate);
		}

		// El avión en vuelo que corre recibe el golpe genérico (0x178 = FUN_00419724, vslots de 45–53 medidas iguales a las de tierra): resta
		// la vida efectiva y suma XP defensiva; el golpe que lo mata lo derriba (0x244: modo 3), sin fronteras.
		[ConRecursosFact]
		public void ElAvionQueCorreRecibeElGolpe()
		{
			var p = Partida();
			var a = p.ActivarAvion(1446);
			var vida = a.Vida;
			var xp = a.XpDef;
			p.GolpearObjeto(1446, 20);
			Assert.Equal(vida - a.Xp.DanioEfectivo(20), a.Vida);
			Assert.True(a.XpDef > xp);
			p.GolpearObjeto(1446, 100000);
			Assert.Equal(0, a.Vida);
			Assert.NotEqual(0u, a.Banderas & 0x40000000);
			Assert.Equal(0, p.FronteraCombate);
		}

		/// <summary>Estacionado, recibe las órdenes del jugador (ir a una celda, abordar un transporte, descargar en un edificio, atacar un edificio) y, una vez en vuelo, también:
		/// su fila «unidades» y la de los aviones en vuelo son las del exe en cada tick capturado. Ver <see cref="OrdenesDeTierra"/>
		/// (<c>datos/ordenes/aire-fighter.json</c>; la unidad es la 1406 del archivo).</summary>
		[ConRecursosFact]
		public void RecibeLasOrdenesDelJugadorComoElExe() => OrdenesDeTierra.Verificar("aire-fighter", 1406u, 0, aire: true);
	}
}
