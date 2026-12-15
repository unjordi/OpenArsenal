namespace OpenArsenal.Logica.Terreno
{
	/// <summary>Alisado de bandas del generador de mapas: las cuatro propagaciones recursivas del terreno (FUN_0043d153, FUN_0043d1ca,
	/// FUN_0043d241, FUN_0043d2b8) y el recálculo de la erosión de todo el mapa (FUN_0043d32f). Cada una lee la banda de la celda
	/// (FUN_004320b1), escribe el tile pleno de la banda vecina (tabla 0x4bb9c0) y recorre el anillo de la espiral 0x4c9978.</summary>
	public static class Alisado
	{
		static int B(IMapaTerreno m, int x, int y) => TerrenoMutable.Banda(m.Tile(x, y));

		static void Poner(IMapaTerreno m, int x, int y, int banda) => m.Poner(x, y, TerrenoMutable.Full[banda]);

		static void Anillo(IMapaTerreno m, int x, int y, int radio, System.Action<int, int> alVecina)
		{
			var n = radio == 1 ? 8 : 24;
			for (var i = 1; i <= n; i++)
				alVecina(x + Espiral.Celdas[i].X, y + Espiral.Celdas[i].Y);
		}

		/// <summary>FUN_0043d153: la celda sube a la banda siguiente (salvo la 7) y baja en cascada las 8 vecinas de banda menor.</summary>
		public static void Sube(IMapaTerreno m, int x, int y)
		{
			var b = B(m, x, y);
			if (b == 7) return;
			Poner(m, x, y, b + 1);
			Anillo(m, x, y, 1, (vx, vy) => { if (B(m, vx, vy) < b) Sube(m, vx, vy); });
		}

		/// <summary>FUN_0043d1ca: la celda baja a la banda anterior (salvo la 0) y arrastra a las 8 vecinas de banda mayor.</summary>
		public static void Baja(IMapaTerreno m, int x, int y)
		{
			var b = B(m, x, y);
			if (b == 0) return;
			Poner(m, x, y, b - 1);
			Anillo(m, x, y, 1, (vx, vy) => { if (b < B(m, vx, vy)) Baja(m, vx, vy); });
		}

		/// <summary>FUN_0043d241: sube la celda (si su banda es &lt; 7) y propaga con <see cref="Sube"/> a las 24 vecinas de banda menor.</summary>
		public static void SubeAncho(IMapaTerreno m, int x, int y)
		{
			var b = B(m, x, y);
			if (b < 7) Poner(m, x, y, b + 1);
			Anillo(m, x, y, 2, (vx, vy) => { if (B(m, vx, vy) < b) Sube(m, vx, vy); });
		}

		/// <summary>FUN_0043d2b8: baja la celda (si su banda no es 0) y propaga con <see cref="Baja"/> a las 24 vecinas de banda mayor.</summary>
		public static void BajaAncho(IMapaTerreno m, int x, int y)
		{
			var b = B(m, x, y);
			if (b != 0) Poner(m, x, y, b - 1);
			Anillo(m, x, y, 2, (vx, vy) => { if (b < B(m, vx, vy)) Baja(m, vx, vy); });
		}

		/// <summary>FUN_0043d32f: recalcula el bit erosionable (FUN_00432823) de cada celda, fila a fila.</summary>
		public static void MarcarTodo(TerrenoMutable t, int ancho, int alto)
		{
			for (var y = 0; y < alto; y++)
				for (var x = 0; x < ancho; x++)
					t.Marcar(x, y);
		}

		/// <summary>FUN_00432c2a: tres pasadas de <see cref="TerrenoMutable.Bajar"/> sobre las celdas de la espiral 0x4c9978 hasta el radio dado (la cuenta
		/// por radio de DAT_004c9842 es radio² − 1; 0 para el radio 0).</summary>
		public static void AplanarArea(TerrenoMutable t, int x, int y, int radio)
		{
			var ultimo = radio == 0 ? 0 : radio * radio - 1;
			for (var pasada = 0; pasada < 3; pasada++)
				for (var i = 0; i <= ultimo; i++)
					t.Bajar(x + Espiral.Celdas[i].X, y + Espiral.Celdas[i].Y);
		}
	}
}
