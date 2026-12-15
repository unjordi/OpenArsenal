namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>El volumen de cada lado de un sonido en una celda (FUN_0047b05d).</summary>
	public static class Estereo
	{
		/// <summary>FUN_0047b05d(celda, volumen): sin radio (radio² &lt; 1, DAT_004d6718 = (ancho de la pantalla / 2)²) los volúmenes por
		/// defecto (DAT_004d6740 / DAT_004d6744); si no, cada lado = volumen − d²·volumen / radio² (mínimo 0), con d la distancia toroidal
		/// (FUN_0043121b) de la celda a su oído: fila = la primera de la vista + la mitad de las filas (DAT_004d66fc + DAT_004d66d8 / 2,
		/// envuelta una vez por FUN_00431140), columna = la primera + un tercio (DAT_004d66f8 + DAT_004d66b8) para el izquierdo y la última −
		/// un tercio (DAT_004d6710 − DAT_004d66b8) para el derecho (envueltas una vez por FUN_0043111c).</summary>
		public static (int Izq, int Der) Volumen(int celda, int volumen, int ancho, int alto, int fila0, int columna0, int columna1,
			int filas, int tercio, int radio2, (int Izq, int Der) porDefecto)
		{
			if (radio2 < 1)
				return porDefecto;
			var y = (byte)Envolver(filas / 2 + fila0, alto);
			int Lado(int columna)
			{
				var x = (byte)Envolver(columna, ancho);
				var d = (byte)Logica.Terreno.Distancia.Toroidal(celda & 0xff, celda >> 8, x, y, ancho, alto);
				var v = volumen - d * d * volumen / radio2;
				return v < 0 ? 0 : v;
			}

			return (Lado(tercio + columna0), Lado(columna1 - tercio));
		}

		// FUN_0043111c / FUN_00431140: una sola vuelta (negativo → + tamaño, ≥ tamaño → − tamaño)
		static int Envolver(int v, int tam) => (short)v < 0 ? tam + v : tam <= (short)v ? (short)v - tam : v;
	}
}
