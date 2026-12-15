namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Conjunto de 256 caracteres del exe ("Set256", FUN_00454369 con 8 palabras): alta FUN_00454516, unión FUN_0045455e, vaciar
/// FUN_004543ed, ¿contiene? FUN_0045443e.</summary>
public sealed class Set256
{
	public readonly uint[] Bits = new uint[8];

	/// <summary>vslot 0x8 (FUN_0041d6d1).</summary>
	public static string Nombre => "Set256";

	public void Alta(int c) => Bits[(ushort)(short)c >> 5 & 7] |= 1u << (c & 0x1f);
	public void Unir(Set256 o) { for (int i = 0; i < 8; i++) Bits[i] |= o.Bits[i]; }
	public void Vaciar() => System.Array.Clear(Bits);
	public bool Contiene(int c) => (short)c >= 0 && ((short)c >> 5) < 8 && (Bits[(short)c >> 5] >> (c & 0x1f) & 1) != 0;

	/// <summary>FUN_0041cf46: espacio y letras.</summary>
	public void Letras() { Alta(0x20); for (int c = 'A'; c <= 'Z'; c++) Alta(c); for (int c = 'a'; c <= 'z'; c++) Alta(c); }
	/// <summary>FUN_0041cf84: dígitos.</summary>
	public void Digitos() { for (int c = '0'; c <= '9'; c++) Alta(c); }
	/// <summary>FUN_0041cf9f: los caracteres 0xc0–0xff (acentuados).</summary>
	public void Acentuados() { for (int c = 0xc0; c <= 0xff; c++) Alta(c); }
	/// <summary>FUN_0041cfba: guion bajo, letras y dígitos (nombres de archivo).</summary>
	public void Archivo() { Alta(0x5f); for (int c = 'A'; c <= 'Z'; c++) Alta(c); for (int c = 'a'; c <= 'z'; c++) Alta(c); Digitos(); }

	/// <summary>FUN_0041d00e: los tres conjuntos de la interfaz: letras y dígitos (DAT_004c8ea8), con acentuados (DAT_004c8ec8) y de
	/// archivo (DAT_004c8eb8).</summary>
	public static (Set256 Alfanumerico, Set256 Nombre, Set256 Archivo) Interfaz()
	{
		var a = new Set256(); a.Letras(); a.Digitos();
		var n = new Set256(); n.Letras(); n.Digitos(); n.Acentuados();
		var f = new Set256(); f.Archivo();
		return (a, n, f);
	}
}

/// <summary>Campo de texto del exe ("InputBoxObj", vtable 0x4a92ec): Win con el texto
/// del llamador (+0x40, terminado en 0), largo máximo (+0x48), caracteres permitidos (+0x4c, Set256) y aviso con el texto (+0x5c). El
/// estilo lleva siempre 0x1400 (cursor 0x17 y toma el foco).</summary>
public class InputBox : Win
{
	public byte[] Buffer;                   // +0x40
	public byte Maximo;                     // +0x48
	public readonly Set256 Permitidos = new(); // +0x4c
	public System.Action<byte[]> AlCambiar; // +0x5c

	// FUN_0041d046: constructor de InputBox; su destructor FUN_0041d0ff solo libera el texto y sigue como Win
	public InputBox(Interfaz ui, ushort id, short x, short y, short ancho, short alto, byte[] buffer, byte maximo, Set256 permitidos,
		ushort estilo, byte fuente, System.Action<byte[]> alCambiar, uint fondo, uint borde, uint bordeAlt, uint texto)
		: base(ui, id, x, y, ancho, alto, (ushort)(estilo | 0x1400), 0, fuente, fondo, borde, bordeAlt, fondo, texto, ui.Verde)
	{
		Buffer = buffer;
		Maximo = maximo;
		AlCambiar = alCambiar;
		Permitidos.Vaciar();
		Permitidos.Unir(permitidos);
	}

