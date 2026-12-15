namespace OpenArsenal.Motor.Unidades
{
	// APAGAR (Fire Boat 20 y Fire Engine 3): la orden 0x2d8 y el trabajo 0x43.
	public sealed partial class Unidad
	{
		/// <summary>Trabajo de GroundObj que apaga (y riega mientras esté dañado) el objeto del enlace 3: 0x430 = FUN_0042ddaa.</summary>
		public const int TrabajoApagar = 0x43;

		/// <summary>vslot 0x16c(1) del objeto: vida (+0x26) menor que la máxima de su tabla (edificios FUN_0040bd21, unidades FUN_0041960b);
		/// la da la partida.</summary>
		public System.Func<object, bool> Danado = _ => false;

		/// <summary>El objeto de la rejilla tal como lo enlaza el Motor (el edificio en vez de su objeto quieto); lo da la partida.</summary>
		public System.Func<object, object> ObjetoDe = o => o;

		// 0x468 del Fire Engine y del Fire Boat = FUN_004734ad(grupo): se acerca hasta 7 celdas (0x464) a la 0xc4 del grupo = FUN_00426b16:
		// su punto 0 (+0x78) si es de tierra (0x2c = FUN_00426b37: +0x48 distinto de 3 y de 6), si no su punto 1 (+0x7a)
		bool SeguirGrupoBombero(Edificio g) => AcercarseHasta(7, (byte)g.Encargo is 3 or 6 ? g.Puntos[1] : g.Puntos[0]);

		// 0x2d8 = FUN_00419487: el objeto recibe la palabra 0x400 (0xf8), enlace 3 = él y empuja apagar (0x43)
		void OrdenApagar(object o)
		{
			o = ObjetoDe(o);
			if (!PonerPalabra(o, 0x400))
			{
				AFrontera(0x2d8);
				return;
			}

			Trabajos.Enlazar(3, o);
			Trabajos.Empujar(TrabajoApagar);
		}

		// 0x430 = FUN_0042ddaa: con el enlace 3 dañado (0x16c(1)) le pone la palabra 0x400; a tiro (0x168): enlace 0 = él, para (0x39c) y
		// +0x33 |= 2; si no, se le acerca (0x460) y, si sigue, suena el 0x3a (extra 0x14) en su celda. Sin enlace 3, sin daño o
		// sin poder acercarse: TskAbort.
		void Apagar()
		{
			var b = Trabajos.Enlace<object>(3);
			if (b != null && Danado(b))
			{
				if (!PonerPalabra(b, 0x400))
				{
					AFrontera(0x430);
					return;
				}

				if (ATiro(this, b))
				{
					Trabajos.Enlazar(0, b);
					Movil.Detener();
					Movil.Banderas |= Movil.Estado.Ocioso;
					return;
				}

				if (Acercarse(b))
				{
					SonidoEn(0x3a, Movil.Celda, 0x14);
					return;
				}
			}

			Abortar();
		}
	}
}
