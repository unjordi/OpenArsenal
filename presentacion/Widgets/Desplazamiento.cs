using OpenArsenal.Logica.Interfaz;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Lista con desplazamiento ("ScrollPanelObj", vtable 0x4b4688): un PanelRecortado (estado 8) que
/// desplaza a sus hijos a lo largo de su eje (+0x50: 0 = x, ≠ 0 = y) hacia una posición (+0x58) entre 0 y su tope negativo (+0x60), con
/// dirección (+0x54), destino de arrastre (+0x5c) y velocidad (+0x64); y además entra deslizándose por el otro eje: desvío (+0x68),
/// velocidad (+0x6c) y desvío inicial (+0x70). Los dos movimientos usan la tabla de escalones 0x4c5238 (Logica.Interfaz.Suavizado.Panel).</summary>
public class ScrollPanel : PanelRecortado
{
	public bool EjeY;                          // +0x50
	public int Direccion, Posicion, Destino;   // +0x54, +0x58, +0x5c
	public int Tope, Velocidad;                // +0x60, +0x64
	public int Desvio, VelDesvio, TopeDesvio;  // +0x68, +0x6c, +0x70

	// FUN_0047cfb4: constructor de ScrollPanel
	public ScrollPanel(Interfaz ui, ushort id, short x, short y, short ancho, short alto, short tope, short topeDesvio, bool ejeY)
		: base(ui, id, x, y, ancho, alto)
	{
		EjeY = ejeY;
		Estado |= 8;
		Tope = tope;
		TopeDesvio = topeDesvio;
	}

	/// <summary>vslot 0x8 (FUN_0045e711).</summary>
	public override string Nombre() { Traza(0x08); return "ScrollPanelObj"; }

	(short, short) PorEje(int v) => EjeY ? ((short)0, (short)v) : ((short)v, (short)0);
	(short, short) PorOtroEje(int v) => EjeY ? ((short)v, (short)0) : ((short)0, (short)v);

	/// <summary>vslot 0x18 (FUN_0047d2ef): avanza (0x168) y se dibuja recortado (FUN_0047c5bb).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		Tick();
		DibujarRecortado(p);
	}

	/// <summary>vslot 0x68 (FUN_0047d025): entra: se coloca en su desvío inicial y se activa (FUN_0047b798) para volver a 0.</summary>
	public override void Activar()
	{
		Traza(0x68);
		Desvio = TopeDesvio;
		var (dx, dy) = PorOtroEje(TopeDesvio);
		MoverHijos(dx, dy);
		ActivarWin();
	}

	/// <summary>vslot 0x70 (FUN_0047d010).</summary>
	public override bool PuedeDesactivarse() { Traza(0x70); return Desvio == 0; }
	/// <summary>vslot 0x74 (FUN_0047d019).</summary>
	public override bool PuedeActivarse() { Traza(0x74); return Desvio == TopeDesvio; }
	/// <summary>vslot 0x88 (FUN_0047d007).</summary>
	public override void CursorPorEstilo() { Traza(0x88); Ui.Raton.PonerCursor(0x18); }
	/// <summary>vslot 0xb4 (FUN_0047d06a): dirección (−1, 0, 1); cancela el arrastre.</summary>
	public override void DireccionB4(int d) { Traza(0xb4); Destino = 0; Direccion = d; }
	/// <summary>vslot 0xb8 (FUN_0047d06a).</summary>
	public override void DireccionB8(int d) { Traza(0xb8); Destino = 0; Direccion = d; }
	/// <summary>vslot 0xbc (FUN_0047d055): ¿al principio?</summary>
	public override bool EnMinimo() { Traza(0xbc); return Posicion == 0; }
	/// <summary>vslot 0xc0 (FUN_0047d05e): ¿al final?</summary>
	public override bool EnMaximo() { Traza(0xc0); return Posicion == Tope; }

	/// <summary>vslot 0x154 (FUN_0047d078): arrastre a la coordenada del ratón: destino entre 0 y el tope, dirección −1.</summary>
	public virtual void ArrastrarA(int raton)
	{
		Traza(0x154);
		Destino = (EjeY ? Y0 : X0) + Posicion - raton;
		if (Tope < 1)
		{
			if (0 < Destino) Destino = 0;
			if (Destino < Tope) Destino = Tope;
		}
		else
		{
			if (Destino < 0) Destino = 0;
			if (Tope < Destino) Destino = Tope;
		}
		Direccion = -1;
	}

	/// <summary>vslot 0x158 (FUN_0047d0c0): el tope = lo que los hijos sobrepasan su tamaño (negativo o 0); si la posición quedó más
	/// allá, va hacia el tope (0xb8(1)).</summary>
	public virtual void Recalcular()
	{
		Traza(0x158);
		if (Hijos.Cuenta == 0)
		{
			Tope = 0;
			return;
		}
		int tam = EjeY ? Alto() : Ancho();
		Hijos.Cursor = Hijos.Inicio.Sig;
		var primero = Hijos.Cursor.Valor;
		Hijos.Cursor = Hijos.Fin.Ant;
		var ultimo = Hijos.Cursor.Valor;
		short sobra = (short)(tam + (EjeY ? primero.Y0 : primero.X0) - (EjeY ? ultimo.Y1 : ultimo.X1) - 1);
		Tope = sobra < 0 ? sobra : 0;
		if (Posicion < Tope) DireccionB8(1);
	}

	/// <summary>vslot 0x15c (FUN_0047d14f): pone al hijo n en el borde, de golpe.</summary>
	public override void Vslot15c(int arg) => IrA((short)arg);

	public virtual void IrA(short n)
	{
		Traza(0x15c);
		if (Hijos.Cuenta == 0) return;
		if ((uint)Hijos.Cuenta < (uint)(int)n) n = (short)Hijos.Cuenta;
		Hijos.Cursor = Hijos.Inicio.Sig;
		for (int i = n; i != 0; i--)
			if (Hijos.Cursor != Hijos.Fin) Hijos.Cursor = Hijos.Cursor.Sig;
		if (Hijos.Cursor == Hijos.Fin && Hijos.Cursor != Hijos.Inicio) Hijos.Cursor = Hijos.Cursor.Ant;
		var h = Hijos.Cursor.Valor;
		Velocidad = 0; Destino = 0; Direccion = 0;
		int d = EjeY ? Y0 - h.Y0 : X0 - h.X0;
		Posicion += d;
		var (dx, dy) = PorEje(d);
		MoverHijos(dx, dy);
	}

	/// <summary>vslot 0x160 (FUN_0047d260): un paso del contenido hacia el tope (dirección +), el destino (−) o frenando (0).</summary>
	public virtual void Desplazar()
	{
		Traza(0x160);
		if (Velocidad == 0 && Direccion == 0) return;
		int falta = Direccion > 0 ? Tope - Posicion : Direccion < 0 ? Destino - Posicion : 0;
		Velocidad = Suavizado.Paso(Suavizado.Panel, falta, Velocidad);
		if (Velocidad == 0)
		{
			if (falta == 0) { Destino = 0; Direccion = 0; }
			return;
		}
		Posicion += Velocidad;
		var (dx, dy) = PorEje(Velocidad);
		MoverHijos(dx, dy);
	}

	/// <summary>vslot 0x164 (FUN_0047d1ea): un paso de la entrada (activo: a 0; inactivo: al desvío inicial); al llegar quita 0x40/0x80.</summary>
	public virtual void DeslizarEntrada()
	{
		Traza(0x164);
		if (VelDesvio == 0 && (Estado & 0xc0) == 0) return;
		int falta = (Estado & 0x40) != 0 ? -Desvio : (Estado & 0x80) != 0 ? TopeDesvio - Desvio : 0;
		VelDesvio = Suavizado.Paso(Suavizado.Panel, falta, VelDesvio);
		if (VelDesvio == 0)
		{
			if (falta == 0) Estado &= 0xff3f;
			return;
		}
		Desvio += VelDesvio;
		var (dx, dy) = PorOtroEje(VelDesvio);
		MoverHijos(dx, dy);
	}

	/// <summary>vslot 0x168 (FUN_0047d2cf): con animación, los dos movimientos.</summary>
	public virtual void Tick()
	{
		Traza(0x168);
		if (!Ui.AnimarPaneles) return;
		Desplazar();
		DeslizarEntrada();
	}
}

