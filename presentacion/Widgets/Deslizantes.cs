using OpenArsenal.Logica.Interfaz;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Ventana que se desliza ("SlidePanelObj", vtable 0x4b427c, constructor FUN_0047c5ec): un Panel con dos posiciones de su
/// esquina, la activa (+0x50/+0x52 = la del constructor + desplazamiento) y la de reposo (+0x54/+0x56 = la del constructor), velocidad
/// (+0x58/+0x5a) y sprite de fondo (+0x5c). Activar (0x68) la manda a la activa, desactivar (0x6c) a la de reposo; cada cuadro con
/// animación (DAT_004d4b6c) avanza con la tabla de escalones 0x4c521c (Logica.Interfaz.Suavizado.Ventana).</summary>
public class SlidePanel : Panel
{
	public short ActivoX, ActivoY, ReposoX, ReposoY; // +0x50..+0x56
	public short VelX, VelY;                         // +0x58, +0x5a
	public ushort SpriteFondo;                           // +0x5c: sprite de fondo (banco 4)

	public SlidePanel(Interfaz ui, ushort id, short x, short y, short ancho, short alto, short dx, short dy, ushort fondo)
		: base(ui, id, x, y, ancho, alto, 0, ui.Negro, ui.Gris, ui.Blanco, 6)
	{
		SpriteFondo = fondo;
		Estado |= 8;
		ActivoX = (short)(X0 + dx); ActivoY = (short)(Y0 + dy); ReposoX = X0; ReposoY = Y0; // FUN_0047c5ec los pone directo (FUN_0047c662, vslot 0x158, hace lo mismo y solo la llama el constructor)
	}

	/// <summary>vslot 0x8 (FUN_0047c65c).</summary>
	public override string Nombre() { Traza(0x08); return "SlidePanelObj"; }

	/// <summary>vslot 0x18 (FUN_0047c82b): avanza (0x154), pinta su sprite de fondo centrado y luego como Panel (FUN_0047c28a).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarDeslizante(p);
	}

	/// <summary>FUN_0047c82b sin despacho virtual (como lo llaman los dibujos de las clases hijas).</summary>
	protected void DibujarDeslizante(IPintor p)
	{
		Deslizar();
		p.Sprite(SpriteFondo, (X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, 6);
		DibujarFondo(p);
		DibujarHijos(p);
	}

	/// <summary>vslot 0x70 (FUN_0047c89d): ¿está en la posición activa?</summary>
	public override bool PuedeDesactivarse() { Traza(0x70); return ActivoX == X0 && ActivoY == Y0; }
	/// <summary>¿Está en reposo? (para quien la dibuja o la prueba, sin pasar por la vslot).</summary>
	public bool PuedeActivarseSinTraza => ReposoX == X0 && ReposoY == Y0;
	/// <summary>vslot 0x74 (FUN_0047c8b8): ¿está en reposo?</summary>
	public override bool PuedeActivarse() { Traza(0x74); return ReposoX == X0 && ReposoY == Y0; }
	/// <summary>vslot 0x78 (FUN_0047c8d3): suena al salir (sonido 3 con la x del centro).</summary>
	public override void AlActivar() { Traza(0x78); Ui.Sonar(3, (short)CentroX()); }
	/// <summary>vslot 0x7c (FUN_0047c8d3).</summary>
	public override void AlDesactivar() { Traza(0x7c); Ui.Sonar(3, (short)CentroX()); }

	/// <summary>vslot 0x88 (FUN_0047c689).</summary>
	public override void CursorPorEstilo() { Traza(0x88); Ui.Raton.PonerCursor((Estilo & 0x400) != 0 ? (byte)0x17 : (byte)0x18); }

	/// <summary>vslot 0xac (FUN_0047c87b): mueve también sus dos destinos.</summary>
	public override void Mover(short dx, short dy)
	{
		Traza(0xac);
		ReposoX += dx; ReposoY += dy; ActivoX += dx; ActivoY += dy;
		MoverPanel(dx, dy);
	}

	/// <summary>vslot 0x154 (FUN_0047c750): un paso hacia su destino con frenado por escalones; al llegar quita 0x40/0x80 y avisa (0x80
	/// en la activa, 0x84 en reposo).</summary>
	public virtual void Deslizar()
	{
		Traza(0x154);
		DeslizarSlide();
	}

	/// <summary>FUN_0047c750 sin despacho virtual.</summary>
	protected void DeslizarSlide()
	{
		if (!Ui.AnimarPaneles) return;
		if ((Estado & 0xc0) == 0 && VelX == 0 && VelY == 0) return;
		short dx = 0, dy = 0;
		if ((Estado & 0x40) != 0) { dx = (short)(ActivoX - X0); dy = (short)(ActivoY - Y0); }
		else if ((Estado & 0x80) != 0) { dx = (short)(ReposoX - X0); dy = (short)(ReposoY - Y0); }
		// FUN_0047c6d3 (con el frenado FUN_0047c69c): cada eje toma su velocidad nueva de la tabla de escalones
		VelX = (short)Suavizado.Paso(Suavizado.Ventana, dx, VelX);
		VelY = (short)Suavizado.Paso(Suavizado.Ventana, dy, VelY);
		if (VelX == 0 && VelY == 0)
		{
			if (dx == 0 && dy == 0)
			{
				Estado &= 0xff3f;
				if (PuedeDesactivarse()) AlLlegarActivo();
				else if (PuedeActivarse()) AlLlegarReposo();
			}
		}
		else
			MoverPanel(VelX, VelY);
	}
}

