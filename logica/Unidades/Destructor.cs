using System;
namespace OpenArsenal.Logica.Unidades
{
	// BARCOS DE GUERRA (Destroyer/Cruiser/BattleShip/Warship) y lo propio del DESTRUCTOR.
	// · Tick de armas (FUN_00467a84, vslot 0x31c de los grandes): la recarga del arma principal (+0x54) baja 1 si no es 0, gira la torreta
	//   (vslot 0x49c = TorretaBarco), la recarga del misil (+0x74) baja 1 si no es 0 y prueba el arma secundaria (vslot 0x4a8).
	// · Carga de PROFUNDIDAD del destructor (FUN_00467ec7, su vslot 0x31c: primero el tick de armas): con su recarga (+0x78) en 0 y un
	//   sumergido en el enlace 2: a < 2 celdas (FUN_0043121b) la suelta (arma 0x26, desde la boca de su rumbo, tabla 0x4c45bc) con su
	//   sonido (+0xe del arma) y la recarga vuelve a la del arma (+0xc); más lejos suelta el enlace 2. Con recarga > 0, la baja 1.
	// · MISIL del destructor (FUN_0046804b, vslot 0x4ac) y del crucero (FUN_00468809, igual con su boca 0x4c4620): con su recarga (+0x74)
	//   en 0 y un blanco en el enlace 1, dispara el arma 5 con puntería adelantada (FUN_004069fe = CombateAereo) desde la boca; sonido y
	//   recarga del arma 5.
	// · ¿Misil a alcance? (FUN_00467c12, vslot 0x498): distancia (FUN_0043121b) ≤ alcance del arma 5 (+0xa, DAT_004bc462).
	// · Autoapuntado de los barcos con misil (FUN_00467a6d, vslot 0x328): el de tierra (vslot 0x4a4) y luego la ADQUISICIÓN del misil
	//   (FUN_004679cf, vslot 0x4a0): nada en el editor (0x4d6678 & 8); con su espera (+0x75) > 0 la descuenta; si no tiene blanco en el
	//   enlace 1: el avión del enlace 0x17 si está a alcance de misil; si no, busca a ese alcance (vslot 0x158, que fija la espera) → enlace 1.
	// · PERSECUCIÓN de un sumergido (trabajo 9, FUN_00468139, vslot 0x4b0): sin blanco (enlace 3) saca el trabajo. Si no está en su
	//   celda, va hacia ella (vslot 0x29c); si no hay forma, suelta el enlace 3 y saca el trabajo. Encima de él y parado (+0x32 & 0x13 = 0):
	//   el blanco pasa al enlace 2 (el de la carga) y la meta = su celda + 2·(dirección +0x64/+0x65), para pasarle por encima; empuja ir (1).
	// · Despacho (FUN_004683d4, vslot 0x1a8): trabajo 9 → persecución; cualquier otro, el de tierra (~FUN_0042f855).
	public static class Destructor
	{
		public const int TrabajoPersecucion = 9;


		// BUSCAR del destructor (FUN_00468375, vslot 0x484): primero el candidato del sonar (enlace 0x18) si hay ruta por agua hasta él
		// dentro de 2·radio (~FUN_0045c488(0x16, …)); si no, suelta el enlace 0x18. Luego la búsqueda de Ground (FUN_0042eabc).
		public static T Buscar<T>(T candidatoSonar, int radio, Func<T, int, bool> rutaDentroDe, Action soltar18, Func<int, T> buscarGround)
			where T : class
		{
			if (candidatoSonar != null)
			{
				if (rutaDentroDe(candidatoSonar, (short)(radio * 2)))
					return candidatoSonar;
				soltar18();
			}
			return buscarGround(radio);
		}

		// SONAR PERIÓDICO (FUN_0046828a, vslot 0x4a4): con la cuenta (+0x4f) en 0 la pone en 50, barre con el sonar (vslot 0x4b4 =
		// FUN_004681f2), junta los candidatos (vslot 0x14c) y, si hay alguno, elige blancos (vslot 0x154); si no, descuenta.
		public const int PeriodoSonar = 50;


