using OpenArsenal.Logica.Interfaz;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>La cámara de la vista de partida (FUN_0047a74f): esquina en el mundo en px (DAT_004d66f4, DAT_004d66f0), tamaño de la vista
/// (DAT_004d66e0, DAT_004d66d4) y del mundo (DAT_004c9838, DAT_004c9950), bordes (DAT_004d66e4, DAT_004d66e8), centro (DAT_004d6720,
/// DAT_004d671c) y lo mismo en celdas de 24 px; y la velocidad del desplazamiento por el borde (DAT_004c912c, DAT_004c912e).</summary>
public sealed class Camara
{
	public int Izquierda, Arriba, Derecha, Abajo, CentroX, CentroY;
	public int CeldaIzq, CeldaArriba, CeldaDer, CeldaAbajo, CeldaX, CeldaY;
	public int Ancho, Alto, AnchoMundo, AltoMundo;
	public short VelX, VelY;

	/// <summary>Escalones del desplazamiento por el borde (0x4ba9c0).</summary>
	public static readonly short[] Escalones = { 0, 1, 2, 4, 8, 16, 24, 32, 40, 44, 48, 0 };

	/// <summary>FUN_0047a74f: centra la vista en (x, y) envolviendo la esquina en el mundo (una vuelta) y recalcula bordes, centro y
	/// celdas.</summary>
	public void Centrar(short x, short y)
	{
		y = (short)(y - (short)(Alto / 2));
		short sx = (short)(x - (short)(Ancho / 2));
		if (sx < 0) sx = (short)(sx + (short)AnchoMundo);
		else if (AnchoMundo <= sx) sx = (short)(sx - (short)AnchoMundo);
		if (y < 0) y = (short)(y + (short)AltoMundo);
		else if (AltoMundo <= y) y = (short)(y - (short)AltoMundo);
		Arriba = y; Izquierda = sx;
		Derecha = Izquierda - 1 + Ancho;
		CentroX = Izquierda + Ancho / 2;
		Abajo = Arriba - 1 + Alto;
		CentroY = Arriba + Alto / 2;
		CeldaIzq = Izquierda / 0x18; CeldaArriba = Arriba / 0x18;
		CeldaDer = Derecha / 0x18; CeldaAbajo = Abajo / 0x18;
		CeldaX = CentroX / 0x18; CeldaY = CentroY / 0x18;
	}
}

/// <summary>Lo que la entrada de la pantalla de partida lee o hace fuera de la interfaz.</summary>
public interface IEntradaPartida
{
	/// <summary>DAT_004bb36c: la tecla o la orden pendiente (0x100 = ninguna).</summary>
	int Estado { get; set; }
	/// <summary>DAT_004c93f8: teclas modificadoras (0x3 = mayúsculas, 0xc = control, 0x30 = alt).</summary>
	uint Banderas { get; }
	/// <summary>DAT_004c835a: opciones de la partida (bits 1 y 2: el cursor del desplazamiento por el borde).</summary>
	ushort OpcionesPartida { get; set; }
	/// <summary>~FUN_0047a06d: las teclas del editor; verdadero si la tomó.</summary>
	bool TeclaEditor();
	/// <summary>Llama a la función del exe en esa dirección con su argumento (direcciones de 8 dígitos: menciones).</summary>
	void Llamar(uint funcion, int argumento = 0);
}

/// <summary>La entrada de la pantalla de partida (FUN_0047a2c9, FUN_00479f67, FUN_0041eb79, FUN_0041ea1a).</summary>
public static class EntradaPartida
{
	/// <summary>FUN_0047a2c9 (cada cuadro de la partida): sin foco de teclado y con una tecla pendiente, la toman el editor, las teclas
	/// (<see cref="Teclas"/>) o el paneo (<see cref="Panear"/>), y entonces se borra; luego el borde (<see cref="Borde"/>). Si el borde
	/// marcó el bit 1 pasa al 2; si solo queda el 2, se borra y el widget bajo el ratón repone su cursor (0x88).</summary>
	public static void Cuadro(Interfaz ui, Camara c, IEntradaPartida d)
	{
		if (d.Estado != 0x100 && ui.Foco == null)
		{
			if (d.TeclaEditor() || Teclas(d) || Panear(c, d)) d.Estado = 0x100;
		}
		Borde(ui, c, d);
		if ((d.OpcionesPartida & 1) == 0)
		{
			if ((d.OpcionesPartida & 2) != 0)
			{
				d.OpcionesPartida &= 0xfffd;
				ui.Bajo?.CursorPorEstilo();
			}
		}
		else d.OpcionesPartida = (ushort)(d.OpcionesPartida & 0xfffe | 2);
	}

