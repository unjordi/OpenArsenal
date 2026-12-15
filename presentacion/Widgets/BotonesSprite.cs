namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Botón de sprite ("SprButton", vtable 0x496968): un Button que dibuja solo su sprite (el siguiente si está hundido) y el texto
/// con contorno negro (el texto con contorno del exe), sin fondo ni borde.</summary>
public class SprButton : Button
{
	public SprButton(Interfaz ui, ushort id, short x, short y, short ancho, short alto, System.Action<Button> accion, ushort texto,
		ushort estilo, ushort sprite, byte fuente, ushort ayuda, bool hundido,
		uint fondo, uint borde, uint bordeAlt, uint fondoAlt, uint colorTexto, uint textoAlt)
		: base(ui, id, x, y, ancho, alto, accion, texto, estilo, sprite, fuente, ayuda, hundido, fondo, borde, bordeAlt, fondoAlt, colorTexto, textoAlt) { }

	/// <summary>vslot 0x8 (FUN_0041251e).</summary>
	public override string Nombre() { Traza(0x08); return "SprButtonObj"; }

	/// <summary>vslot 0x18 (FUN_0047bd64): sprite, texto con contorno (desplazado 1 px si está hundido) con el color del borde (0x4c) y
	/// la vslot 0x38.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		int cx = (X1 + 1 + X0) / 2, cy = (Y1 + 1 + Y0) / 2;
		if (Sprite != 0)
			p.Sprite((Estado & 0x20) != 0 ? Sprite + 1 : Sprite, (short)cx, (short)cy, 6);
		if (Texto != 0)
		{
			if ((Estado & 0x20) != 0) { cx++; cy++; }
			p.TextoSombra(cx, cy, Ui.Texto(Texto), Borde(), 0xf, Fuente, Ui.Negro);
		}
		Restaurar(p);
	}
}

/// <summary>Botón de producción ("ToggleButtonObj", vtable 0x4ae1e8): un Button de radio (modo 2, id 0x38) de
/// 63×42 en (x + 1, y + 20), con el ícono como sprite y el nombre como texto; puede nacer oculto.</summary>
public class ToggleButton : Button
{
	// FUN_00456186: constructor de ToggleButton
	public ToggleButton(Interfaz ui, short x, short y, ushort texto, ushort sprite, System.Action<Button> accion, bool hundido, bool oculto, ushort ayuda)
		: base(ui, 0x38, (short)(x + 1), (short)(y + 0x14), 0x3f, 0x2a, accion, texto, 2, sprite, 6, 0, hundido,
			ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		if (!hundido && oculto) Estado |= 0x10;
		Ayuda = ayuda;
	}

	/// <summary>vslot 0x8 (FUN_0045648d).</summary>
	public override string Nombre() { Traza(0x08); return "ToggleButtonObj"; }

	/// <summary>vslot 0xf8 (FUN_004561f7): el texto de su ayuda con la demora y los costos en oro, hierro y combustible de la unidad
	/// (ayuda 0x75–0xab), el costo del edificio (0xac–0xb8) o la demora y el costo de la investigación (0xb9…).</summary>
	public override void MostrarAyuda()
	{
		Traza(0xf8);
		var t = Ui.Texto(Ayuda);
		if (Ayuda >= 0xb9)
		{
			int n = Ayuda - 0xb9;   // sin tope en el exe: «Way Point» (0x3fa) lee la fila 833 (0x4c7944), 0 en la imagen y sin escritores (rea)
			bool fila = n < Motor.Datos.Investigacion.Tiempo.Length;
			t = $"{t}\rdelay: {(fila ? Motor.Datos.Investigacion.Tiempo[n] : 0)}\rgold: {(fila ? Motor.Datos.Investigacion.Costo[n] : 0)}";
		}
		else if (Ayuda >= 0xac) t = $"{t}\rgold: {Motor.Datos.Edificios.Costo[Ayuda - 0xac]}";
		else if (Ayuda >= 0x75)
		{
			int u = Ayuda - 0x75;
			t = $"{t}\rdelay: {Motor.Datos.Unidades.Pasos[u]}\rgold: {Motor.Datos.Unidades.CostoFinanzas[u]}\riron: {Motor.Datos.Unidades.CostoMetal[u]}\rfuel: {Motor.Datos.Unidades.CostoCombustible[u]}";
		}
		Ui.MostrarAyudaTexto(t);
	}

	/// <summary>vslot 0x18 (FUN_004562c0): sombra negra corrida 2 px y el ícono encima (hundido: el fondo y el ícono 1 px abajo), nombre
	/// con contorno (gris claro, o verde si está hundido), doble marco blanco bajo el ratón y la vslot 0x38.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		int cx = (X0 + 1 + X1) / 2, cy = (Y0 + 1 + Y1) / 2;
		uint color;
		if ((Estado & 0x20) == 0)
		{
			p.Rectangulo(X0 + 2, Y0 + 2, X1 + 2, Y1 + 2, Ui.Negro);
			p.Sprite(Sprite, (short)cx, (short)cy, 6);
			color = Ui.GrisClaro;
		}
		else
		{
			p.Rectangulo(X0, Y0, X1 + 2, Y1 + 2, Ui.Negro);
			p.Sprite(Sprite, (short)(cx + 1), (short)(cy + 1), 6);
			cx++; cy++;
			color = Ui.Verde;
		}
		p.TextoSombra(cx, cy, Ui.Texto(Texto), color, 0xf, 6, Ui.Negro);
		if ((Estado & 4) != 0)
		{
			Recuadro(p, X0, Y0, X1, Y1, Ui.Blanco);
			Recuadro(p, X0 - 1, Y0 - 1, X1 + 1, Y1 + 1, Ui.Blanco);
		}
		Restaurar(p);
	}
}
