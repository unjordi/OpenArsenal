using System.Collections.Generic;

namespace OpenArsenal.Motor
{
	/// <summary>Consultas de celda del generador de escenarios (búsqueda de campamentos): qué celdas le sirven a una unidad de tierra o de mar y a qué dueño.</summary>
	public sealed partial class Partida
	{
		// DAT_004c9958: tiles construibles del generador
		static readonly HashSet<int> TilesConstruibles = new(new[]
		{
			0x55, 0x56, 0x57, 0x58, 0x59, 0x5a, 0x5b, 0x5c, 0x5d, 0x5e, 0x5f, 0x60, 0x6d, 0x6e, 0x6f, 0x8f, 0x94, 0x95, 0x96, 0x97, 0x98, 0x99, 0x9a, 0x9b,
			0x9c, 0x9d, 0x9e, 0x9f, 0xa1, 0xa2, 0xa3, 0xa4, 0xa5, 0xa6, 0xa7, 0xa8, 0xa9, 0xaa, 0xab, 0xac, 0xad, 0xae, 0xaf, 0xb0, 0xb1, 0xb2, 0xb3, 0xb4,
			0xb5, 0xb6, 0xb7, 0xb8, 0xb9, 0xba, 0xbb, 0xbc, 0xbd, 0xbe, 0xbf, 0xc1, 0xc2, 0xc3, 0xc4, 0xc5, 0xc6, 0xc7, 0xc8, 0xc9, 0xca, 0xcb, 0xcc, 0xcd, 0xce, 0xcf,
		});

		/// <summary>FUN_00435c89: el tile de la celda está en el conjunto DAT_004c8c40 (el del bulldozer, tipo 0).</summary>
		public bool TierraTransitable(int x, int y) => Mundo.PasableTile(0, Mundo.CeldaCruda(x, y) & 0xff);

		/// <summary>FUN_00435cb8: el tile de la celda está en el conjunto DAT_004c8c58 (el de los barcos, tipos 19–28).</summary>
		public bool AguaTransitable(int x, int y) => Mundo.PasableTile(19, Mundo.CeldaCruda(x, y) & 0xff);

		/// <summary>FUN_00437480: el dueño de la celda en el territorio (byte bajo de DAT_004ca1c8) es nadie (0xff) o es <paramref name="dueno"/>.</summary>
		public bool TerritorioLibreOPropio(int x, int y, int dueno)
		{
			var c = Territorio.Capa(x, y) & 0xff;
			return c == 0xff || c == (byte)dueno;
		}

		/// <summary>FUN_004382cb: tierra transitable y de nadie o del dueño.</summary>
		public bool TierraDelDueno(int x, int y, int dueno) => TierraTransitable(x, y) && TerritorioLibreOPropio(x, y, dueno);

		/// <summary>FUN_00438316: agua transitable, o celda de la capa de zonas con la bandera 0x800 (DAT_004ca1c4) y de nadie o del dueño.</summary>
		public bool AguaDelDueno(int x, int y, int dueno) => AguaTransitable(x, y) || ((Mundo.Zonas.Cruda(x, y) & 0x800) != 0 && TerritorioLibreOPropio(x, y, dueno));

		/// <summary>FUN_00438370: agua transitable o celda de la capa de zonas con la bandera 0x800.</summary>
		public bool AguaOZonaDeAgua(int x, int y) => AguaTransitable(x, y) || (Mundo.Zonas.Cruda(x, y) & 0x800) != 0;

		/// <summary>FUN_0043dbd6: rand() % 100 del CRT menor que el umbral.</summary>
		public bool AzarMenorQue(int umbral) => Crt.Siguiente(100) < umbral;

		/// <summary>FUN_0043dbea: el tile (&amp; 0x1ff) de la celda está en DAT_004c9958.</summary>
		public bool TileConstruible(int x, int y) => TilesConstruibles.Contains(Mundo.Celda(x, y) & 0x1ff);
	}
}
