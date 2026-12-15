using System.Collections.Generic;

namespace OpenArsenal.Logica.Unidades
{
	// El portaaviones visto por su lanzamiento. Estado = EstadoObjeto (vslot 0xf4 consulta, 0xf8 pone).
	public interface IPortaaviones<T> where T : class
	{
		bool Tiene(int b);
		void Poner(int b);
		bool TieneEfecto(int tipo);                  // vslot 0x224 (FUN_00455c33)
		void PonerEfecto(int tipo);                  // vslot 0x220(tipo, 1, 0xd, 1, 3, 2)
		void QuitarEfectos(int tipo);                // vslot 0x228
		void Lanzar(int tipoAvion);                  // vslot 0x498 (FUN_004667e5)
		T Enlace(int rol);                           // vslot 0x1f4
		void SoltarEnlace(int rol);                  // vslot 0x204
		bool FaltaCombustible(int minimo);           // vslot 0x11c(2, minimo): avisa si la caja de combustible no llega
		IEnumerable<T> Ocupantes { get; }            // los de su celda (FUN_00419028 / FUN_00419040)
		bool EnVuelo(T u);                           // vslot 0x38
		int TipoDe(T u);                             // vslot 0xa8
		int Banderas30De(T u);
		int Banderas30 { get; set; }
		int Espera { get; set; }                     // +0x54
		T Yo { get; }
		bool SoloSuperficie(T u);                    // vslot 0x74 del avión (cierto solo en el Air Fortress)
		void SacarDeCubierta(T u);                   // FUN_00421e49 sobre la lista de la celda + vslot 0x198 (menú de pasajeros)
		void FijarEnlace(T u, int rol, T a);         // vslot 0x200 del avión
		void Despegar(T u, int dx, int dy);          // +0x30 &= ~0x80, celda +0x34 = la del barco, posición = la del barco + (dx, dy)
		                                             // envuelta (FUN_0047ae16/37), vslot 0x3bc(meta +0x5e, trabajo actual)
	}

	public static class Portaaviones
	{
		public const int EsperaTrasDespegue = 0x14, SalidaDx = 0xd, SalidaDy = 1;

		// DESPEGUE (FUN_004667e5, vslot 0x498 del Carrier, el Hovercraft y el Transport): espera 20; toma el primer avión a bordo del tipo pedido sin +0x30 & 2 (si no hay, nada),
		// lo saca de la cubierta, quita +0x30 & 0x20 del barco y le pasa el blanco como enlace 3 (el aéreo, enlace 0x10, salvo que el avión
		// sea solo de superficie; si no, el 0 que no sea el propio barco) y al barco como enlace 4 (su base); sale en (+13, +1) px.
		public static T Despegue<T>(IPortaaviones<T> p, int tipo) where T : class
		{
			p.Espera = EsperaTrasDespegue;
			T avion = null;
			foreach (var u in p.Ocupantes)
				if (p.TipoDe(u) == tipo && (p.Banderas30De(u) & 2) == 0)
				{
					avion = u;
					break;
				}

			if (avion == null)
				return null;
			p.SacarDeCubierta(avion);
			p.Banderas30 &= ~0x20;
			var aereo = p.Enlace(0x10);
			var superficie = p.Enlace(0);
			if (aereo != null && !p.SoloSuperficie(avion))
				p.FijarEnlace(avion, 3, aereo);
			else if (superficie != null && superficie != p.Yo)
				p.FijarEnlace(avion, 3, superficie);
			p.FijarEnlace(avion, 4, p.Yo);
			p.Despegar(avion, SalidaDx, SalidaDy);
			return avion;
		}

		public const int Caza = 0x2f, Bombardero = 0x32, EfectoCaza = 3, EfectoBombardero = 4;
		public const int CombustibleMinimo = 1000, EsperaLanzamiento = 0x1e, EsperaSinAvion = 0x7d;

		// LANZAMIENTO (FUN_004665f5, vslot 0x31c del Carrier; lo llama su tick con rumbo 0). Con la espera en 0:
		//  · sin el estado 0x40: si tiene blanco (enlace 0x10 aéreo o 0 de superficie, el 0 en vuelo cuenta como aéreo), no está agotado
		//    (+0x30 & 0x40) y hay combustible ≥ 1000, busca un avión a bordo sin +0x30 & 2 (un bombardero solo con blanco de superficie):
		//    estado 0x10, y salvo con el estado 0x80, efecto de cubierta 3 (caza) o 4 (bombardero), espera 30 y estado 0x40. Sin avión
		//    útil: sin nadie a bordo marca agotado (+0x30 |= 0x40); suelta los enlaces 0 y 0x10 y espera 125.
		//  · con el estado 0x40: al terminar el efecto de cubierta lo quita y lanza el avión de su tipo.
		// Con espera, la descuenta y renueva el estado 0x40 como 0xc0. Al principio, el estado 0x20 se renueva mientras hay efecto.
		public static void Lanzamiento<T>(IPortaaviones<T> p) where T : class
		{
			if (p.Tiene(0x20) && (p.TieneEfecto(EfectoCaza) || p.TieneEfecto(EfectoBombardero)))
				p.Poner(0x20);
			if ((short)p.Espera != 0)
			{
				p.Espera = (short)(p.Espera - 1);
				if (p.Tiene(0x40))
					p.Poner(0xc0);
				return;
			}

			if (p.Tiene(0x40))
			{
				if (p.TieneEfecto(EfectoCaza))
				{
					p.QuitarEfectos(EfectoCaza);
					p.Lanzar(Caza);
				}
				else if (p.TieneEfecto(EfectoBombardero))
				{
					p.QuitarEfectos(EfectoBombardero);
					p.Lanzar(Bombardero);
				}

				return;
			}

			var aereo = p.Enlace(0x10);
			var superficie = p.Enlace(0);
			if ((p.Banderas30 & 0x40) != 0 || (aereo == null && superficie == null) || p.FaltaCombustible(CombustibleMinimo))
				return;
			if (superficie != null && p.EnVuelo(superficie))
			{
				aereo ??= superficie;
				superficie = null;
			}

			var hayAlguien = false;
			foreach (var u in p.Ocupantes)
			{
				hayAlguien = true;
				var efecto = p.TipoDe(u) == Bombardero ? EfectoBombardero : EfectoCaza;
				if ((p.Banderas30De(u) & 2) != 0 || (efecto == EfectoBombardero && superficie == null))
					continue;
				p.Poner(0x10);
				if (p.Tiene(0x80))
					return;
				p.PonerEfecto(efecto);
				p.Espera = EsperaLanzamiento;
				p.Poner(0x40);
				return;
			}

			if (!hayAlguien)
				p.Banderas30 |= 0x40;
			p.SoltarEnlace(0);
			p.SoltarEnlace(0x10);
			p.Espera = EsperaSinAvion;
		}
	}
}
