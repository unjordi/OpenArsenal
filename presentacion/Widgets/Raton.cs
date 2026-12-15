namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Estado del ratón y del cursor del exe (DAT_004cae5c…DAT_004cae94).
/// Palabra: bits 0–2 botones sostenidos (1 izq., 2 der., 4 medio), 8/0x10/0x20 recién pulsados, 0x40/0x80/0x100 recién soltados,
/// 0x200 se movió, 0x400 ratón encendido.</summary>
public sealed class Raton
{
	public ushort Palabra = 0x400;      // DAT_004cae5c (0x400 lo pone el arranque)
	public ushort Previa;               // DAT_004cae5e
	public short X, Y;                  // DAT_004cae60/62
	public short XAnt, YAnt;            // DAT_004cae64/66
	public ushort MinX, MinY;           // DAT_004cae68 (límites de FUN_00446a3b)
	public ushort MaxX = 0xffff, MaxY = 0xffff; // DAT_004bcde0
	public ushort CrudoBotones;         // DAT_004cae90: lo que entrega el sistema
	public short CrudoX, CrudoY;        // DAT_004cae92/94
	/// <summary>NOTA DEL REMAKE: en los menús del remake (Interfaz.RatonConSigno) el ratón sale del panel del exe a x/y negativas; los límites por omisión
	/// (0…0xffff) no lo recortan a 0.</summary>
	public bool ConSigno;
	public byte Cursor;                 // DAT_004cae84
	public ushort CursorCuadro;         // DAT_004cae6c
	public uint CursorEspera;           // DAT_004cae88 (temporizador)

	public Raton() => PonerCursor(1);

	/// <summary>FUN_004469d1: cambia el cursor; su animación arranca en el primer cuadro.</summary>
	public void PonerCursor(byte cursor)
	{
		if (Cursor == cursor)
			return;
		Cursor = cursor;
		CursorCuadro = Cursores.Tabla[cursor].Primero;
		CursorEspera = Cursores.Tabla[cursor].Espera;
	}

	/// <summary>FUN_00446a3b: límites del ratón.</summary>
	public void Limitar(ushort x0, ushort y0, ushort x1, ushort y1)
	{
		MinX = x0; MinY = y0; MaxX = x1; MaxY = y1;
	}

	/// <summary>FUN_00446a68: sin límites.</summary>
	public void SinLimites() => Limitar(0, 0, 0xffff, 0xffff);

	ushort sinLeer, porSoltar;

	/// <summary>FUN_0047b1ff (los botones en la ventana): 1 el izquierdo, 2 el derecho, 4 el de en medio. Un botón que se pulsa y se suelta entre dos cuadros se queda
	/// abajo hasta que <see cref="Leer"/> lo ve; si no, el clic se perdería.</summary>
	public void Boton(ushort bit, bool abajo)
	{
		if (abajo)
		{
			CrudoBotones |= bit;
			sinLeer |= bit;
			porSoltar &= (ushort)~bit;
		}
		else if ((sinLeer & bit) != 0)
			porSoltar |= bit;
		else
			CrudoBotones &= (ushort)~bit;
	}

	/// <summary>FUN_0044696f: apaga el ratón (quita 0x400; con él encendido, ~FUN_004468d9 repone el fondo guardado bajo el cursor en la
	/// superficie, que el remake no guarda).</summary>
	public void Apagar() => Palabra = (ushort)(Palabra & 0xfbff);

	/// <summary>FUN_00446959: enciende el ratón (pone 0x400; si estaba apagado, ~FUN_0044682c dibuja su cuadro en la superficie, que el remake no guarda).</summary>
	public void Encender() => Palabra |= 0x400;

	/// <summary>FUN_00446a02: ¿el ratón está dentro del rectángulo inclusivo? (compara la posición sin signo).</summary>
	public bool Dentro(short x0, short y0, short x1, short y1) =>
		x0 <= (ushort)X && (ushort)X <= x1 && y0 <= (ushort)Y && (ushort)Y <= y1;

	/// <summary>FUN_00446a8b: lee el ratón del sistema (FUN_00446d99), lo recorta a sus límites, marca flancos y movimiento y anima
	/// el cursor. Corre al final de cada cuadro (el bucle principal del exe): lo que lee lo usa el gestor del cuadro siguiente.</summary>
	public void Leer()
	{
		if ((Palabra & 0x400) == 0)
			return;
		Previa = Palabra;
		XAnt = X; YAnt = Y;
		X = CrudoX; Y = CrudoY; Palabra = CrudoBotones;   // FUN_00446d99
		CrudoBotones &= (ushort)~porSoltar;
		sinLeer = porSoltar = 0;
		int x = X, y = Y;
		var libre = ConSigno && MinX == 0 && MinY == 0;
		if (X < MinX && !libre) x = MinX;
		else if (MaxX < X) x = MaxX;
		int ny = Y;
		if (Y < MinY && !libre) ny = MinY;
		else if (MaxY < Y) ny = MaxY;
		if ((short)x != X || (ushort)ny != (ushort)Y)
		{
			X = (short)x; Y = (short)ny;                    // FUN_00446d45 (además mueve el ratón del sistema)
		}
		byte cambio = (byte)(Previa ^ Palabra);
		if ((cambio & 1) != 0) Palabra |= (ushort)((Palabra & 1) == 0 ? 0x40 : 8);
		if ((cambio & 2) != 0) Palabra |= (ushort)((Palabra & 2) == 0 ? 0x80 : 0x10);
		if ((cambio & 4) != 0) Palabra |= (ushort)((Palabra & 4) == 0 ? 0x100 : 0x20);
		if (X != XAnt || Y != YAnt) Palabra |= 0x200;
		if ((Previa & 0x400) != 0) Palabra |= 0x400;
		if (CursorEspera == 0)
		{
			var c = Cursores.Tabla[Cursor];
			CursorEspera = c.Espera;
			if (CursorCuadro < c.Ultimo)
			{
				CursorCuadro++;
				return;
			}
			CursorCuadro = c.Primero;
		}
	}

	/// <summary>FUN_0044682c + FUN_0044673c (al final del dibujo de las capas): con el ratón encendido, su cuadro en (X, Y) y, si hay
	/// texto de ayuda, el recuadro a la derecha del cursor (x = X + dx + ancho del cuadro): fondo granate, marco negro y el texto con
	/// sombra en fuente 1, centrado, 3 px abajo.</summary>
	public void Dibujar(IPintor p, Interfaz ui)
	{
		if ((Palabra & 0x400) == 0) return;
		var c = ui.CuadroRaton(CursorCuadro);
		p.SpriteRaton(CursorCuadro, X, Y, 6);
		if (ui.AyudaCortada.Length == 0) return;
		short x = (short)(c.Ancho + c.Dx + X);
		p.Rectangulo(x + 1, Y + 1, ui.AnchoAyuda - 2 + x, ui.AltoAyuda - 2 + Y, ui.Granate);
		Win.Recuadro(p, x, Y, ui.AnchoAyuda + x - 1, ui.AltoAyuda + Y - 1, ui.Negro);
		p.TextoSombra((short)(ui.AnchoAyuda / 2 + x), (short)(Y + 3), ui.AyudaCortada, ui.Blanco, 7, 1, ui.Negro);
	}
}
