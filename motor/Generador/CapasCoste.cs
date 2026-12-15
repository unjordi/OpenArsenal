using System;
using OpenArsenal.Logica.Terreno;

namespace OpenArsenal.Motor.Generador
{
	/// <summary>Las dos capas de bytes que arma el generador antes de buscar campamentos (FUN_004392c3): por celda, la banda del tile de la rejilla menos 4
	/// (DAT_004ca1d0, con signo) y el anillo de la espiral (0–7; 8 si no hay) donde aparece la primera celda de la zona de agua mayor (DAT_004ca1cc).</summary>
	public static class CapasCoste
	{
		/// <summary>FUN_004392c3. <paramref name="mar"/> es DAT_004c9954 (el número de la zona de agua mayor).</summary>
		public static (sbyte[] BandaMenos4, byte[] AnilloDeMar) Calcular(Mundo m, int mar)
		{
			var banda = new sbyte[m.Ancho * m.Alto];
			var anillo = new byte[m.Ancho * m.Alto];
			for (var y = 0; y < m.Alto; y++)
				for (var x = 0; x < m.Ancho; x++)
				{
					var i = y * m.Ancho + x;
					banda[i] = (sbyte)(TerrenoMutable.Banda(m.Celda(x, y) & 0xff) - 4);
					var s = 0;
					var k = 0;
					for (; k < 8; k++)
					{
						var tope = (2 * k + 1) * (2 * k + 1) - 1;   // DAT_004c9848[6·k]: 0, 8, 24, 48…
						var hallada = false;
						for (; s <= tope; s++)
							if ((m.Zonas.Cruda(x + Espiral.Celdas[s].X, y + Espiral.Celdas[s].Y) & 0xff) == mar) { hallada = true; break; }
						if (hallada) break;
					}

					anillo[i] = (byte)k;
				}

			return (banda, anillo);
		}
	}
}
