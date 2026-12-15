namespace OpenArsenal.Motor
{
	/// <summary>Pasos del generador de mapas que reescriben tiles celda por celda: "flatten plains" y "spread rocks".</summary>
	public sealed partial class Partida
	{
		/// <summary>DAT_004bc12c (FUN_00476a64): umbral de las rocas del agua poco profunda (tile 0x3f).</summary>
		public byte DensidadRocasAgua = 0x14;

		/// <summary>DAT_004bc12d (FUN_00476a6e): umbral de las piedras sueltas del pasto y la nieve (tiles 0x8f y 0xaf).</summary>
		public byte DensidadPiedras = 0x1e;

		/// <summary>DAT_004bc12e (FUN_00476a78): umbral de las rocas de la tercera clase de terreno (tile 0xcf).</summary>
		public byte DensidadRocasArena = 0x46;

		/// <summary>DAT_004c4ef8 + especie (FUN_00476a46, FUN_00476a50, FUN_00476a5a): probabilidad (de 100) de que una planta de esa especie siembre otra.</summary>
		public readonly byte[] ProbSiembra = { 50, 50, 50 };

		/// <summary>FUN_00476a46 / FUN_00476a50 / FUN_00476a5a.</summary>
		public void FijarProbSiembra(int especie, int v) => ProbSiembra[especie] = (byte)v;

		/// <summary>FUN_00476a64.</summary>
		public void FijarDensidadRocasAgua(int v) => DensidadRocasAgua = (byte)v;

		/// <summary>FUN_00476a6e.</summary>
		public void FijarDensidadPiedras(int v) => DensidadPiedras = (byte)v;

		/// <summary>FUN_0043e56c: ¿alguna de las 8 vecinas (espiral 0x4c9978, 1–8) está en esa banda (FUN_004320b1)?</summary>
		public bool VecinaEnBanda(int x, int y, int banda)
		{
			for (var i = 1; i < 9; i++)
			{
				var (dx, dy) = Logica.Terreno.Disco.Celdas[i];
				var (cx, cy) = Mundo.Envolver((sbyte)dx + x, (sbyte)dy + y);
				if (Logica.Terreno.TerrenoMutable.Banda(Mundo.Celda(cx, cy) & 0xff) == banda)
					return true;
			}

			return false;
		}

		void PonerTile(int x, int y, int tile) => Mundo.PonerCelda(x, y, Mundo.Celda(x, y) & 0xff00 | tile);   // FUN_00430dd9

		void MarcarTodo()
		{
			terreno ??= new Logica.Terreno.TerrenoMutable(new MapaMundo(Mundo));
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
					terreno.Marcar(x, y);   // FUN_0043d32f
		}

		/// <summary>FUN_0043e295 ("flatten plains"): el pasto, la nieve y la arena lisos (0x8f, 0xaf, 0xcf) toman al azar (rand() del CRT) un tile de su bosque:
		/// 0x56 + r con r &lt; 9 de 15, 0x97 + r y 0xb0 + r con r &lt; 8 de 15.</summary>
		public void AplanarLlanuras()
		{
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
				{
					switch (Mundo.Celda(x, y) & 0xff)
					{
						case 0x8f:
						{
							var r = Crt.Siguiente(0xf);
							if (r < 9) PonerTile(x, y, r + 0x56);
							break;
						}
						case 0xaf:
						{
							var r = Crt.Siguiente(0xf);
							if (r < 8) PonerTile(x, y, r + 0x97);
							break;
						}
						case 0xcf:
						{
							var r = Crt.Siguiente(0xf);
							if (r < 8) PonerTile(x, y, r + 0xb0);
							break;
						}
					}
				}

			MarcarTodo();
		}

		/// <summary>FUN_0043e5aa ("spread rocks"): por celda (tile &amp; 0x1ff), con rand() % 100 del CRT contra las densidades: 0x3f con una vecina en banda 4 →
		/// 0x90 + rand(3) si rand·4 &lt; DAT_004bc12c; 0x8f → 0x55 y 0xaf → 0x96 si rand·10 &lt; DAT_004bc12d; 0xcf con una vecina en banda 7 → 0xb9 + rand(7)
		/// si rand &lt; DAT_004bc12e.</summary>
		public void SembrarRocas()
		{
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
				{
					switch (Mundo.Celda(x, y) & 0x1ff)
					{
						case 0x3f:
							if (VecinaEnBanda(x, y, 4) && Crt.Siguiente(100) * 4 < DensidadRocasAgua)
								PonerTile(x, y, Crt.Siguiente(3) + 0x90);
							break;
						case 0x8f:
							if (Crt.Siguiente(100) * 10 < DensidadPiedras) PonerTile(x, y, 0x55);
							break;
						case 0xaf:
							if (Crt.Siguiente(100) * 10 < DensidadPiedras) PonerTile(x, y, 0x96);
							break;
						case 0xcf:
							if (VecinaEnBanda(x, y, 7) && Crt.Siguiente(100) < DensidadRocasArena)
								PonerTile(x, y, Crt.Siguiente(7) + 0xb9);
							break;
					}
				}

			MarcarTodo();
		}
	}
}