	/// <summary>FUN_00479f67: las teclas de la partida. 0–9 eligen grupo (~FUN_004220a2, con alt ~FUN_00422145, con control ~FUN_004222ee);
	/// + y − el volumen (~FUN_00474df5), M la pausa de la música (~FUN_00474e27), P (y 0x124) ~FUN_0044dc71, 0x102 vuelve a 0x100 y sale
	/// (~FUN_00475822), 0x103–0x104 ~FUN_0044e20e, 0x106 ~FUN_00474ecf, 0x111 sin control ~FUN_00475e0e, 0x119–0x11c ~FUN_004777f2 …
	/// ~FUN_00477828. Verdadero si la tomó.</summary>
	public static bool Teclas(IEntradaPartida d)
	{
		int e = d.Estado;
		if (e > 0x2f && e < 0x3a)
		{
			int n = e - 0x30;
			if ((d.Banderas & 0xc) == 0) d.Llamar((d.Banderas & 0x30) == 0 ? 0x004220a2u : 0x00422145u, n);
			else d.Llamar(0x004222ee, n);
			return true;
		}
		if (e > 0x104)
		{
			switch (e)
			{
				case 0x106: d.Llamar(0x00474ecf); return true;
				case 0x111: if ((d.Banderas & 0xc) == 0) d.Llamar(0x00475e0e); return true;
				case 0x119: d.Llamar(0x004777f2); return true;
				case 0x11a: d.Llamar(0x00477804); return true;
				case 0x11b: d.Llamar(0x00477816); return true;
				case 0x11c: d.Llamar(0x00477828); return true;
				case 0x124: d.Llamar(0x0044dc71); return true;
				default: return false;
			}
		}
		if (e > 0x102) { d.Llamar(0x0044e20e); return true; }
		switch (e)
		{
			case 0x2b: d.Llamar(0x00474df5, 1); return true;
			case 0x2d: d.Llamar(0x00474df5, 0); return true;
			case 0x4d: case 0x6d: d.Llamar(0x00474e27); return true;
			case 0x50: case 0x70: d.Llamar(0x0044dc71); return true;
			case 0x102: d.Estado = 0x100; d.Llamar(0x00475822); return true;
			default: return false;
		}
	}

	/// <summary>FUN_0041eb79: las flechas (0x109–0x110) mueven la cámara 24 px (48 con mayúsculas) en su dirección. Verdadero si la
	/// tomó.</summary>
	public static bool Panear(Camara c, IEntradaPartida d)
	{
		short dx = 0, dy = 0;
		switch (d.Estado)
		{
			case 0x109: dx = -0x18; dy = -0x18; break;
			case 0x10a: dx = -0x18; dy = 0x18; break;
			case 0x110: dy = 0x18; break;
			case 0x10b: dx = 0x18; dy = -0x18; break;
			case 0x10f: dy = -0x18; break;
			case 0x10c: dx = 0x18; dy = 0x18; break;
			case 0x10d: dx = -0x18; break;
			case 0x10e: dx = 0x18; break;
			default: return false;
		}
		if ((d.Banderas & 3) != 0) { dx *= 2; dy *= 2; }
		c.Centrar((short)((short)c.CentroX + dx), (short)((short)c.CentroY + dy));
		return true;
	}

	/// <summary>FUN_0041ea1a: el ratón a menos de 2 px de un borde pone el cursor de flecha de su dirección (0x1a–0x21) y marca el bit 1
	/// de las opciones; con animación la velocidad sigue los escalones 0x4ba9c0 hacia ±100 (o frena) y, si no es 0, mueve la cámara (el
	/// doble con un botón del ratón).</summary>
	public static void Borde(Interfaz ui, Camara c, IEntradaPartida d)
	{
		short ox = 0, oy = 0;
		int lado = 0;
		var r = ui.Raton;
		if ((ushort)r.X < 2) { ox = -100; lado = 4; }
		else if (ui.AnchoPantalla - 2 <= (ushort)r.X) { ox = 100; lado = 8; }
		if ((ushort)r.Y < 2) { lado |= 1; oy = -100; }
		else if (ui.AltoPantalla - 2 <= (ushort)r.Y) { lado |= 2; oy = 100; }
		byte cursor = lado switch { 1 => 0x1c, 2 => 0x1d, 4 => 0x1a, 5 => 0x1e, 6 => 0x20, 8 => 0x1b, 9 => 0x1f, 10 => 0x21, _ => 0 };
		if (cursor != 0) r.PonerCursor(cursor);
		if (lado != 0) d.OpcionesPartida |= 1;
		if (!ui.Animar) return;
		c.VelX = (short)Suavizado.Paso(Camara.Escalones, ox, c.VelX);
		c.VelY = (short)Suavizado.Paso(Camara.Escalones, oy, c.VelY);
		if (c.VelX == 0 && c.VelY == 0) return;
		short vx = c.VelX, vy = c.VelY;
		if ((r.Palabra & 7) != 0) { vx *= 2; vy *= 2; }
		c.Centrar((short)((short)c.CentroX + vx), (short)(vy + (short)c.CentroY));
	}
}
