using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Sonido;

/// <summary>Lo que la voz de una unidad lee de la vista y del mundo (globales de la cámara del exe).</summary>
public sealed class VistaSonido
{
	public int Ancho, Alto;            // DAT_004ca1b8 / DAT_004c9834: el mundo en celdas
	public int AnchoVista;             // DAT_004d6700: columnas de la vista
	public int Filas;                  // DAT_004d66d8: filas de la vista
	public int Columna0, Fila0;        // DAT_004d66f8 / DAT_004d66fc: la primera celda de la vista
	public int Columna1;               // DAT_004d6710: la última columna
	public int Tercio;                 // DAT_004d66b8
	public int Radio2;                 // DAT_004d6718
	public (int Izq, int Der) PorDefecto;  // DAT_004d6740 / DAT_004d6744

	/// <summary>Los globales que FUN_0047a842 y la colocación de la cámara (FUN_0047a74f, DAT_004d66f4/f0 = el píxel de su esquina) dejan
	/// para una vista de <paramref name="anchoPx"/> × <paramref name="altoPx"/> píxeles cuya esquina está en (<paramref name="px"/>,
	/// <paramref name="py"/>) de un mundo de <paramref name="ancho"/> × <paramref name="alto"/> celdas de 24 px: columnas = ancho / 24,
	/// filas = alto / 24 − 1, primera celda = esquina / 24, última columna = (esquina + ancho − 1) / 24, tercio = columnas / 3 y radio² =
	/// (columnas / 2)². Los volúmenes sin radio (DAT_004d6740/44) son 0: el exe nunca los escribe.</summary>
	public static VistaSonido DeCamara(int ancho, int alto, int px, int py, int anchoPx, int altoPx)
	{
		int cols = anchoPx / 0x18;
		return new VistaSonido { Ancho = ancho, Alto = alto, AnchoVista = cols, Filas = altoPx / 0x18 - 1, Columna0 = px / 0x18, Fila0 = py / 0x18,
			Columna1 = (px + anchoPx - 1) / 0x18, Tercio = cols / 3, Radio2 = cols / 2 * (cols / 2) };
	}
}

/// <summary>La voz de una unidad (vslot 0x27c, FUN_00418d48).</summary>
public static class VozUnidad
{
	/// <summary>FUN_0047affc: 100 − 100·d / (columnas de la vista / 2), con d la distancia toroidal (FUN_0043121b, byte bajo) de la celda al
	/// centro de la vista (columna0 + columnas / 2, fila0 + filas / 2, envueltos una vez); con menos de 2 columnas, 0.</summary>
	/// <param name="tope">a lo más cuántas columnas cuentan para medir la distancia (el centro sigue siendo el de la vista)</param>
	public static int Cercania(int celda, VistaSonido v, int tope = int.MaxValue)
	{
		if (v.AnchoVista < 2) return 0;
		var x = (byte)Envolver((v.AnchoVista >> 1) + v.Columna0, v.Ancho);
		var y = (byte)Envolver((v.Filas >> 1) + v.Fila0, v.Alto);
		int d = (byte)Logica.Terreno.Distancia.Toroidal(celda & 0xff, celda >> 8, x, y, v.Ancho, v.Alto);
		return (int)(100 - (long)(d * 100) / (System.Math.Min(v.AnchoVista, tope) >> 1));
	}

	/// <summary>FUN_00418d48: solo del jugador local y con el enfriamiento (DAT_004c8e7a) por debajo de 0x2e; si la cercanía llega al umbral
	/// y el conjunto no está vacío, un id al azar (rand() de la CRT) suena con el estéreo de su celda al volumen de los efectos
	/// (FUN_0047b05d) y el enfriamiento como espera; si suena, el enfriamiento sube 15.</summary>
	public static void Decir(Mezclador m, ref ushort enfriamiento, bool local, int celda, ushort umbral, IReadOnlyList<ushort> ids,
		VistaSonido v, Logica.IAzar azar)
	{
		if (!local || enfriamiento >= 0x2e) return;
		if (umbral > Cercania(celda, v) || ids == null || ids.Count == 0) return;
		var (izq, der) = Vista.Estereo.Volumen(celda, m.VolumenEfectos, v.Ancho, v.Alto, v.Fila0, v.Columna0, v.Columna1, v.Filas, v.Tercio,
			v.Radio2, v.PorDefecto);
		ushort id = ids[azar.Siguiente(ids.Count)];
		if (m.Reproducir(id, (byte)izq, (byte)der, enfriamiento, 0)) enfriamiento += 0xf;
	}

	// FUN_0043111c / FUN_00431140: una sola vuelta
	static int Envolver(int v, int tam) => (short)v < 0 ? tam + v : tam <= (short)v ? (short)v - tam : v;
}
