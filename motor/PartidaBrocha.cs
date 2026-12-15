using OpenArsenal.Logica.Terreno;

namespace OpenArsenal.Motor
{
	public sealed partial class Partida
	{
		/// <summary>La brocha de terreno del editor (FUN_00474856 sube, FUN_0047489a baja) sobre la celda (x, y) ya resuelta desde el cursor: con alguna de las
		/// teclas 0xc propaga una celda (FUN_0043d153 / FUN_0043d1ca), sin ellas y con alguna de 0x30 la ancha (FUN_0043d241 / FUN_0043d2b8); sin ninguna no
		/// hace nada. Devuelve si pintó (DAT_004d6686 = 1).</summary>
		public bool PintarTerreno(bool sube, uint banderas, int x, int y) => BrochaEditor.Pintar(new MapaMundo(Mundo), sube, banderas, x, y);
	}

	public static class BrochaEditor
	{
		public static bool Pintar(IMapaTerreno m, bool sube, uint banderas, int x, int y)
		{
			if ((banderas & 0xc) != 0)
			{
				if (sube) Alisado.Sube(m, x, y); else Alisado.Baja(m, x, y);
			}
			else if ((banderas & 0x30) != 0)
			{
				if (sube) Alisado.SubeAncho(m, x, y); else Alisado.BajaAncho(m, x, y);
			}
			else
				return false;
			return true;
		}
	}
}
