using System;

namespace OpenArsenal.Logica.Unidades
{
	// TORRETA DE BARCO DE GUERRA (FUN_00467ac8, vslot 0x49c de Destroyer/Cruiser/Battleship/Warship), cada tick:
	//  · con la espera (+0x71) > 0 solo la descuenta.
	//  · SIN blanco (enlace 0): si no está en movimiento (+0x32 & 3 = 0) no hace nada; si no, la torreta (+0x70) vuelve al casco (+0x4d):
	//    a menos de 2 (resta SIN envolver) se alinea de golpe; si no, un paso hacia él.
	//  · CON blanco: fuera de tiro (vslot 0x168) lo suelta. Si la torreta ya apunta al rumbo del blanco (~FUN_0041a9f8; se comparan las
	//    diferencias contra el casco) DISPARA (vslot 0x330). Si no, el paso siguiente de la torreta (±1 hacia el blanco) pasaría de ±6 del
	//    casco → gira el CASCO hacia el blanco cada "giro" ticks (+0x4e; tabla de unidades, 0x4b91f4), salvo que esté en movimiento
	//    (+0x32 & 0x13); si no, la torreta da el paso.
	//  · Cada paso de la torreta deja la espera en 2 (gira 1 rumbo cada 3 ticks).
	public sealed class TorretaBarco
	{
		public const int EsperaPaso = 2, MaxDesvio = 6;

		public int Torreta, Casco, Espera, EsperaCasco;

		public enum Accion { Nada, Dispara, SoltarBlanco }

		public Accion Tick(bool hayBlanco, bool aTiro, int rumboAlBlanco, int banderas32, int giroCasco)
		{
			if (Espera != 0)
			{
				Espera--;
				return Accion.Nada;
			}
			if (!hayBlanco)
			{
				if ((banderas32 & 3) == 0)
					return Accion.Nada;
				if (Math.Abs(Casco - Torreta) < 2)
				{
					Torreta = Casco;
					return Accion.Nada;
				}
				Rumbo.Paso(ref Torreta, Casco);
				Espera = EsperaPaso;
				return Accion.Nada;
			}
			if (!aTiro)
				return Accion.SoltarBlanco;
			var aBlanco = Rumbo.Diferencia(Casco, rumboAlBlanco);
			var aTorreta = Rumbo.Diferencia(Casco, Torreta);
			if (aBlanco == aTorreta)
				return Accion.Dispara;
			var nueva = (aBlanco - aTorreta < 1 ? Torreta - 1 : Torreta + 1) & 15;
			if (Math.Abs(Rumbo.Diferencia(Casco, nueva)) > MaxDesvio)
			{
				if ((banderas32 & 0x13) != 0)
					return Accion.Nada;
				if (EsperaCasco == 0)
				{
					Rumbo.Paso(ref Casco, rumboAlBlanco);
					EsperaCasco = giroCasco;
				}
				else
					EsperaCasco--;
				return Accion.Nada;
			}
			Torreta = nueva;
			Espera = EsperaPaso;
			return Accion.Nada;
		}
	}

	// TORRETA DE POPA del ACORAZADO (FUN_00468bef, vslot 0x4a8): la misma mecánica que TorretaBarco pero mirando hacia ATRÁS — su
	// referencia es el rumbo OPUESTO al casco (tabla 0x4ba3ec = (casco + 8) & 15) — y con su propia espera (+0x73) y recarga (+0x74):
	//  · con la espera > 0 solo la descuenta;
	//  · SIN blanco: si el barco no se mueve (+0x32 & 3 = 0) nada; a menos de 2 del opuesto se alinea de golpe; si no, un paso (y espera);
	//  · CON blanco: fuera de tiro (vslot 0x168) lo suelta; sin rumbo al blanco (0xff) nada. Alineada (misma diferencia contra el
	//    opuesto) → con la recarga en 0 DISPARA el arma 0xf (sonido y recarga del arma), si no, nada. Si el paso siguiente pasaría de ±6
	//    del opuesto, gira el CASCO para darle la POPA al blanco (hacia el opuesto del rumbo al blanco) cada giro + 1 ticks (+0x4e, giro de
	//    la tabla del acorazado, 0x4b99d4), salvo que se mueva (+0x32 & 0x13); si no, la torreta da el paso (y espera).
	public sealed class TorretaPopa
	{
		// FIJAR LA TORRETA de los barcos de guerra (FUN_00467ab7, vslot 0x320): torreta (+0x70) = rumbo y la de popa (+0x72) = rumbo − 8.
		public static (int Torreta, int Popa) Fijar(int rumbo) => ((byte)rumbo, ((byte)rumbo - 8) & 0xf);

		public const int EsperaPaso = 2, MaxDesvio = 6, ArmaPopa = 0xf;

		public int Torreta, Espera, Recarga;

		public enum Accion { Nada, Dispara, SoltarBlanco }

		static int Opuesto(int rumbo) => (rumbo + 8) & 15;

		public Accion Tick(ref int casco, ref int esperaCasco, bool hayBlanco, bool aTiro, int rumboAlBlanco, int banderas32, int giroCasco,
			int recargaArma)
		{
			if (Espera != 0)
			{
				Espera--;
				return Accion.Nada;
			}
			var popa = Opuesto(casco);
			if (!hayBlanco)
			{
				if ((banderas32 & 3) == 0)
					return Accion.Nada;
				if (Math.Abs(popa - Torreta) < 2)
				{
					Torreta = popa;
					return Accion.Nada;
				}
				Rumbo.Paso(ref Torreta, popa);
				Espera = EsperaPaso;
				return Accion.Nada;
			}
			if (!aTiro)
				return Accion.SoltarBlanco;
			if (rumboAlBlanco == 0xff)
				return Accion.Nada;
			var aBlanco = Rumbo.Diferencia(popa, rumboAlBlanco);
			var aTorreta = Rumbo.Diferencia(popa, Torreta);
			if (aBlanco == aTorreta)
			{
				if (Recarga != 0)
					return Accion.Nada;
				Recarga = recargaArma;
				return Accion.Dispara;
			}
			var nueva = (aBlanco - aTorreta < 1 ? Torreta - 1 : Torreta + 1) & 15;
			if (Math.Abs(Rumbo.Diferencia(popa, nueva)) > MaxDesvio)
			{
				if ((banderas32 & 0x13) != 0)
					return Accion.Nada;
				if (esperaCasco == 0)
				{
					Rumbo.Paso(ref casco, Opuesto(rumboAlBlanco));
					esperaCasco = giroCasco;
				}
				else
					esperaCasco--;
				return Accion.Nada;
			}
			Torreta = nueva;
			Espera = EsperaPaso;
			return Accion.Nada;
		}
	}
}
