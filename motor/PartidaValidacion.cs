using System.Collections.Generic;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	public partial class Partida
	{
		/// <summary>Las unidades de tierra de un campamento (dueño original) que cuenta la validación del escenario (FUN_00433f69): las que no son
		/// defensas (tipos 39–43, vslot 0x40) o llevan +0x33 &amp; 0x80.</summary>
		public int UnidadesCedidas(int j)
		{
			var n = 0;
			foreach (var o in Tierra)
			{
				int original, tipo;
				switch (o)
				{
					case Camion c: original = c.Cuerpo.DuenoOriginal; tipo = 1; break;
					case Unidad u: original = u.DuenoOriginal; tipo = u.Tipo; break;
					case Quieto { EsUnidad: true } q: original = q.Dueno; tipo = q.Tipo; break;
					default: continue;
				}

				if ((original & 0xff) == j && (tipo is < 39 or > 43 || (BanderasDe30(o) & unchecked((int)0x80000000)) != 0))
					n++;
			}

			return n;
		}
	}
}
