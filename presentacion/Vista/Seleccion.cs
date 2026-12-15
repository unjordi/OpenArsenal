using System;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Colores del indicador de selección: verde DAT_004d39ac (0, 0xff, 0), rojo DAT_004d3fc8 (0xff, 0, 0), azul DAT_004d3cb8 (0x40,
	/// 0x98, 0xff), amarillo DAT_004d3990 (0xff, 0xff, 0x40), blanco DAT_004d3988.</summary>
	public enum ColorSeleccion { Verde, Rojo, Azul, Amarillo, Blanco }

	/// <summary>Los campos de un DeviceFocus (constructor FUN_00418798, capa 5): pantalla (+10, +0xc), vida (+0x10, unidad +0x26), combustible
	/// (+0x12, unidad +0x52), máximos (+0x14/+0x16: tabla de unidades 0x4b91ee/0x4b91ea), color (+0x18, unidad +0x1c), rango (+0x19,
	/// unidad +0x1e) y marcas de experiencia (+0x1a, unidad +0x51).</summary>
	public readonly record struct Enfoque(int X, int Y, int Vida, int Combustible, int VidaMax, int CombustibleMax, int Color, int Rango, int Marcas);

	/// <summary>DeviceFocus (clase DeviceFocusObj, nombre ~FUN_00418801): el indicador que FUN_004185c7 cuelga de una unidad seleccionada (+0x30 &amp; 1): el PRINCIPAL (vtable 0x4a72c0,
	/// FUN_0041899d) si es la unidad enfocada (DAT_004d6674) o trae +0x31 &amp; 0x20 con DAT_004bab74 ≠ −1; si no, el secundario
	/// (FUN_00418845). La etiqueta del grupo de control baja a y + 0x18 con el principal y a y + 0xf con el secundario (sin selección, +0xc).</summary>
	public static class Seleccion
	{
		public const int SpritePrincipal = 2379, SpriteSecundario = 2380, Capa = 5;

		/// <summary>Vslot 0x1c (FUN_00418807): la barra de vida se ve si vida ≥ umbral de reparación del color (registro +0x3f, %)·máximo/100.</summary>
		public static bool MuestraVida(Enfoque e, int umbral) => umbral * (short)e.VidaMax / 100 <= (short)e.Vida;

		/// <summary>Vslot 0x20 (FUN_00418832): la de combustible si combustible ≥ máximo/2.</summary>
		public static bool MuestraCombustible(Enfoque e) => (short)e.CombustibleMax >> 1 <= (short)e.Combustible;

		/// <summary>Vslot 0x18: el sprite del marco en el color del dueño; con DAT_004d4b5e (<paramref name="siempre"/>) o la vslot 0x1c, la
		/// barra verde de vida a la izquierda; sin combustible, roja solo con <paramref name="siempre"/>; con él y (siempre o vslot 0x20), la
		/// azul a la derecha; una raya amarilla por grado de rango arriba y una marca blanca por experiencia abajo. Las barras miden 14 (9 el
		/// secundario) por la fracción.</summary>
		public static void Dibujar(Enfoque e, bool principal, bool siempre, int umbral, Action<int, int, int, int> sprite,
			Action<int, int, int, int, ColorSeleccion> rect)
		{
			int x = (short)e.X, y = (short)e.Y;
			sprite(principal ? SpritePrincipal : SpriteSecundario, x, y, (byte)e.Color);
			int alto = principal ? 14 : 9, arriba = principal ? y - 11 : y - 5, abajo = principal ? y + 3 : y + 4;
			int izq = principal ? x - 18 : x - 11, der = principal ? x + 14 : x + 9, grueso = principal ? 2 : 1;
			if (siempre || MuestraVida(e, umbral))
				rect(izq, arriba - (short)e.Vida * alto / (short)e.VidaMax + alto, izq + grueso, abajo, ColorSeleccion.Verde);
			if ((short)e.Combustible == 0)
			{
				if (siempre)
					rect(der, arriba, der + grueso, abajo, ColorSeleccion.Rojo);
			}
			else if (siempre || MuestraCombustible(e))
				rect(der, arriba - (short)e.Combustible * alto / (short)e.CombustibleMax + alto, der + grueso, abajo, ColorSeleccion.Azul);

			for (var k = 0; k < (byte)e.Rango; k++)
				if (principal)
					rect(x - 4 + 3 * k, y - 0x13, x - 3 + 3 * k, y - 0x10, ColorSeleccion.Amarillo);
				else
					rect(x - 5 + 2 * k, y - 11, x - 5 + 2 * k, y - 10, ColorSeleccion.Amarillo);
			for (var k = 0; k < (byte)e.Marcas; k++)
				if (principal)
					rect(x - 6 + 4 * k, y + 0xf, x - 4 + 4 * k, y + 0x11, ColorSeleccion.Blanco);
				else
					rect(x - 7 + 3 * k, y + 9, x - 6 + 3 * k, y + 10, ColorSeleccion.Blanco);
		}

		/// <summary>Esquinas de la selección del edificio (DAT_004d475c + 0x290…0x29c: 164 arriba-izquierda, 165 arriba-derecha, 166
		/// abajo-izquierda, 167 abajo-derecha) y el corazón 2381 (+0x2534).</summary>
		public const int EsquinaEdificio = 164, Corazon = 2381;

		/// <summary>BuildingFocus (constructor FUN_0040f45f, dibujo FUN_0040f4fa, capa 5): el edificio enfocado (~FUN_0040f367, si su vslot 0x60
		/// lo pide). Radio r = ftol(huella·12 · escala del edificio +0x18) (vslot 0xa4 = huella; escala 1 en plano); barra = vida +0x26 · 28 /
		/// vida máxima (0x4b7cdc + tipo·0x40). Las cuatro esquinas a (x ∓ r, y ∓ r), el corazón en (x, y + r) y la barra verde de
		/// (x − 9, y + r − 5) a (x − 9 + barra, y + r − 2), todo en el color del dueño.</summary>
		public static void Edificio(int x, int y, int huella, float escala, int vida, int vidaMax, int color, Action<int, int, int, int> sprite,
			Action<int, int, int, int, ColorSeleccion> rect)
		{
			x = (short)x;
			y = (short)y;
			var r = (short)(long)Math.Truncate((double)(float)(short)(huella * 12) * escala);
			var barra = (short)((ushort)vida * 0x1c / (ushort)vidaMax);
			sprite(EsquinaEdificio, x - r, y - r, (byte)color);
			sprite(EsquinaEdificio + 1, x + r, y - r, (byte)color);
			sprite(EsquinaEdificio + 2, x - r, y + r, (byte)color);
			sprite(EsquinaEdificio + 3, x + r, y + r, (byte)color);
			sprite(Corazon, x, y + r, (byte)color);
			rect(x - 9, y + r - 5, barra - 9 + x, y + r - 2, ColorSeleccion.Verde);
		}
	}
}