	/// <summary>vslot 0x8 (FUN_0041d6d7).</summary>
	public override string Nombre() { Traza(0x08); return "InputBoxObj"; }

	public int Largo { get { int n = 0; while (Buffer[n] != 0) n++; return n; } }

	/// <summary>vslot 0xf4 (FUN_0041d12b): al pulsarlo toma el foco.</summary>
	public override void Accion() { Traza(0xf4); Ui.Foco = this; }

	/// <summary>vslot 0x128 (FUN_0041d132): consume la tecla del cuadro si tiene el foco. 0x102/0x103 devuelven el foco al padre (0x120 /
	/// 0x11c); 0x105/0x108 borran el último; 0x106 pasa el foco al siguiente; ~ ' [ \ ] ` acentúan la última letra si el resultado está
	/// permitido; lo demás (≤ 0xff, permitido y con lugar) se agrega. Cada cambio de letra avisa.</summary>
	public override void Teclado()
	{
		Traza(0x128);
		ushort t = Ui.Tecla;
		if (t == 0x100 || Ui.Foco != this) return;
		int largo = (byte)Largo;
		Ui.Tecla = 0x100;
		sbyte ultima = largo != 0 ? (sbyte)Buffer[largo - 1] : (sbyte)0;
		if ((short)t > 0x7e)
		{
			switch (t)
			{
				case 0x102:
				case 0x103:
					Ui.Foco = Padre;
					if (Padre == null) { Ui.Tecla = 0x100; return; }
					if (t == 0x102) Padre.Vslot120(); else Padre.Vslot11c();
					return;
				case 0x105:
				case 0x108:
					if (largo == 0) { Ui.Tecla = 0x100; return; }
					Buffer[largo - 1] = 0;
					return;
				case 0x106:
					Ui.FocoSiguiente();
					return;
			}
		}
		else
		{
			byte compuesta = Acento(t, (char)(byte)ultima);
			if (compuesta != 0 && Permitidos.Contiene(compuesta))
			{
				Buffer[largo - 1] = compuesta;
				AlCambiar?.Invoke(Buffer);
				return;
			}
		}
		if ((short)t > 0xff || !Permitidos.Contiene(t & 0xff) || Maximo <= largo) return;
		Buffer[largo] = (byte)t;
		Buffer[largo + 1] = 0;
		AlCambiar?.Invoke(Buffer);
	}

	public string Cadena => System.Text.Encoding.Latin1.GetString(Buffer, 0, Largo);

