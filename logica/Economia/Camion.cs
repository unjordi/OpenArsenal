using System.Collections.Generic;

namespace OpenArsenal.Logica.Economia
{
	// CAMIÓN (TruckObj, vtable 0x4a5dc4) y TANQUERO — docs/diseno-juego.md §Camión.
	//  · enlaces propios: rol 8 = su mina (o plataforma), rol 10 = su fundición (o refinería).
	//  · orden del jugador (FUN_00418e9c / FUN_00418f35, estado 0x29 AUTO): clic sobre una fundición PROPIA → su mina enlazada o la MINA
	//    más cercana de cualquiera (FUN_0040e645, ruta ≤ 50); clic sobre una mina → su fundición enlazada o la FUNDICIÓN PROPIA más cercana.
	//  · ciclo: 0x498 ir a la mina → 0x49c cargado → 0x4a0 ir a la fundición → 0x4a4 llegó → DESCARGA (FUN_00472e22, un frame por tick
	//    0..7): en el frame 3 acredita vslot 0x124(recurso, 1000); tras el 7 vuelve a la mina.
	public static class Camion
	{
		public const int Carga = 1000, DistanciaMax = 50;

		public enum Clic { Nada, Origen, DestinoPropio }

		public static Clic Clasificar(bool esOrigen, bool esDestino, bool propio) =>
			esDestino && propio ? Clic.DestinoPropio : esOrigen ? Clic.Origen : Clic.Nada;

		// candidatos con su largo de ruta desde el objetivo; ruta 0 hacia otro edificio = sin ruta. Gana el primero con la ruta más corta ≤ max.
		public static T MasCercano<T>(IEnumerable<(T Item, int Ruta, bool EsElMismo)> candidatos, int max = DistanciaMax) where T : class
		{
			T mejor = null;
			var mejorD = int.MaxValue;
			foreach (var (item, d, mismo) in candidatos)
			{
				if (d == 0 && !mismo)
					continue;
				if (d <= max && d < mejorD)
				{
					mejor = item;
					mejorD = d;
				}
			}

			return mejor;
		}
	}

	// TRABAJOS PROPIOS DEL CAMIÓN (vtable de Truck):
	// · 0x498 (FUN_00472ed7): con mina enlazada (rol 8) reemplaza el trabajo por 0x2b (Exploit2); sin ella saca el trabajo.
	// · 0x49c (FUN_00472f09): +0x30 |= 0x20, +0x14 = 0x4a8 y saca el trabajo.
	// · 0x4a0 (FUN_00472f1b): si +0x30 no tiene 0x10000 ni 0x100000, +0x30 |= 0x20000, +0x4c = 10 y reemplaza el trabajo por 0x2d (Supply2).
	public interface ITrabajosCamion
	{
		bool TieneMina { get; }               // vslot 0x1f4(8)
		int Banderas30 { get; set; }          // +0x30
		int Campo14 { get; set; }             // +0x14
		int Campo4c { get; set; }             // +0x4c (byte)
		void Reemplazar(int trabajo);         // vslot 0x1c0
		void Sacar();                         // vslot 0x1bc
	}

	public static class TrabajosCamion
	{
		public const int Exploit2 = 0x2b, Supply2 = 0x2d, Base4a8 = 0x4a8, Cuenta4c = 10;

		public static void IrALaMina(ITrabajosCamion c)
		{
			if (c.TieneMina)
				c.Reemplazar(Exploit2);
			else
				c.Sacar();
		}

		public static void Paso49c(ITrabajosCamion c)
		{
			c.Banderas30 |= 0x20;
			c.Campo14 = Base4a8;
			c.Sacar();
		}

		// LLEGAR A LA FUNDICIÓN (FUN_00472f3c, vslot 0x4a4): solo sin +0x30 & 0x20000: saca el trabajo y, con fundición (enlace 10): base
		// de sprite 0x4b8 (la descarga), espera (+0x4e) 2, rumbo (+0x4d) 0 y +0x30 = (+0x30 & ~0x20) | 8. Devuelve si empieza a descargar.
		public const int BaseDescarga = 0x4b8;
		public static bool LlegarAFundicion(ITrabajosCamion c, bool hayFundicion, ref int espera, ref int rumbo)
		{
			if ((c.Banderas30 & 0x20000) != 0)
				return false;
			c.Sacar();
			if (!hayFundicion)
				return false;
			c.Campo14 = BaseDescarga;
			espera = 2;
			rumbo = 0;
			c.Banderas30 = (c.Banderas30 & ~0x20) | 8;
			return true;
		}

		public static void Paso4a0(ITrabajosCamion c)
		{
			if ((c.Banderas30 & 0x110000) != 0)
				return;
			c.Banderas30 |= 0x20000;
			c.Campo4c = Cuenta4c;
			c.Reemplazar(Supply2);
		}
	}


}
