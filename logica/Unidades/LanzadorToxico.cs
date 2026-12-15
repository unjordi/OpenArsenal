namespace OpenArsenal.Logica.Unidades
{
	// LANZADOR TÓXICO (Toxic Lnchr, FUN_0047141f, vslot 0x31c). Cada tick descuenta la recarga (+0x54); con +0x30 & 8 (lanzador arriba)
	// queda inmóvil (FUN_0045480a); con +0x30 & 0x30000 no hace nada más.
	// · Con blanco (+0x30 & 0x80000 y enlace 0) a tiro (0x168) y rumbo válido:
	//   - el casco (+0x4d) lo mira → +0x30 |= 8; con la espera (+0x4e) en 0: lanzador ARRIBA (sprite +0x14 > 0x12ff) y recarga en 0 →
	//     DISPARA (vslot 0x330), +0x32 &= ~8, espera 12, evento de puntuación 0xd (FUN_00462d3d) y aviso 0x318 "Reporting incoming
	//     missile" al dueño del blanco (FUN_00442f75, 0x14, su celda) (eso, el +0x32 y la inmovilidad los hace el adaptador); si no está arriba, sube un cuadro (+0x10) y espera 12.
	//   - no lo mira y el lanzador está abajo (sin +0x30 & 8) → gira el casco un paso cada giro + 1 ticks (giro del tipo 14 = 7).
	//   - fuera de tiro → suelta el enlace 0 y BAJA.
	// · Sin blanco (o lanzador arriba sin mirarlo): BAJA: con la espera en 0, si el sprite ya está en ≤ 0x12e0 apaga +0x30 & 8; si no,
	//   baja un cuadro (−0x10) y espera 12. Con espera > 0 la descuenta.
	public static class LanzadorToxico
	{
		public const int SpriteAbajo = 0x12e0, SpriteArriba = 0x1300, Cuadro = 0x10, Espera = 0xc, GiroTipo14 = 7;

		public const int AvisoMisil = 0x318;

		public enum Paso { Nada, Disparar, Subir, Bajar, Abajo, Girar, Esperar }

		public static Paso Tick(ref int recarga, ref int banderas30, ref int sprite, ref int espera, ref int casco, bool hayBlanco,
			bool aTiro, int rumboAlBlanco, out bool inmovil, out bool soltar)
		{
			if ((short)recarga != 0)
				recarga = (short)(recarga - 1);
			inmovil = (banderas30 & 8) != 0;
			soltar = false;
			if ((banderas30 & 0x30000) != 0)
				return Paso.Nada;
			if ((banderas30 & 0x80000) != 0 && hayBlanco)
			{
				if (!aTiro)
					soltar = true;
				else
				{
					if (rumboAlBlanco == Rumbo.Ninguno)
						return Paso.Nada;
					if ((byte)casco == rumboAlBlanco)
					{
						banderas30 |= 8;
						if ((byte)espera != 0)
							return Esperar(ref espera);
						if ((ushort)sprite > SpriteArriba - 1)
						{
							if ((short)recarga != 0)
								return Paso.Nada;
							espera = Espera;
							return Paso.Disparar;
						}
						sprite = (ushort)(sprite + Cuadro);
						espera = Espera;
						return Paso.Subir;
					}
					if ((banderas30 & 8) == 0)
					{
						if ((byte)espera != 0)
							return Esperar(ref espera);
						Rumbo.Paso(ref casco, rumboAlBlanco);
						espera = GiroTipo14;
						return Paso.Girar;
					}
				}
			}
			// bajar
			if ((byte)espera != 0)
				return Esperar(ref espera);
			if ((ushort)sprite < SpriteAbajo + 1)
			{
				banderas30 &= ~8;
				return Paso.Abajo;
			}
			sprite = (ushort)(sprite - Cuadro);
			espera = Espera;
			return Paso.Bajar;
		}

		static Paso Esperar(ref int espera)
		{
			espera = (byte)(espera - 1);
			return Paso.Esperar;
		}
	}
}