	/// <summary>vslot 0x18 (FUN_0041d557): fondo; con el estilo 8, recortado a sí mismo. Sin 0x2000, una línea con contorno centrada en
	/// alto: con el foco, si el texto más el cursor no caben, sin el estilo 8 borra la última letra (si quedan dos o más) y con él
	/// alinea a la derecha; en la fase apagada del parpadeo dibuja el cursor del ancho del espacio. Con 0x2000, texto multilínea.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarFondo(p);
		var guardado = new short[4];
		if ((Estilo & 8) != 0 && !Recortar(guardado)) return;
		var f = Ui.Fuentes;
		if ((Estilo & 0x2000) == 0)
		{
			short cy = (short)((Y1 + 1 + Y0) / 2);
			short x = (short)(X0 + 3);
			byte al = 0xd;
			if (TieneFoco())
			{
				f.Elegir(Fuente);
				short xc = (short)(f.Ancho(Buffer) + x);
				if (X1 < f.Espacio + xc)
				{
					if ((Estilo & 8) == 0)
					{
						short u = (short)(Largo - 1);
						if (0 < u) Buffer[u] = 0;
						xc = (short)(f.Ancho(Buffer) + x);
					}
					else { xc = (short)(X1 - f.Espacio); al = 0xe; x = xc; }
				}
				if (f.Parpadeo)
					p.Rectangulo(xc, cy - (f.Alto >> 1), f.Espacio + xc, cy + (f.Alto >> 1), ColorTexto);
			}
			p.TextoBoton(x, cy, Cadena, ColorTexto, al, Fuente);
		}
		else
		{
			bool foco = TieneFoco();
			int w = Ancho();
			p.TextoMultilinea((short)(X0 + 3), (short)(Y0 + 2), w - 6, Cadena, Fuente, ColorTexto, 5, foco);
		}
		if ((Estilo & 8) != 0)
			Ui.Recorte = new Interfaz.Rect { X0 = guardado[0], Y0 = guardado[1], X1 = guardado[2], Y1 = guardado[3] };
	}

	/// <summary>La letra acentuada que deja la tecla de acento sobre la última letra (0 = ninguna), tabla de FUN_0041d132.</summary>
	static byte Acento(ushort tecla, char c) => tecla switch
	{
		0x7e => c switch { 'A' => 0xc3, 'N' => 0xd1, 'O' => 0xd5, 'a' => 0xe3, 'n' => 0xf1, 'o' => 0xf5, _ => 0 },
		0x27 => c switch { 'a' => 0xe1, 'A' => 0xc1, 'E' => 0xc9, 'I' => 0xcd, 'O' => 0xd3, 'U' => 0xda, 'Y' => 0xdd, 'e' => 0xe9, 'i' => 0xed, 'o' => 0xf3, 'u' => 0xfa, 'y' => 0xfd, _ => 0 },
		0x5b => c switch { 'a' => 0xe2, 'A' => 0xc2, 'E' => 0xca, 'I' => 0xce, 'O' => 0xd4, 'U' => 0xdb, 'e' => 0xea, 'i' => 0xee, 'o' => 0xf4, 'u' => 0xfb, _ => 0 },
		0x5c => c switch { 'a' => 0xe5, 'A' => 0xc5, 'B' => 0xdf, 'C' => 0xc7, 'D' => 0xd0, 'O' => 0xd8, 'P' => 0xde, 'b' => 0xfe, 'c' => 0xe7, 'd' => 0xf0, 'o' => 0xf8, 'p' => 0xfe, _ => 0 },
		0x5d => c switch { 'a' => 0xe4, 'A' => 0xc4, 'E' => 0xcb, 'I' => 0xcf, 'O' => 0xd6, 'U' => 0xdc, 'e' => 0xeb, 'i' => 0xef, 'o' => 0xf6, 'u' => 0xfc, _ => 0 },
		0x60 => c switch { 'a' => 0xe0, 'A' => 0xc0, 'E' => 0xc8, 'I' => 0xcc, 'O' => 0xd2, 'U' => 0xd9, 'e' => 0xe8, 'i' => 0xec, 'o' => 0xf2, 'u' => 0xf9, _ => 0 },
		_ => 0,
	};
}

/// <summary>Campo de nombre que escribe desde su dibujo ("InputCursorObj", vtable 0x4af9b4: la del InputBox con su nombre FUN_0045f62c y
/// su dibujo FUN_0045f632). Lo crea la pantalla de récords (FUN_0045f4e9) con letras, espacio y acentuados.</summary>
public sealed class InputCursor : InputBox
{
	public InputCursor(Interfaz ui, ushort id, short x, short y, short ancho, short alto, byte[] buffer, byte maximo, Set256 permitidos,
		ushort estilo, byte fuente, System.Action<byte[]> alCambiar, uint fondo, uint borde, uint bordeAlt, uint texto)
		: base(ui, id, x, y, ancho, alto, buffer, maximo, permitidos, estilo, fuente, alCambiar, fondo, borde, bordeAlt, texto) { }

	/// <summary>Letras, espacio y acentuados sin × ni ÷ (FUN_0045f4e9).</summary>
	public static Set256 Conjunto()
	{
		var s = new Set256();
		s.Alta(0x20);
		for (int c = 'A'; c <= 'Z'; c++) s.Alta(c);
		for (int c = 'a'; c <= 'z'; c++) s.Alta(c);
		for (int c = 0xc0; c < 0xd7; c++) s.Alta(c);
		for (int c = 0xd8; c < 0xf7; c++) s.Alta(c);
		for (int c = 0xf8; c < 0x100; c++) s.Alta(c);
		return s;
	}

