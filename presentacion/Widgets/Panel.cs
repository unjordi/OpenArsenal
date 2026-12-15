namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Contenedor de widgets del exe ("PanelObj", vtable 0x4aa7d4 de 85 vslots, constructor FUN_0043b670, destructor FUN_0047bfbd).
/// Lleva sus hijos en una <see cref="ListaExe{T}"/> (+0x40) y les reparte estado, dibujo, toque, búsqueda y desplazamiento.
/// Los hijos se dan de alta en coordenadas relativas y quedan en absolutas (0x134/0x138 los mueven al origen del panel).</summary>
public class Panel : Win
{
	public readonly ListaExe<Win> Hijos = new();

	/// <summary>FUN_0043b670: fondo, borde y borde alterno del llamador; el fondo alterno, el texto y el texto alterno son los globales
	/// negro, blanco y verde.</summary>
	public Panel(Interfaz ui, ushort id, short x, short y, short ancho, short alto, ushort estilo, uint fondo, uint borde, uint bordeAlt, byte fuente)
		: base(ui, id, x, y, ancho, alto, estilo, 0, fuente, fondo, borde, bordeAlt, ui.Negro, ui.Blanco, ui.Verde) { }

	/// <summary>vslot 0x8 (FUN_0043b6c2).</summary>
	public override string Nombre() { Traza(0x08); return "PanelObj"; }

	/// <summary>Destructor FUN_0047bfbd (vslot 0x0 = FUN_004509b5): destruye a todos sus hijos.</summary>
	// medido igual al exe (docs/diferenciales.tsv): FUN_00466203
	protected override void Liberar()
	{
		Hijos.Cursor = Hijos.Inicio.Sig;
		while (Hijos.Cuenta != 0)
			Hijos.Baja()?.Destruir();
		base.Liberar();
	}

	/// <summary>Recorre los hijos como los bucles del exe: si la llamada deja el cursor en el fin, termina.</summary>
	void Recorrer(System.Action<Win> f)
	{
		Hijos.Cursor = Hijos.Inicio.Sig;
		while (Hijos.Cursor != Hijos.Fin)
		{
			f(Hijos.Cursor.Valor);
			if (Hijos.Cursor == Hijos.Fin) return;
			Hijos.Cursor = Hijos.Cursor.Sig;
		}
	}

