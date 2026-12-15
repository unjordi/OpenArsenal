namespace OpenArsenal.Logica.Unidades
{


	public static class Transporte
	{

		public static readonly (int Dx, int Dy)[][] VecinosMuelle =
		{
			new[] { (1, 0), (-1, 0), (2, 0), (-2, 0), (3, 0), (-3, 0) },
			new[] { (0, 1), (0, -1), (0, 2), (0, -2), (0, 3), (0, -3) },
		};




		// EMBARCAR EN UNA CELDA (FUN_00467064, vslot 0x4a0 del Transport y el Hovercraft): si la celda no es válida (vslot 0x494 =
		// FUN_0042f7de, que entonces limpia los trabajos) no hace nada; si no: +0x33 |= 0x20, meta (+0x5e) = la celda de agua frente al
		// muelle (FUN_00467005), variable 1 = la celda (con los bytes cruzados, FUN_00471b00) y apila WtBoard 0x1d, 0x24, AlignBch 0x1e y
		// GoBoard 0x1c (corre primero).
		public static readonly int[] TrabajosEmbarcar = { 0x1d, 0x24, 0x1e, 0x1c };
		public static bool Embarcar(bool celdaValida, ref int banderas33, System.Action<int[]> apilar)
		{
			if (!celdaValida)
				return false;
			banderas33 |= 0x20;
			apilar(TrabajosEmbarcar);
			return true;
		}

		// ALINEARSE AL MUELLE (FUN_00466d42, vslot 0x424 = AlignBch del Transport y el Hovercraft): detenido (+0x30 sin 0x110008) toma el
		// tile de la celda de la variable 1 y fija el rumbo meta (+0x4c) de cara al muelle — 0x4a → 4, 0x4d → 12, 0x50 → 8, 0x53 → 0; otro
		// tile lo deja —, empieza a girar (+0x32 |= 2), se inmoviliza (FUN_0045480a) y saca el trabajo. En movimiento, nada.
		public static bool AlinearAlMuelle(int banderas30, int tile, ref int rumboMeta, ref int banderas32)
		{
			if ((banderas30 & 0x110008) != 0)
				return false;
			switch ((ushort)tile)
			{
				case 0x4a: rumboMeta = 4; break;
				case 0x4d: rumboMeta = 0xc; break;
				case 0x50: rumboMeta = 8; break;
				case 0x53: rumboMeta = 0; break;
			}

			banderas32 |= 2;
			return true;
		}

		// ABRIR LA RAMPA (trabajo 0x24 del Transport/Hovercraft, FUN_00466dfd): detenido (+0x30 sin 0x20008) cambia el sprite (+0x14) al
		// de rampa abierta de su lado — base por rumbo meta (+0x4c): 0 → 0x22, 4 → 0x10, 8 → 0x2b, 12 → 0x19 (otro, sin cambio), menos el
		// rumbo actual (+0x4d) —, +0x30 |= 0x40000008 y saca el trabajo.
		public static bool AbrirRampa(ref int banderas30, int rumboMeta, int rumbo, ref int sprite)
		{
			if ((banderas30 & 0x20008) != 0)
				return false;
			int? baseSprite = (byte)rumboMeta switch { 0 => 0x22, 4 => 0x10, 8 => 0x2b, 12 => 0x19, _ => null };
			if (baseSprite is int b)
				sprite = (ushort)(sprite + (b - (byte)rumbo));
			banderas30 |= 0x40000008;
			return true;
		}

		// TICK DEL TRANSPORTE (FUN_00466add, vslot 0x380 del Transport/Hovercraft): sin +0x33 & 0xc0 es el tick terrestre (FUN_0042ca59).
		// Con ella se inmoviliza y anima la RAMPA cada 3 ticks (espera +0x4e = 2): abriendo (+0x30 & 8 sin 0x80000000) el cuadro +0x70 sube
		// hasta 7 y entonces quita +0x30 & 8; cerrando (+0x30 & 0x80000000) baja hasta 0 y entonces vuelve al sprite base de su tipo (tabla
		// de unidades −2), +0x30 &= 0x3ffffef7 y el rumbo (+0x4d) = la meta (+0x4c). Al final, +0x32 &= 0xfcdf.
		public enum TickTransporte { Terrestre, Rampa }
		public static TickTransporte Tick(int banderas33, ref int banderas30, ref int banderas32, ref int espera, ref int cuadro, int spriteBase,
			ref int sprite, int rumboMeta, ref int rumbo)
		{
			if ((banderas33 & 0xc0) == 0)
				return TickTransporte.Terrestre;
			if ((byte)espera != 0)
				espera = (byte)(espera - 1);
			else if ((banderas30 & unchecked((int)0x80000008)) != 0)
			{
				var cerrando = (banderas30 & unchecked((int)0x80000000)) != 0;
				var f = (byte)cuadro;
				if (!cerrando && f > 6)
					banderas30 &= ~8;
				else if (cerrando && f == 0)
				{
					sprite = (ushort)spriteBase;
					banderas30 &= 0x3ffffef7;
					rumbo = (byte)rumboMeta;
				}
				else
				{
					cuadro = (byte)(cerrando ? f - 1 : f + 1);
					espera = 2;
				}
			}

			banderas32 &= 0xfcdf;
			return TickTransporte.Rampa;
		}

		// ESPERAR A BORDO (FUN_00466e59, vslot 0x428 = WtBoard del Transport y el Hovercraft): quita +0x30 & 0x10; si el contador del
		// estado (nibble 0xf, vslot 0xf4) está en 0 ya nadie sube: +0x30 sin 0x20000000 y con 0x80000000 y saca el trabajo (el ocio sin más
		// trabajos es ~FUN_0042f78d). Si aún suben, sin +0x30 & 8 ni el estado 0x20, +0x30 |= 0x10.
		public static bool EsperarAbordo(ref int banderas30, bool subiendo, bool estado20)
		{
			banderas30 &= ~0x10;
			if (!subiendo)
			{
				banderas30 = (banderas30 & ~0x20000000) | unchecked((int)0x80000000);
				return true;
			}

			if ((banderas30 & 8) == 0 && !estado20)
				banderas30 |= 0x10;
			return false;
		}


		// RUTA DE FERRY entre la parada 1 (variable 5) y la 2 (variable 6); destino = la variable con sus bytes cruzados (FUN_00471ae9).
		// · Ir a una parada (FUN_004671f0): a la 1 → reemplaza el trabajo por 0x2f y +0x33 |= 0x10; a la 2 → 0x30 y +0x33 &= ~0x10. Con
		//   +0x30 & 0x40 se detiene (vslot 0x1ac); si no, va a descargar al muelle del destino (FUN_004670d8).
		// · En la parada (FUN_0046726c, vslot 0x42c de Transport/Hovercraft): la espera (variable 0x14, 500 si no existe) baja 1 si no es 0;
		//   si vslot 0xf4(0xf) es 0, con +0x30 & 0x40 y espera ≠ 0, sigue esperando (+0x30 |= 0x2000000). Si no, borra la espera y toma el
		//   tramo siguiente: desde la 1 → trabajo 0x31 hacia la 2 (+0x33 &= ~0x10); desde la 2 → 0x32 hacia la 1 (+0x33 |= 0x10); con vslot
		//   0xf4(0xf) ≠ 0 y sin ir ya a ese destino (vslot 0x494 "BoardFerry"), zarpa (vslot 0x4a0).
		public readonly struct Tramo
		{
			public readonly int Trabajo, Variable;
			public readonly bool HaciaParada1;
			public Tramo(int trabajo, int variable, bool haciaParada1) { Trabajo = trabajo; Variable = variable; HaciaParada1 = haciaParada1; }
		}

		public static Tramo IrAParada(bool aLaDos) => aLaDos ? new Tramo(0x30, 6, false) : new Tramo(0x2f, 5, true);


	}
}
