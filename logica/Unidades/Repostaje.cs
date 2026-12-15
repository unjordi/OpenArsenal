namespace OpenArsenal.Logica.Unidades
{
	// REPOSTAJE con el arma de combustible (arma 46 del Gas Truck; clase Ground).
	// · Un paso (FUN_0042de42, vslot 0x438) sobre la unidad blanco: sin blanco o con el blanco LLENO (+0x52 = capacidad de su tabla)
	//   → devuelve falso (el trabajo que lo llamó decide qué hacer). Si el stock de combustible del dueño no alcanza para un tiro
	//   (vslot 0x11c con el recurso 2 y la cantidad +8 del arma: avisa 0xfc "insufficient fuel" a su dueño) → verdadero sin hacer nada.
	//   Si alcanza: marca al blanco "en repostaje" (0x200) y, a menos de 3 celdas, lo deja QUIETO (~FUN_0045480a: la misma bandera 0x100
	//   que inmoviliza sin combustible). A tiro (vslot 0x168): con la recarga en 0 cobra el tiro (vslot 0x128), dispara el proyectil de
	//   combustible y la recarga vuelve a la del arma (+2); si no, la recarga baja 1. Fuera de tiro se acerca (vslot 0x460) y devuelve lo
	//   que ese avance devuelva.
	// · FuelAtak (trabajo 0x27, FUN_0042dfaf, vslot 0x43c): un paso sobre su enlace 3; si devuelve falso → aborta (vslot 0x1ac).
	// · AutoFuel (trabajo 0x4a, FUN_0042df93, vslot 0x440): un paso sobre SÍ MISMA; si devuelve falso → saca el trabajo.
	// · WaitGas (trabajo 0x38, FUN_0042df7b, vslot 0x3ec): si ya tiene combustible quita la espera (+0x30 &= ~0x4000) y saca el trabajo;
	//   si no, se queda quieta (0x100).
	public static class Repostaje
	{
		public const int DistanciaInmoviliza = 3;
		public const int AvisoSinCombustible = 0xfc;

		public struct Paso
		{
			public bool Sigue;            // valor de vuelta del vslot 0x438
			public bool AvisoSinStock;    // mensaje 0xfc al dueño
			public bool MarcaEnRepostaje; // 0x200 al blanco
			public bool Inmoviliza;       // 0x100 al blanco
			public bool Dispara;          // cobra costo y dispara
			public bool Acercarse;        // vslot 0x460
		}

		// recarga = +0x54 de la unidad (se actualiza aquí); acercarse = lo que devolvería el avance si toca acercarse
		public static Paso Dar(bool hayBlanco, int combustibleBlanco, int capacidadBlanco, int stock, int costoTiro, int distCeldas,
			bool aTiro, ref int recarga, int recargaArma, bool resultadoAcercarse)
		{
			var p = new Paso();
			if (!hayBlanco || combustibleBlanco == capacidadBlanco)
				return p;
			if (stock < costoTiro)
			{
				p.AvisoSinStock = true;
				p.Sigue = true;
				return p;
			}
			p.MarcaEnRepostaje = true;
			p.Inmoviliza = (byte)distCeldas < DistanciaInmoviliza;
			if (aTiro)
			{
				if (recarga == 0)
				{
					p.Dispara = true;
					recarga = recargaArma;
				}
				else
					recarga--;
				p.Sigue = true;
				return p;
			}
			p.Acercarse = true;
			p.Sigue = resultadoAcercarse;
			return p;
		}


		// FuelAtak / AutoFuel: qué hace el trabajo cuando el paso devuelve falso
		public enum AlTerminar { Seguir, Abortar, SacarTrabajo }
		public static AlTerminar FuelAtak(bool sigue) => sigue ? AlTerminar.Seguir : AlTerminar.Abortar;
		public static AlTerminar AutoFuel(bool sigue) => sigue ? AlTerminar.Seguir : AlTerminar.SacarTrabajo;



		// AL TERMINAR DE REPOSTAR (FUN_0042df4e, vslot 0x3e8 de Ground): si la unidad reparte combustible (vslot 0x54; falso en la
		// clase base) da antes un paso de repostaje (vslot 0x438 = Dar); luego, con combustible (+0x52 != 0) quita la espera
		// (+0x30 &= ~0x4000); sin él queda inmóvil (0x100, ~FUN_0045480a).
		public static (bool PasoDeRepostaje, bool QuitaEspera, bool Inmoviliza) AlTerminarRepostaje(bool reparte, int combustible) =>
			(reparte, combustible != 0, combustible == 0);
	}
}
