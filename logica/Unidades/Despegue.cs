using System;
namespace OpenArsenal.Logica.Unidades
{
	// DESPEGUE DEL AVIÓN POSADO (clase Aircraft; base = enlace 4, la pista es la celda base + (2, 2) y su bandera 0x80 = OCUPADA).
	// · Despacho (FUN_00404b12, vslot 0x1a8): trabajo 0x12 → reservar pista (vslot 0x4c8), 0x13 → alinearse (0x4c4), 0x14 → girar hacia
	//   la pista (0x4c0), 0x15 → lanzarse (0x4cc); cualquier otro, el despacho de tierra (~FUN_0042f855).
	// · Girar hacia la pista (FUN_004042ac): rumbo meta (+0x4c) = el rumbo de su celda a la pista (FUN_0041aaff); si no hay (0xff) se queda
	//   el suyo; si cambia, +0x32 |= 2 (girando). Saca el trabajo.
	// · Reservar la pista (FUN_00404330): solo si está LIBRE: la ocupa, su destino (+0x48/+0x49) = la pista, rueda (vslot 0x3a8) y, si en
	//   la pista hay un objeto que no es una unidad viva (vslot 0x24), libera esa celda; saca el trabajo. Ocupada → espera.
	// · Alinearse (FUN_004043fe): marca la pista ocupada; si no se mueve ni gira (+0x32 & 0x11 = 0): rumbo meta 0, aviso visual 0x30 en su
	//   celda si su rumbo no era 0, +0x32 |= 2 y saca el trabajo.
	// · Lanzarse (FUN_00404467): girando (+0x32 & 2) → mantiene la pista ocupada; si no: saca el trabajo, LIBERA la pista (vslot 0xfc),
	//   pasa a su versión en vuelo (FUN_00408243), su celda queda a nombre de la base y desaparece el posado (vslot 0x248).
	// Las cuatro: sin base → ABORTA (vslot 0x1ac).
	public static class Despegue
	{
		public const int PistaOcupada = 0x80, RumboNulo = 0xff;
		public const byte Girando = 2, MoviendoOGirando = 0x11;


		public enum Trabajo { DeTierra, ReservarPista, Alinearse, GirarHaciaPista, Lanzarse }
		public static Trabajo Despacho(int trabajo) => (short)trabajo switch
		{
			0x12 => Trabajo.ReservarPista,
			0x13 => Trabajo.Alinearse,
			0x14 => Trabajo.GirarHaciaPista,
			0x15 => Trabajo.Lanzarse,
			_ => Trabajo.DeTierra,
		};

		// OCIO DEL AVIÓN POSADO (FUN_00404947, vslot 0x470 de Aircraft): con base (enlace 4) y su punto (vslot 0x330): a ≥ 5 celdas
		// (Chebyshev) va hacia él (para, meta = punto, CloseGoal 0x47, variable 0x18 = 4). Cerca: si es de la CPU, con grupo (0x12) cuyo
		// aeródromo (enlace 4 del grupo, tipo 4) es otro, a < 11 se cambia a él (enlace 4) y, más lejos, se detiene y va (vslot 0x2a0).
		// Devuelve true si hizo algo.
		public enum Ocio { Nada, IrALaBase, CambiarBase, IrAlAerodromoDelGrupo }
		public static Ocio OcioPosado(bool hayBase, int distAlPunto, bool cpu, bool aerodromoDelGrupoEsOtro, int distAlAerodromoDelGrupo)
		{
			if (!hayBase)
				return Ocio.Nada;
			if ((byte)distAlPunto >= 5)
				return Ocio.IrALaBase;
			if (!cpu || !aerodromoDelGrupoEsOtro)
				return Ocio.Nada;
			return (byte)distAlAerodromoDelGrupo < 0xb ? Ocio.CambiarBase : Ocio.IrAlAerodromoDelGrupo;
		}

		// PATRULLA DEL PLANE (FUN_00404b67, vslot 0x470 de Plane): si el ocio no hizo nada, con base y (CPU o +0x32 & 4): la variable 0x1d
		// (500 si no existe) se descuenta; en 0, si no le falta combustible (vslot 0x9c), sin la bandera 0x200 y con ≥ 5000 de combustible
		// del dueño, apunta a la celda de su base (vslot 0xbc → vslot 0x2b8(0x14)), apila Patrol (0x34) y despega (vslot 0x4bc).
		public const int CombustibleMinimo = 5000, TrabajoPatrulla = 0x34;
		public static bool Patrulla(bool hayBase, bool cpu, int banderas32, ref int var1d, bool faltaCombustible, int banderas200,
			int combustibleDueno)
		{
			if (!hayBase || !(cpu || (banderas32 & 4) != 0))
				return false;
			if ((short)var1d != 0)
			{
				var1d = (ushort)(var1d + 0xffff);
				return false;
			}
			return !faltaCombustible && (short)banderas200 == 0 && (uint)combustibleDueno > 4999;
		}

		public static (int X, int Y) Pista((int X, int Y) celdaBase) => (celdaBase.X + 2, celdaBase.Y + 2);

		public enum Paso { Abortar, Esperar, SacarTrabajo }

		public static Paso GirarHaciaPista(bool hayBase, int rumbo, int rumboALaPista, ref int rumboMeta, ref byte banderas32)
		{
			if (!hayBase)
				return Paso.Abortar;
			rumboMeta = rumboALaPista == RumboNulo ? rumbo : rumboALaPista;
			if (rumbo != rumboMeta)
				banderas32 |= Girando;
			return Paso.SacarTrabajo;
		}

		// liberarCelda: en la pista hay un objeto que NO es una unidad viva
		public static Paso ReservarPista(bool hayBase, bool pistaOcupada, out bool ocupar, out bool rodar)
		{
			ocupar = rodar = false;
			if (!hayBase)
				return Paso.Abortar;
			if (pistaOcupada)
				return Paso.Esperar;
			ocupar = rodar = true;
			return Paso.SacarTrabajo;
		}


		public static Paso Alinearse(bool hayBase, int rumbo, ref int rumboMeta, ref byte banderas32, out bool aviso)
		{
			aviso = false;
			if (!hayBase)
				return Paso.Abortar;
			if ((banderas32 & MoviendoOGirando) != 0)
				return Paso.Esperar;
			aviso = rumbo != 0;
			rumboMeta = 0;
			banderas32 |= Girando;
			return Paso.SacarTrabajo;
		}

		public enum Lanzamiento { Abortar, Esperar, Despegar }
		public static Lanzamiento Lanzarse(bool hayBase, byte banderas32) =>
			!hayBase ? Lanzamiento.Abortar : (banderas32 & Girando) != 0 ? Lanzamiento.Esperar : Lanzamiento.Despegar;
	}
}