	/// <summary>vslot 0x8 (FUN_0045f62c).</summary>
	public override string Nombre() { Traza(0x08); return "InputCursorObj"; }

	/// <summary>vslot 0x18 (FUN_0045f632): toma la tecla del cuadro sin consumirla (0x105/0x108 borran; una permitida se agrega si hay
	/// lugar y el texto no llega al borde), recorta lo que no cabe, escribe en fuente 11, negro, alineación 9 en la esquina, y en la
	/// fase apagada del parpadeo dibuja un cursor de 3 px de ancho.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		var f = Ui.Fuentes;
		int largo = Largo;
		byte n = (byte)largo;
		int fin = n;
		ushort t = Ui.Tecla;
		bool cambia = false;
		if (t == 0x105 || t == 0x108) { if (n != 0) { n--; cambia = true; } }
		else if ((short)t <= 0xff && Permitidos.Contiene(t & 0xff) && n < Maximo && f.Ancho(Buffer) + X0 < X1)
		{
			Buffer[(byte)largo] = (byte)t; n++; cambia = true;
		}
		if (cambia) { fin = n; Buffer[fin] = 0; }
		f.Poner(0xb, Ui.Negro, 9);
		ushort w = f.Ancho(Buffer);
		if (X1 - X0 + 1 < (short)w) Buffer[fin] = 0;
		p.TextoAlineado(X0, Y0, Cadena, Ui.Negro, 9, 0xb);
		if (f.Parpadeo)
		{
			int x = X0 + (short)w;
			p.Rectangulo(x, Y0 - f.Alto - 1, x + 2, Y0, Ui.Negro);
		}
	}
}

/// <summary>Texto en una caja ("TextBoxObj"): al crearse
/// parte el texto en líneas que caben en el ancho (FUN_0041df01, hasta 255 caracteres), guarda el alto usado y una copia de a lo más
/// 254 caracteres (FUN_00471a04).</summary>
public sealed class TextBox : Win
{
	public byte Alineacion;  // +0x40
	public short AltoTexto;  // +0x42
	public string Cortado;   // +0x44

	/// <summary>Constructor (FUN_0047be07, vtable 0x4b3ec0). Los destructores FUN_0047beb0/FUN_0047be94 solo liberan el texto: lo recoge el GC.</summary>
	public TextBox(Interfaz ui, ushort id, short x, short y, short ancho, short alto, byte[] texto, byte fuente, uint color, byte alineacion)
		: base(ui, id, x, y, ancho, alto, 0, 0, fuente, color, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Alineacion = alineacion;
		AltoTexto = alto;
		var buf = new byte[256];
		ui.Fuentes.Cortar(texto, buf, ref ancho, ref AltoTexto, fuente, 0xff);
		// La copia del exe (FUN_00471a04) guarda a lo más 254 caracteres.
		Cortado = System.Text.Encoding.Latin1.GetString(buf, 0, System.Math.Min(System.Array.IndexOf(buf, (byte)0), 0xfe));
	}

	/// <summary>vslot 0x8 (FUN_00450c4b).</summary>
	public override string Nombre() { Traza(0x08); return "TextBoxObj"; }

	/// <summary>vslot 0x18 (FUN_0047becb): el texto con contorno en el color de fondo, sin fondo; x según la alineación (3 centro,
	/// 1 izquierda, otro derecha) e y = (Y0 + Y1 + 1 − alto del texto) / 2.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		int y = (Y1 - AltoTexto + 1 + Y0) / 2;
		int a = Alineacion & 3;
		int x = a == 3 ? (X1 + 1 + X0) / 2 : a == 1 ? X0 : X1;
		p.TextoBoton(x, y, Cortado, ColorFondo, Alineacion, Fuente);
	}
}
