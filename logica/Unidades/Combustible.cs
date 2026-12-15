using System;

namespace OpenArsenal.Logica.Unidades
{
	// COMBUSTIBLE de una unidad de tierra/mar (docs/diseno-juego.md §Combustible). Del exe:
	//  · por celda recorrida (FUN_0042c8ff): combustible −= 24 / velocidad (byte +0xf de la tabla, DAT_004b91f1); si queda < 1 → 0 y SIN COMBUSTIBLE
	//    (+0x31 |= 0x40): la unidad queda inmóvil.
	//  · vuelta a repostar (FUN_0042e194): si el stock del dueño > capacidad y quedan < capacidad/3 → a la refinería propia más cercana a
	//    ≤ 50 de ruta (FUN_0042e126).
	//  · al repostar (FUN_0042dc77): si el stock alcanza para lo que falta → se llena y se cobra; si no, sube a 100 sin cobrar.
	//  · el Gas Truck le suma hasta la capacidad (vslot 0x2d0 = FUN_0041943c).
	public sealed class Combustible
	{
		public const int MinimoSinStock = 100;

		public int Capacidad { get; }
		public int Velocidad { get; }
		public int Actual { get; private set; }
		public bool Sin => Capacidad > 0 && Actual <= 0;

		public Combustible(int capacidad, int velocidad)
		{
			Capacidad = capacidad;
			Velocidad = velocidad;
			Actual = capacidad;
		}

		public void Fijar(int valor) => Actual = Math.Clamp(valor, 0, Capacidad);


		public void Recargar(int cantidad) => Actual = Math.Min(Capacidad, Actual + Math.Max(0, cantidad));

		public bool DebeVolver(int stock) => Capacidad > 0 && !Sin && stock > Capacidad && Actual < Capacidad / 3;

		// devuelve lo que se cobra del stock
		public int Repostar(int stock)
		{
			var falta = Capacidad - Actual;
			if (stock >= falta)
			{
				Actual = Capacidad;
				return falta;
			}

			if (Actual < MinimoSinStock)
				Actual = MinimoSinStock;
			return 0;
		}
	}

	// COMBUSTIBLE DE AVIONES (FUN_004061ae): en vuelo −1 por tick mientras > 49; sin aeródromo propio (vslot 0x3f4) y < 50 → se estrella;
	// si velocidad × (combustible − 50) < distancia en px al aeródromo → vuelve. En el aeródromo llena min(falta, stock) y lo cobra
	// (FUN_00408354).
	public sealed class CombustibleAvion
	{
		public const int Reserva = 50;


		public int Capacidad { get; }
		public int Velocidad { get; }
		public int Actual { get; private set; }

		public CombustibleAvion(int capacidad, int velocidad)
		{
			Capacidad = capacidad;
			Velocidad = velocidad;
			Actual = capacidad;
		}

		public void Fijar(int valor) => Actual = Math.Clamp(valor, 0, Capacidad);



		public bool DebeVolver(int distanciaPx) => Velocidad * (Actual - Reserva) < distanciaPx;

		// FUN_0040617d (vslot 0x404): ¿llega a esa distancia? distancia < velocidad (+0xf de la tabla) × (combustible − 50), estricto
		public bool Alcanza(int distanciaPx) => distanciaPx < Velocidad * (Actual - Reserva);

		// ¿PUEDE ATACAR este blanco? (clase Flying, FUN_00407b90, vslot 0x310): sin blanco o con el blanco SUMERGIDO (vslot 0x3c) no. Si
		// no, le alcanza el combustible (Alcanza) para la distancia hasta el blanco (~FUN_004313d7, u16) más, si tiene base (vslot 0x3f4),
		// la del blanco a la base (u16).
		// BASE DEL AVIÓN EN VUELO (FUN_004060b7, vslot 0x3f4): conserva su base (enlace 4) salvo que esté viva (vslot 0x24) con +0x30 & 0x22,
		// en cuyo caso la suelta. Sin base: si tenía +0x30 & 0x400000 la apaga y se detiene (vslot 0x1ac); toma el aeródromo propio más
		// cercano (FUN_0040e6e0) y lo fija como base solo si el combustible le alcanza a su distancia (Chebyshev en px, FUN_004313d7;
		// vslot 0x404 = Alcanza). Devuelve la base (null = ninguna) y si hay que detenerse.
		public (T Base, bool Detener) BaseDelAvion<T>(T enlace, bool enlaceVivo, int enlace30, ref int banderas30, Func<T> masCercano,
			Func<T, int> distanciaPx) where T : class
		{
			if (enlace != null && !(enlaceVivo && (enlace30 & 0x22) != 0))
				return (enlace, false);
			var detener = false;
			if ((banderas30 & 0x400000) != 0)
			{
				banderas30 &= ~0x400000;
				detener = true;
			}
			var b = masCercano();
			return b != null && Alcanza(distanciaPx(b) & 0xffff) ? (b, detener) : (null, detener);
		}

		public bool PuedeAtacar(bool hayBlanco, bool blancoSumergido, int distanciaAlBlanco, int? distanciaBlancoABase) =>
			hayBlanco && !blancoSumergido && Alcanza((distanciaAlBlanco & 0xffff) + ((distanciaBlancoABase ?? 0) & 0xffff));

		// FUN_00403e29 (vslot 0x4b4): hay stock para despegar si cubre lo que le falta; a la CPU (vslot 0xe8 = ~FUN_004547b5, registro +1)
		// le bastan 5000. Si no: FUN_00403e70 (vslot 0x4b8) no despega y avisa 0x36a "Need fuel to take off" (vida 10) a su dueño.
		public const int AvisoSinCombustible = 0x36a;

	}

	// GAS TRUCK (0x47308d): con stock de combustible ≥ 5000 recarga a unidades propias (o de aliados que se atiendan) que tengan menos
	// de la mitad (vslot 0x9c), dentro de su espiral de 13×13; 200 por impacto (arma 46), recarga 10 ticks; sin candidata espera 50.
	public static class CamionCisterna
	{
		public const int Carga = 200, Recarga = 10, Radio = 6;

		// FUN_00419369 (vslot 0x9c de las 54 clases de unidad): combustible +0x52 < capacidad (+8 de la tabla) >> 1
		public static bool Necesita(int actual, int capacidad) => actual < capacidad / 2;

	}
}