		// BARRIDO DEL SUPER TANK (FUN_00471224, vslot 0x328; no en el editor, DAT_004d6678 & 8): cada 50 ticks (+0x4f) junta candidatos
		// (0x14c) y, si hay, elige blancos (0x154) y el de su segunda arma (vslot 0x324(lista, 0xc, 0xf)); si el enlace 0xf quedó vacío
		// toma el del enlace 0.
		public static void BarridoSuperTank<T>(bool editor, ref int cuenta, Func<int> juntar, Action elegir, Action elegirSegunda,
			Func<T> enlace15, Func<T> enlace0, Action<T> fijar15) where T : class
		{
			if (editor)
				return;
			if ((byte)cuenta != 0)
			{
				cuenta = (byte)(cuenta - 1);
				return;
			}
			cuenta = PeriodoSonar;
			if ((short)juntar() == 0)
				return;
			elegir();
			elegirSegunda();
			if (enlace15() == null)
			{
				var b = enlace0();
				if (b != null)
					fijar15(b);
			}
		}

		// ATTACK / DEFEND del destructor (FUN_004682e3 vslot 0x40c, FUN_0046832c vslot 0x410): si su blanco (enlace 3) está SUMERGIDO
		// (vslot 0x3c) se para (0x39c) y empuja la persecución (trabajo 9); si no, el Attack / Defend de Ground.
		public static void Attack<T>(IUnidadCombate<T> u, Func<T, bool> sumergido, Action<int> empujar) where T : class
		{
			if (!PersigueSumergido(u, sumergido, empujar))
				TrabajosCombate.Attack(u);
		}

		public static void Defend<T>(IUnidadCombate<T> u, Func<T, bool> sumergido, Action<int> empujar) where T : class
		{
			if (!PersigueSumergido(u, sumergido, empujar))
				TrabajosCombate.Defend(u);
		}

		static bool PersigueSumergido<T>(IUnidadCombate<T> u, Func<T, bool> sumergido, Action<int> empujar) where T : class
		{
			var b = u.Blanco;
			if (b == null || !sumergido(b))
				return false;
			u.Parar();
			empujar(TrabajoPersecucion);
			return true;
		}


		public enum Carga { Nada, Soltar, SoltarEnlace }

		public static bool Misil(ref byte recarga, bool hayBlanco, int recargaArma)
		{
			if (recarga != 0 || !hayBlanco)
				return false;
			recarga = (byte)recargaArma;
			return true;
		}

		public enum Persecucion { SacarTrabajo, Ir, SoltarYSacar, Esperar, PasarPorEncima }
		public static Persecucion Perseguir(bool hayBlanco, bool enSuCelda, System.Func<bool> irHacia, byte banderas32,
			(int X, int Y) celda, (int Dx, int Dy) direccion, out (int X, int Y) meta)
		{
			meta = default;
			if (!hayBlanco)
				return Persecucion.SacarTrabajo;
			if (!enSuCelda)
				return irHacia() ? Persecucion.Ir : Persecucion.SoltarYSacar;
			if ((banderas32 & 0x13) != 0)
				return Persecucion.Esperar;
			meta = (celda.X + direccion.Dx * 2, celda.Y + direccion.Dy * 2);
			return Persecucion.PasarPorEncima;
		}



		// devuelve el nuevo blanco del enlace 1 (o null = sin cambio)
		public static T AdquirirMisil<T>(bool enEditor, ref byte espera, T enlace1, T enlace17, System.Func<T, bool> aAlcance,
			System.Func<T> buscar) where T : class
		{
			if (enEditor)
				return null;
			if (espera != 0)
			{
				espera--;
				return null;
			}
			if (enlace1 != null)
				return null;
			if (enlace17 != null && aAlcance(enlace17))
				return enlace17;
			return buscar();
		}
	}
}