/// <summary>Flecha de una lista ("ScrollBtnObj", vtable 0x4b47f4): Win con sprite (+0x40) y lista objetivo
/// (+0x44). Su id dice el sentido: 0xb/0xc atrás/adelante por la 0xb8 de la lista, 0x17/0x18 por la 0xb4. Mientras está hundida la
/// lista se desplaza; se oculta en el extremo.</summary>
public class ScrollBtn : Win
{
	public ushort Sprite;   // +0x40
	public Win Objetivo;    // +0x44

	// FUN_0047d303: constructor de ScrollBtn
	public ScrollBtn(Interfaz ui, Win objetivo, ushort id, short x, short y, short ancho, short alto, ushort sprite)
		: base(ui, id, x, y, ancho, alto, 0, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Sprite = sprite;
		Objetivo = objetivo;
	}

	/// <summary>vslot 0x8 (FUN_0047d35b).</summary>
	public override string Nombre() { Traza(0x08); return "ScrollBtnObj"; }

	bool Atras => Id == 0x17 || Id == 0xb;

	/// <summary>vslot 0x18 (FUN_0047d414): sin lista o en su extremo se oculta; si no, se muestra y pinta su sprite.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (Objetivo != null && !(Atras ? Objetivo.EnMinimo() : Objetivo.EnMaximo()))
		{
			Mostrar();
			p.Sprite(Sprite, (X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, 6);
			return;
		}
		Ocultar();
	}

	/// <summary>vslot 0x60 (FUN_0047d394): se hunde y pone en marcha la lista.</summary>
	public override void Hundir()
	{
		Traza(0x60);
		Estado |= 0x20;
		if (Objetivo == null) return;
		switch (Id)
		{
			case 0xb: Objetivo.DireccionB8(-1); break;
			case 0xc: Objetivo.DireccionB8(1); break;
			case 0x17: Objetivo.DireccionB4(-1); break;
			case 0x18: Objetivo.DireccionB4(1); break;
		}
	}

	/// <summary>vslot 0x64 (FUN_0047d3d7): se levanta y detiene la lista.</summary>
	public override void Levantar()
	{
		Traza(0x64);
		Estado &= 0xffdf;
		if (Objetivo == null || Id <= 10) return;
		if (Id < 0xd) Objetivo.DireccionB8(0);
		else if (Id > 0x16 && Id < 0x19) Objetivo.DireccionB4(0);
	}

	/// <summary>vslot 0x88 (FUN_0047d36b): cursor de flecha según el sentido.</summary>
	public override void CursorPorEstilo()
	{
		Traza(0x88);
		byte c = Id switch { 0xb => 0x2d, 0xc => 0x2e, 0x17 => 0x2b, 0x18 => 0x2c, _ => (byte)0 };
		if (c != 0) Ui.Raton.PonerCursor(c);
	}

	/// <summary>vslot 0x134 (FUN_0047d361).</summary>
	public virtual void PonerObjetivo(Win w) { Traza(0x134); Objetivo = w; }
}