	/// <summary>vslot 0x18 (FUN_0047c28a): el propio fondo y borde (FUN_0047b698) y luego los hijos (0x150).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarFondo(p);
		DibujarHijos(p);
	}

	/// <summary>vslot 0x48 (FUN_00412524): el fondo no cambia bajo el ratón.</summary>
	public override uint Fondo() { Traza(0x48); return ColorFondo; }

	/// <summary>vslot 0x1c (FUN_0047c054): a sí mismo y a todos los hijos.</summary>
	public override void PonerEstado(ushort b) { Traza(0x1c); Estado |= b; Recorrer(h => h.PonerEstado(b)); }
	/// <summary>vslot 0x20 (FUN_0047c088).</summary>
	public override void QuitarEstado(ushort b) { Traza(0x20); Estado &= (ushort)~b; Recorrer(h => h.QuitarEstado(b)); }

	/// <summary>vslot 0x94 (FUN_0047c11f): oculta a los hijos y luego a sí mismo.</summary>
	public override void Ocultar() { Traza(0x94); Recorrer(h => h.Ocultar()); Estado |= 0x10; }
	/// <summary>vslot 0x98 (FUN_0047c150): se muestra y luego a los hijos.</summary>
	public override void Mostrar() { Traza(0x98); Estado &= 0xffef; Recorrer(h => h.Mostrar()); }

	/// <summary>vslot 0xa8 (FUN_0047c29e): sin hijos, el mínimo de 8×8; con hijos, crece hasta contenerlos con 1 px de margen.</summary>
	public override void TamanoMinimo()
	{
		Traza(0xa8);
		if (Hijos.Cuenta == 0)
		{
			base.TamanoMinimoWin();
			return;
		}
		ushort x0 = (ushort)X0, y1 = (ushort)Y1, y0 = (ushort)Y0, x1 = (ushort)X1;
		Hijos.Cursor = Hijos.Inicio.Sig;
		while (Hijos.Cursor != Hijos.Fin)
		{
			var h = Hijos.Cursor.Valor;
			if (h.X0 - 1 < x1) x1 = (ushort)(h.X0 - 1);
			if (h.Y0 - 1 < y1) y1 = (ushort)(h.Y0 - 1);
			if (x0 < h.X1 + 1) x0 = (ushort)(h.X1 + 1);
			if (y0 < h.Y1 + 1) y0 = (ushort)(h.Y1 + 1);
			Hijos.Cursor = Hijos.Cursor.Sig;
		}
		if (x1 < X0) X0 = (short)x1;
		if (X1 < x0) X1 = (short)x0;
		if (y1 < Y0) Y0 = (short)y1;
		if (Y1 < y0) Y1 = (short)y0;
	}

	/// <summary>vslot 0xac (FUN_0047c228): se mueve (FUN_0047b8e7) y mueve a sus hijos (0x14c).</summary>
	public override void Mover(short dx, short dy)
	{
		Traza(0xac);
		MoverPanel(dx, dy);
	}

	/// <summary>FUN_0047c228 sin despacho virtual: se mueve (FUN_0047b8e7) y mueve a sus hijos (0x14c).</summary>
	protected void MoverPanel(short dx, short dy)
	{
		X0 += dx; X1 += dx; Y0 += dy; Y1 += dy;
		MoverHijos(dx, dy);
	}

	/// <summary>vslot 0xd8 (FUN_0047c399): toca del último hijo al primero; si ninguno, él mismo si el ratón está dentro. Con el
	/// estado 0x100 sigue buscando en los hijos aunque el ratón esté fuera.</summary>
	public override Win Tocar()
	{
		Traza(0xd8);
		bool dentro = false;
		if ((Estado & 0x10) != 0 || (!(dentro = RatonDentro()) && (Estado & 0x100) == 0))
			return null;
		Hijos.Cursor = Hijos.Fin.Ant;
		while (Hijos.Cursor != Hijos.Inicio)
		{
			var r = Hijos.Cursor.Valor.Tocar();
			if (r != null) return r;
			if (Hijos.Cursor == Hijos.Inicio) break;
			Hijos.Cursor = Hijos.Cursor.Ant;
		}
		return dentro ? this : null;
	}

	/// <summary>vslot 0x10c (FUN_0047c441): él mismo o el primer descendiente con ese id.</summary>
	public override Win Buscar(ushort id)
	{
		Traza(0x10c);
		if (id == Id) return this;
		Win r = null;
		Hijos.Cursor = Hijos.Inicio.Sig;
		while (Hijos.Cursor != Hijos.Fin)
		{
			if (Hijos.Cursor.Valor.Buscar(id, out r)) return r;
			if (Hijos.Cursor == Hijos.Fin) break;
			Hijos.Cursor = Hijos.Cursor.Sig;
		}
		return null;
	}

	/// <summary>vslot 0x110 (FUN_0047c3f4).</summary>
	public override bool Buscar(ushort id, out Win w)
	{
		Traza(0x110);
		w = null;
		if (id == Id) { w = this; return true; }
		Hijos.Cursor = Hijos.Inicio.Sig;
		while (Hijos.Cursor != Hijos.Fin)
		{
			if (Hijos.Cursor.Valor.Buscar(id, out w)) return true;
			if (Hijos.Cursor == Hijos.Fin) break;
			Hijos.Cursor = Hijos.Cursor.Sig;
		}
		return false;
	}

	/// <summary>vslot 0x114 (FUN_0047c490): la búsqueda por clave en los hijos.</summary>
	public override bool BuscarClave(uint a, uint b, out Win w)
	{
		Traza(0x114);
		w = null;
		Hijos.Cursor = Hijos.Inicio.Sig;
		while (Hijos.Cursor != Hijos.Fin)
		{
			if (Hijos.Cursor.Valor.BuscarClave(a, b, out w)) return true;
			if (Hijos.Cursor == Hijos.Fin) break;
			Hijos.Cursor = Hijos.Cursor.Sig;
		}
		return false;
	}

	/// <summary>vslot 0x118 (FUN_0047c17f): un hijo fue elegido (radio): todos se levantan; el elegido se hunde después.</summary>
	public override void HijoElegido() { Traza(0x118); Recorrer(h => h.Levantar()); }

	/// <summary>vslot 0x12c (FUN_0047d8a5): el foco pasa al siguiente hijo que lo tome, después del que lo tiene (o desde el primero);
	/// sin dar la vuelta.</summary>
	public override bool TomarFoco()
	{
		Traza(0x12c);
		if (Hijos.Contiene(Ui.Foco))
		{
			if (Hijos.Cursor == Hijos.Fin) return false;
			Hijos.Cursor = Hijos.Cursor.Sig;
		}
		else
			Hijos.Cursor = Hijos.Inicio.Sig;
		while (Hijos.Cursor != Hijos.Fin)
		{
			if (Hijos.Cursor.Valor.TomarFoco()) return true;
			if (Hijos.Cursor == Hijos.Fin) return false;
			Hijos.Cursor = Hijos.Cursor.Sig;
		}
		return false;
	}

	/// <summary>vslot 0x134 (FUN_0047bff1): alta al final; el hijo pasa a coordenadas del panel.</summary>
	public virtual void Agregar(Win h)
	{
		Traza(0x134);
		AgregarDirecto(h);
	}

	/// <summary>FUN_0047bff1 sin despacho virtual (los constructores que lo llaman directo).</summary>
	protected void AgregarDirecto(Win h)
	{
		h.Padre = this;
		h.Mover(X0, Y0);
		Hijos.Cursor = Hijos.Fin.Ant;
		Hijos.AltaDespues(h);
	}

	/// <summary>vslot 0x138 (FUN_0047c027): alta antes del cursor (donde lo dejó el último recorrido).</summary>
	public virtual void AgregarAntes(Win h)
	{
		Traza(0x138);
		h.Padre = this;
		h.Mover(X0, Y0);
		Hijos.AltaAntes(h);
	}

	/// <summary>vslot 0x13c (FUN_0047c0bf): destruye a los hijos con ese id.</summary>
	public virtual void QuitarId(ushort id)
	{
		Traza(0x13c);
		Hijos.Cursor = Hijos.Inicio.Sig;
		while (Hijos.Cursor != Hijos.Fin)
		{
			if (Hijos.Cursor.Valor.Id == id)
			{
				Hijos.Baja()?.Destruir();
				continue;
			}
			Hijos.Cursor = Hijos.Cursor.Sig;
		}
	}

	/// <summary>vslot 0x140 (FUN_0047c0fd): marca a todos los hijos (estado 1) para borrarlos al dibujar.</summary>
	public virtual void MarcarHijos() { Traza(0x140); Recorrer(h => { if (!h.Persiste) h.Estado |= 1; }); }
	/// <summary>vslot 0x144 (FUN_0047c1a6).</summary>
	public virtual void ActivarHijos() { Traza(0x144); Recorrer(h => h.Activar()); }
	/// <summary>vslot 0x148 (FUN_0047c1cd).</summary>
	public virtual void DesactivarHijos() { Traza(0x148); Recorrer(h => h.Desactivar()); }
	/// <summary>vslot 0x14c (FUN_0047c1f4).</summary>
	public virtual void MoverHijos(short dx, short dy) { Traza(0x14c); Recorrer(h => h.Mover(dx, dy)); }

	/// <summary>vslot 0x150 (FUN_0047c24e): destruye a los marcados y dibuja a los demás, en orden.</summary>
	public virtual void DibujarHijos(IPintor p)
	{
		Traza(0x150);
		Hijos.Cursor = Hijos.Inicio.Sig;
		while (Hijos.Cursor != Hijos.Fin)
		{
			var h = Hijos.Cursor.Valor;
			if ((h.Estado & 1) != 0)
			{
				Hijos.Baja()?.Destruir();
				continue;
			}
			h.Dibujar(p);
			if (Hijos.Cursor == Hijos.Fin) return;
			Hijos.Cursor = Hijos.Cursor.Sig;
		}
	}
}

/// <summary>Panel que dibuja a sus hijos recortados a su rectángulo (vtable 0x4b4128, constructor ~FUN_0047c57e: sin estilo, fondo negro,
/// borde gris, borde alterno blanco, fuente 6).</summary>
public class PanelRecortado : Panel
{
	// FUN_0047c57e: constructor de PanelRecortado
	public PanelRecortado(Interfaz ui, ushort id, short x, short y, short ancho, short alto)
		: base(ui, id, x, y, ancho, alto, 0, ui.Negro, ui.Gris, ui.Blanco, 6) { }

	/// <summary>vslot 0x18 (FUN_0047c5bb): si toca el recorte, dibuja a los hijos dentro de él y lo repone (FUN_00421487).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarRecortado(p);
	}

	/// <summary>FUN_0047c5bb sin despacho virtual.</summary>
	protected void DibujarRecortado(IPintor p)
	{
		var guardado = new short[4];
		if (Recortar(guardado))
		{
			DibujarHijos(p);
			Ui.Recorte = new Interfaz.Rect { X0 = guardado[0], Y0 = guardado[1], X1 = guardado[2], Y1 = guardado[3] };
		}
	}
}
