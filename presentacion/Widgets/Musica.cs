namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Potenciómetro ("PotObj", vtable 0x4b3474, 0x58 B): Win estilo 0x400 con valor (+0x40) entre 0 y su tope
/// (+0x44, al menos 1), largo (+0x48 = el lado mayor), sprite del cursor (+0x4c) y del fondo (+0x4e), rótulo (+0x50), vertical si es
/// más alto que ancho (+0x52), banderas del rótulo (+0x53: 2 a la derecha si es horizontal, 8 arriba si es vertical) y la función que
/// recibe el valor (+0x54).</summary>
public sealed class PotObj : Win
{
	public int Valor, Tope, Largo;            // +0x40, +0x44, +0x48
	public ushort SpriteCursor, SpriteFondo;  // +0x4c, +0x4e
	public ushort Rotulo;                     // +0x50
	public bool Vertical;                     // +0x52
	public byte Banderas;                     // +0x53
	public System.Action<int> AlCambiar;      // +0x54

	// FUN_0047917a: constructor de PotObj
	public PotObj(Interfaz ui, ushort id, short x, short y, short ancho, short alto, int valor, int tope, ushort fondo, ushort cursor,
		ushort rotulo, System.Action<int> alCambiar, byte banderas)
		: base(ui, id, x, y, ancho, alto, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		SpriteCursor = cursor; SpriteFondo = fondo; Rotulo = rotulo; AlCambiar = alCambiar; Banderas = banderas;
		Tope = tope < 1 ? 1 : tope;
		Valor = valor > Tope ? Tope : valor < 0 ? 0 : valor;
		Vertical = ancho < alto;
		Largo = ancho < alto ? alto : ancho;
	}

	/// <summary>vslot 0x8 (FUN_00479461).</summary>
	public override string Nombre() { Traza(0x08); return "PotObj"; }

	/// <summary>vslot 0x18 (FUN_0047922a): el fondo en su centro; el rótulo con sombra (fuente 9) debajo a la izquierda o derecha
	/// (horizontal) o abajo o arriba (vertical); la barra verde de 2 px desde el origen hasta el valor (largo · valor / tope) y el cursor
	/// en su punta.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		int cx = (X1 + 1 + X0) / 2, cy = (Y1 + 1 + Y0) / 2;
		int x = (short)cx, y = (short)cy;
		p.Sprite(SpriteFondo, x, y, 6);
		int d = Largo * Valor / Tope;
		string rotulo = Ui.Texto(Rotulo);
		if (!Vertical)
		{
			bool derecha = (Banderas & 2) != 0;
			p.TextoSombra((short)(derecha ? X1 : X0), (short)(cy + 10), rotulo, Ui.Blanco, derecha ? (byte)6 : (byte)5, 9, Ui.Negro);
			p.Rectangulo(X0, y - 1, X0 + d, y, Ui.Verde);
			x = X0 + d;
		}
		else
		{
			bool arriba = (Banderas & 8) != 0;
			p.TextoSombra((short)cx, (short)(arriba ? Y0 - 5 : Y1 + 5), rotulo, Ui.Blanco, arriba ? (byte)0xb : (byte)7, 9, Ui.Negro);
			p.Rectangulo(x - 1, Y1 - d, x, Y1, Ui.Verde);
			y = Y1 - d;
		}
		p.Sprite(SpriteCursor, x, y, 6);
	}

	/// <summary>vslot 0xf4 (FUN_004793aa): el valor según el ratón (desde X0, o desde Y1 hacia arriba), la ayuda «valor·100/tope/100» y
	/// la función con el valor.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		int v = Vertical ? Y1 - (ushort)Ui.Raton.Y : (ushort)Ui.Raton.X - X0;
		Valor = v * Tope / Largo;
		Ui.MostrarAyudaTexto($"{Valor * 100 / Tope}/100");
		AlCambiar?.Invoke(Valor);
	}

	/// <summary>vslot 0x100 (FUN_00479403): oculto o con el ratón fuera, sale (0xe8); con el botón (palabra & 1) pulsa (0xe4) si no lo
	/// estaba y actúa (0xf4), o actúa solo si el ratón se movió (0x200); pulsado, se suelta (0xf0).</summary>
	public override void ProcesarRaton()
	{
		Traza(0x100);
		if ((Estado & 0x10) != 0 || !RatonDentro()) { Salir(); return; }
		var r = Ui.Raton;
		if ((r.Palabra & 1) != 0)
		{
			if ((Estado & 2) == 0) { Pulsar(); Accion(); }
			else if ((r.Palabra & 0x200) != 0) Accion();
		}
		if ((Estado & 2) != 0) Soltar();
	}
}
