using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	/// <summary>Un jugador de Solo Game (NetPlayer, FUN_0044c16e, 0xd0 bytes): +8 &amp; 1 elegido en su monitor, +9 campamento, +0xa color, +0xb nación,
	/// +0xc comandante, +0xd base de nombres, +0xe altruismo, +0xf cautela, +0x10 lealtad, +0x11 rango, +0x12 ideología, +0x13 umbral de
	/// reparación, +0x1c id (0 = CPU), +0x3d nombre.</summary>
	public sealed class JugadorDeSoloGame
	{
		public int Campamento;
		public bool Elegido;
		public uint Id;
		public byte Color, Nacion, Comandante, BaseNombres, Altruismo, Cautela, Lealtad, Rango, Ideologia, Umbral;
		public string Nombre = "";
	}

	public sealed partial class Partida
	{
		/// <summary>Registro +0x4b de cada campamento: cuántos jugadores de Solo Game están en su monitor (FUN_0044f3be).</summary>
		public readonly byte[] JugadoresEnMonitor = new byte[8];

		/// <summary>FUN_0044f3be, START de Custom Game → Solo Game (la pantalla de preparación de la partida, que el exe comparte con la de red pero corre en local; comando 0x1b → FUN_0044e065, tras FUN_00450c51 que vacía las colas de la pantalla): FUN_0041ef6f y la cola de
		/// órdenes (<see cref="ArrancarPartida"/>), el azar del exe sembrado con 0 (FUN_00471b63(0)); cada campamento queda ausente (+0), CPU (+1) y con
		/// +0x4b = 0. Los jugadores, ordenados por id (el menor primero; a igual id, el que va antes en la lista: las CPU, id 0, primero),
		/// suman uno al +0x4b de su campamento; el elegido lo deja presente, CPU si su id es 0, y le pasa comandante, color, altruismo, cautela,
		/// lealtad, base de nombres, nación, rango, ideología, umbral de reparación y nombre; el HQ de ese campamento original (FUN_00425fdd) toma la
		/// variante de la nación (0x334 = FUN_00461d42). El campamento del local (DAT_004d3429) pasa a DAT_004c835c. Con el modo editor puesto
		/// (DAT_004d6678 |= 8: sin puntuación), cada objeto de la lista de tierra y luego de la de edificios con dueño &lt; 8 ausente recibe su 0x244(0),
		/// cada lista seguida de la cola de bajas (FUN_004560c6). Luego, como <see cref="EmpezarPartida"/>: nombres (FUN_0044f0e2) y, sin la opción
		/// reanudada (DAT_004ca120 &amp; 8), niebla, diplomacia y, con rangos, el ejército de las CPU y los veteranos del local. Los comandos de
		/// velocidad (FUN_0044dab4) y de servicios (FUN_0044db89) que manda el anfitrión, la paleta (FUN_0046baf4, FUN_0046bb23) y la sesión de red
		/// son de la presentación o de la 0.4. Devuelve DAT_004ca11c, los jugadores elegidos.</summary>
		public int EmpezarSoloGame(IReadOnlyList<JugadorDeSoloGame> jugadores, int campamentoLocal, bool reanudada, bool conRangos,
			IReadOnlyList<(byte Tipo, byte NivelOf, byte NivelDef, ushort Nombre)> veteranos = null)
		{
			ArrancarPartida();
			Azar.Sembrar(0);
			for (var j = 0; j < 8; j++)
			{
				presente[j] = false;
				cpu[j] = true;
				JugadoresEnMonitor[j] = 0;
			}

			var elegidos = 0;
			foreach (var p in jugadores.OrderBy(x => x.Id))
			{
				var c = p.Campamento & 7;
				JugadoresEnMonitor[c]++;
				if (!p.Elegido)
					continue;
				elegidos++;
				presente[c] = true;
				cpu[c] = p.Id == 0;
				comandante[c] = p.Comandante;
				color[c] = p.Color;
				altruismo[c] = p.Altruismo;
				Diplo.FijarLealtadCautela(c, p.Lealtad, p.Cautela);
				baseNombres[c] = p.BaseNombres;
				nacion[c] = p.Nacion;
				rangoJefe[c] = p.Rango;
				Diplo.FijarRango(c, p.Rango);
				Diplo.FijarNacionIdeologia(c, p.Nacion, p.Ideologia);
				umbralReparacion[c] = p.Umbral;
				nombreJefe[c] = p.Nombre;
				Diplo.FijarIdentidad(c, p.Nombre, p.Comandante, p.BaseNombres);
				if (Edificios.Find(e => e.Tipo == 10 && (e.DuenoOriginal & 0xff) == c) is { } hq)
					CambiarVarianteHq(hq, p.Nacion);
			}

			Humano = campamentoLocal;
			ModoEditor = true;
			foreach (var o in Tierra.Distinct().ToArray())
			{
				var u = o is Quieto q ? CuerpoDe(q) : UnidadDe(o);
				var dueno = o is Quieto qd ? qd.Dueno : u?.Dueno ?? 0xff;
				if (u != null && dueno < 8 && !presente[dueno])
					Morir(u, false, o is not Quieto);
			}

			ProcesarCola();
			foreach (var e in Edificios.Where(e => e.Dueno < 8 && !presente[e.Dueno]).ToArray())
				DestruirSinExplotar(e);
			ProcesarCola();
			ModoEditor = false;

			NombresAlEmpezar();
			if (reanudada)
			{
				PartidaReanudada = true;
				return elegidos;
			}

			ReiniciarNiebla();
			ReiniciarDiplomacia();
			if (conRangos)
			{
				DesplegarEjercito();
				DesplegarVeteranos(veteranos);
			}

			return elegidos;
		}

		/// <summary>Lo que fija <see cref="EmpezarSoloGame"/> en el registro de j además de <see cref="RegistroDeJugador"/>: presente (+0), CPU (+1),
		/// nación (+3) y jugadores en su monitor (+0x4b).</summary>
		public int[] RegistroDeSoloGame(int j) => new[] { presente[j] ? 1 : 0, cpu[j] ? 1 : 0, nacion[j], JugadoresEnMonitor[j] };
	}
}
