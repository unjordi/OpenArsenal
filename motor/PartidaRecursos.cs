namespace OpenArsenal.Motor
{
	/// <summary>Los depósitos de recursos del generador de mapas: bloques de tiles de mineral y manchas sueltas sobre el terreno vacío (tile 0xff).</summary>
	public sealed partial class Partida
	{
		/// <summary>DAT_004bc12f (FUN_00476a82): umbral de aparición de los depósitos.</summary>
		public byte DensidadRecursos = 0x50;

		/// <summary>FUN_0043e342: ¿el cuadrado de <paramref name="lado"/> × lado desde la celda es todo tile 0xff (palabra &amp; 0x1ff)?</summary>
		public bool BloqueVacio(int x, int y, int lado)
		{
			for (var j = 0; j < lado; j++)
				for (var i = 0; i < lado; i++)
					if ((Mundo.Celda(x + i, y + j) & 0x1ff) != 0xff)
						return false;
			return true;
		}

		/// <summary>FUN_0043e463: ¿alguna de las 8 vecinas (espiral 0x4c9978, 1–8) tiene un tile de mineral (0xe3–0xef)?</summary>
		public bool VecinaMineral(int x, int y)
		{
			for (var i = 1; i < 9; i++)
			{
				var (dx, dy) = Logica.Terreno.Disco.Celdas[i];
				var t = Mundo.Celda((sbyte)dx + x, (sbyte)dy + y) & 0x1ff;
				if (t > 0xe2 && t < 0xf0)
					return true;
			}

			return false;
		}

		/// <summary>FUN_0043e399: por celda (fila a fila), si el cuadrado de lado <paramref name="lado"/> está vacío y rand() % 100 · 4 &lt; DAT_004bc12f, lo llena con los
		/// tiles consecutivos desde <paramref name="primero"/> (por filas).</summary>
		public void SembrarBloques(int lado, int primero)
		{
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
					if (BloqueVacio(x, y, lado) && Crt.Siguiente(100) * 4 < DensidadRecursos)
					{
						var t = primero;
						for (var j = 0; j < lado; j++)
							for (var i = 0; i < lado; i++)
								PonerTile(x + i, y + j, t++);
					}
		}

		/// <summary>FUN_0043e4ac: bloques de 3 × 3 desde 0xe7 y de 2 × 2 desde 0xe3; luego, en cada celda 0xff: sin mineral alrededor, con rand() % 100 menor que
		/// DAT_004bc12f nace 0xd9 + rand(7); con mineral alrededor, con rand() % 100 · 2 menor, 0xe0 + rand(3).</summary>
		public void AgregarRecursos()
		{
			SembrarBloques(3, 0xe7);
			SembrarBloques(2, 0xe3);
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
				{
					if ((Mundo.Celda(x, y) & 0x1ff) != 0xff) continue;
					if (!VecinaMineral(x, y))
					{
						if (Crt.Siguiente(100) < DensidadRecursos)
							PonerTile(x, y, Crt.Siguiente(7) + 0xd9);
					}
					else if (Crt.Siguiente(100) * 2 < DensidadRecursos)
						PonerTile(x, y, Crt.Siguiente(3) + 0xe0);
				}
		}
	}
}