/// <summary>Cajón con pestaña ("TabPanelObj", vtable 0x4b43d8): una SlidePanel con una pestaña (+0x60/+0x62
/// centro relativo, +0x64/+0x66 tamaño, +0x68 sprite) y su rótulo (+0x6a, también su ayuda). Pulsar la pestaña la abre; al dejar de
/// estar bajo el ratón se cierra.</summary>
public class TabPanel : SlidePanel
{
	public short PestanaX, PestanaY, PestanaAncho, PestanaAlto; // +0x60..+0x66
	public ushort PestanaSprite, Rotulo;                       // +0x68, +0x6a

	// FUN_0047c8e6: constructor de TabPanel
	public TabPanel(Interfaz ui, ushort id, short x, short y, short ancho, short alto, short dx, short dy, ushort fondo,
		short px, short py, short pancho, short palto, ushort psprite, ushort rotulo)
		: base(ui, id, x, y, ancho, alto, dx, dy, fondo)
	{
		PestanaX = px; PestanaY = py; PestanaAncho = pancho; PestanaAlto = palto; PestanaSprite = psprite; Rotulo = rotulo;
		Ayuda = rotulo;
	}

	/// <summary>vslot 0x8 (FUN_0047c94a).</summary>
	public override string Nombre() { Traza(0x08); return "TabPanelObj"; }

	/// <summary>vslot 0x18 (FUN_0047c950): avanza; la pestaña (cuadro siguiente bajo el ratón); fuera de reposo, el fondo, el rótulo con
	/// contorno 14 px bajo el borde y los hijos.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		Deslizar();
		if (PestanaSprite != 0)
			p.Sprite((Estado & 4) == 0 ? PestanaSprite : PestanaSprite + 1, PestanaX + X0, PestanaY + Y0, 6);
		if (!PuedeActivarse())
		{
			int cx = (X0 + 1 + X1) / 2;
			p.Sprite(SpriteFondo, cx, (Y1 + 1 + Y0) / 2, 6);
			if (Rotulo != 0)
				p.TextoSombra(cx, (short)(Y0 + 0xe), Ui.Texto(Rotulo), Ui.Blanco, 0xf, 6, Ui.Negro);
			DibujarHijos(p);
		}
	}

	/// <summary>vslot 0x88 (FUN_0047ca53).</summary>
	public override void CursorPorEstilo() { Traza(0x88); Ui.Raton.PonerCursor(PuedeDesactivarse() ? (byte)0x18 : (byte)0x17); }

	/// <summary>vslot 0x90 (FUN_0047ca77): al dejar de estar bajo el ratón se cierra (0x6c) y se apaga.</summary>
	public override void Apagar() { Traza(0x90); Desactivar(); Estado &= 0xfffb; }

	/// <summary>vslot 0xf4 (FUN_0047ca69): abre (0x68) y pone el cursor 0x18.</summary>
	public override void Accion() { Traza(0xf4); Activar(); Ui.Raton.PonerCursor(0x18); }

	/// <summary>vslot 0x104 (FUN_0047ca88): dentro del cajón o de la pestaña (rectángulo semiabierto alrededor de su centro).</summary>
	public override bool RatonDentro()
	{
		Traza(0x104);
		var r = Ui.Raton;
		int mx = (ushort)r.X, my = (ushort)r.Y;
		if (X0 <= mx && Y0 <= my && mx <= X1 && my <= Y1) return true;
		int ax = PestanaAncho / 2, ay = PestanaAlto / 2;
		return X0 - ax + PestanaX <= mx && Y0 - ay + PestanaY <= my && mx < X0 + PestanaX + ax && my < Y0 + PestanaY + ay;
	}
}
