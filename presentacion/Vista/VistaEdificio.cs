using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Una parte animada de la lista +0x44 del edificio (efecto, MotionList): capa +9, posición relativa +0x10/+0x12, frame actual
	/// +0x14 y color +0x1f.</summary>
	public readonly record struct ParteVista(int Capa, int X, int Y, int Frame, int Color);

	/// <summary>Lo que dibuja un edificio (clase Building) en la vista.</summary>
	public static class VistaEdificio
	{
		/// <summary>FUN_0046f992: ¿el cuadro (ancho, alto y desplazamiento de su cabecera, vslot 0x1c del objeto) puesto en (x, y) toca la
		/// vista? x + dx ≤ DAT_004d66c8, y + dy ≤ DAT_004d66c4, x + dx + ancho − 1 ≥ DAT_004d6708 e y + dy + alto − 1 ≥ DAT_004d6704, en 16 bits.</summary>
		public static bool EnVista(short ancho, short alto, short dx, short dy, short x, short y, short izq, short arriba, short der, short abajo)
		{
			var px = (short)(x + dx);
			if (px > der)
				return false;
			var py = (short)(y + dy);
			return py <= abajo && (short)(ancho + px - 1) >= izq && (short)(alto + py - 1) >= arriba;
		}

		public const int Contaminado = 0x94a;   // 2378
		public const int Aviso = 0x16d;         // 365

		/// <summary>FUN_00409dcd (vslot 0x270): el ancla de dibujo de un edificio en un eje, el centro de su huella: esquina·24 + lado·12. No es el +0x10/+0x12 del objeto
		/// (vslot 0x26c: el de las armas montadas y el humo), que en el búnker, la rotonda, el astillero y otros cae en otro punto de la huella.</summary>
		public static int Ancla(int esquinaCelda, int lado) => esquinaCelda * 24 + lado * 12;

		/// <summary>Vslot 0x14 (FUN_00409e45), en el orden en que entra a las listas: él mismo (capa +9 = 1; su vslot 0x18 =
		/// FUN_00409e22 dibuja el frame +0x14 con su color +0x1c), el TECHO = frame + 1 en la capa 3 (sprite temporal FUN_0046fc22, sobre
		/// las unidades), sus partes +0x44 (FUN_004462e2 → FUN_0046fa6a: ancla + (x, y) de la parte, en su capa y con su color; vslot 0x18
		/// FUN_00446036), con la opción DAT_004d4b5e y +0x31 &amp; 8 el sprite 2378 (contaminado, color 6) y con la opción DAT_004d4b5d y
		/// +0x32 &amp; 0x40 el sprite 365 con su color, los dos en la esquina de la huella y en la capa 5. Ancla = centro de la huella
		/// (vslot 0x270 = FUN_00409dcd: esquina·24 + lado·12, envuelto al mundo); la esquina de los avisos no se envuelve; <paramref name="banderas"/> = +0x30.
		/// <paramref name="enVista"/>(cuadro, x, y) = FUN_0046f992 con el punto del mundo proyectado (nulo = todo se ve): cada pieza entra
		/// solo si toca la vista (la base por FUN_00409e45; el techo igual; cada parte porque FUN_004462e2 encola según lo que devuelve
		/// FUN_0046fa6a, que es lo de FUN_0046f992; los avisos por la vslot 0x14 de su sprite temporal, FUN_0046fbad / FUN_0046fc77), y si
		/// ni la base ni el techo se ven, el edificio no deja nada más.</summary>
		public static List<SpriteEnCapa> Piezas(int anclaX, int anclaY, int esquinaX, int esquinaY, int frame, int color, uint banderas,
			IReadOnlyList<ParteVista> partes, bool opcionContaminado, bool opcionAviso, System.Func<int, int, int, bool> enVista = null)
		{
			bool Se(int f, int x, int y) => enVista?.Invoke(f, x, y) ?? true;
			bool baseSe = Se(frame, anclaX, anclaY), techoSe = Se(frame + 1, anclaX, anclaY);
			var salida = new List<SpriteEnCapa>();
			if (baseSe)
				salida.Add(new(1, frame, anclaX, anclaY, false, color));
			if (techoSe)
				salida.Add(new(3, frame + 1, anclaX, anclaY, false, color));
			else if (!baseSe)
				return salida;
			foreach (var p in partes)
				if (Se(p.Frame, anclaX + p.X, anclaY + p.Y))
					salida.Add(new SpriteEnCapa(p.Capa, p.Frame, anclaX + p.X, anclaY + p.Y, false, p.Color));
			if (opcionContaminado && (banderas >> 8 & 8) != 0 && Se(Contaminado, esquinaX, esquinaY))
				salida.Add(new SpriteEnCapa(5, Contaminado, esquinaX, esquinaY, false, 6));
			if (opcionAviso && (banderas >> 16 & 0x40) != 0 && Se(Aviso, esquinaX, esquinaY))
				salida.Add(new SpriteEnCapa(5, Aviso, esquinaX, esquinaY, false, color));
			return salida;
		}

		/// <summary>Lo que devuelve FUN_00409e45: el edificio se ve si su base o su techo (frame + 1) tocan la vista
		/// (<paramref name="enVista"/>(cuadro, x, y) = FUN_0046f992 en el ancla; nulo = se ve). Sin eso, el astillero no pone su barco
		/// (FUN_0040d640) ni el HQ su nombre (FUN_0046159a).</summary>
		public static bool SeVe(int frame, int anclaX, int anclaY, System.Func<int, int, int, bool> enVista) =>
			enVista == null || enVista(frame, anclaX, anclaY) || enVista(frame + 1, anclaX, anclaY);

		/// <summary>Astillero (vslot 0x14 = FUN_0040d640, tras la genérica): sin el trabajo 0x60 (vslot 0xf4), el barco del encargo +0x48 en la
		/// grada (vslot 0x334 = FUN_0040d187: centro de la celda (x + 1, y + 2) con la variante 1 o 2, si no (x + 2, y + 1)), capa 2, con
		/// su color. Etapa = 3 con +0x33 &amp; 2; si no, (var 10 − var 9)·4 / var 10 (0 sin var 10). 0x14 → 0x1688 + etapa (+4 con la
		/// variante 2 o 3), igual 0x1b → 0x1690 y 0x1c → 0x1680; los demás: etapa &lt; 3 → (0x13 0x1ff · 0x15 0x205 · 0x16 0x1ed · 0x17 0x1e7 ·
		/// 0x18 0x1e1 · 0x19 0x1f9 · 0x1a 499) + etapa (+3 con la variante 2 o 3); si no, el barco hecho (0x13 0x8fe · 0x15 0x900 · 0x16 0x8f8 ·
		/// 0x17 0x8f6 · 0x18 0x8f4 · 0x19 0x8fc · 0x1a 0x8fa, +1 con la variante 2 o 3). Otro encargo: nada.
		/// Solo si el edificio se ve (<see cref="SeVe"/>); <paramref name="enVista"/> = FUN_0046f992 del sprite temporal (FUN_0046fc77) en
		/// su punto (nulo = se ve).</summary>
		public static SpriteEnCapa? BarcoEnGrada(int celdaX, int celdaY, int variante, int encargo, bool trabajo60, int var9, int var10,
			int b33, int color, System.Func<int, int, int, bool> enVista = null)
		{
			if (trabajo60)
				return null;
			var etapa = (b33 & 2) != 0 ? 3 : var10 != 0 ? (ushort)(var10 - var9) * 4 / var10 : 0;
			var otra = variante is 2 or 3;
			int f;
			if (encargo is 0x14 or 0x1b or 0x1c)
				f = (encargo == 0x14 ? 0x1688 : encargo == 0x1b ? 0x1690 : 0x1680) + etapa + (otra ? 4 : 0);
			else if ((ushort)etapa < 3)
			{
				var b = encargo switch { 0x13 => 0x1ff, 0x15 => 0x205, 0x16 => 0x1ed, 0x17 => 0x1e7, 0x18 => 0x1e1, 0x19 => 0x1f9, 0x1a => 499, _ => -1 };
				if (b < 0)
					return null;
				f = b + etapa + (otra ? 3 : 0);
			}
			else
			{
				var b = encargo switch { 0x13 => 0x8fe, 0x15 => 0x900, 0x16 => 0x8f8, 0x17 => 0x8f6, 0x18 => 0x8f4, 0x19 => 0x8fc, 0x1a => 0x8fa, _ => -1 };
				if (b < 0)
					return null;
				f = b + (otra ? 1 : 0);
			}

			var (gx, gy) = variante is 1 or 2 ? (celdaX + 1, celdaY + 2) : (celdaX + 2, celdaY + 1);
			if (enVista != null && !enVista(f, gx * 24 + 12, gy * 24 + 12))
				return null;
			return new SpriteEnCapa(2, f, gx * 24 + 12, gy * 24 + 12, false, color);
		}

		/// <summary>HQ (vslot 0x14 = FUN_0046159a, tras la genérica y solo si el edificio se ve, <see cref="SeVe"/>): el nombre de la ciudad del dueño original (0x4c83b8 + original·0x20) en la
		/// fuente 7 con el tono 10 de su color, capa 5, en (ancla + o + (0x19, −10)), o = la vslot 0x330 (FUN_004614cd) por nación +0x4c:
		/// −12·lado + (0x31, −3) · (0x1d, −10) · (0x1e, −8) · (0x16, −3) · (0x34, −1) para 0–3 y el resto.</summary>
		public static TextoEnCapa NombreHQ(int anclaX, int anclaY, int lado, int nacion, string ciudad, int color)
		{
			var (ox, oy) = nacion switch { 0 => (0x31, -3), 1 => (0x1d, -10), 2 => (0x1e, -8), 3 => (0x16, -3), _ => (0x34, -1) };
			return new TextoEnCapa(5, ciudad, anclaX - 12 * lado + ox + 0x19, anclaY - 12 * lado + oy - 10, 7, color, 10);
		}
	}
}
