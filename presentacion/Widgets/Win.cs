namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Widget raíz del exe ("WinObj", vtable 0x4b3c58 de 77 vslots, constructor FUN_0047b4a3, destructor FUN_0047b52a).
/// Todas las clases de la interfaz heredan de aquí con las mismas vslots; cada método cita la suya.
/// Estado (+0x12): 1 marcado (FUN_0047d80b) · 2 ratón pulsado sobre él · 4 bajo el ratón (resaltado) · 0x10 oculto ·
/// 0x20 hundido · 0x40 activo · 0x80 inactivo · 0x200 pulsado con el botón derecho.
/// Estilo (+0x14): &amp;3 modo de botón (0 pulsar, 1 queda hundido, 2 alternar, 3 radio) · 0x10 fondo · 0x20 marco · 0x40 bisel ·
/// 0x100/0x200 se arrastra en x/y · 0x400 cursor 0x17 · 0x800 repite la acción · 0x1000 toma el foco del teclado.</summary>
public class Win : Show
{
	public ushort Id;          // +0x10
	public ushort Estado;      // +0x12
	public ushort Estilo;      // +0x14
	public ushort Ayuda;       // +0x16: texto de ayuda (índice de la tabla de textos DAT_004ca3f4)
	public short X0, Y0, X1, Y1; // +0x18..+0x1e, inclusivo
	public byte Fuente;        // +0x20
	public uint ColorFondo;    // +0x24
	public uint ColorBordeAlt; // +0x28
	public uint ColorBorde;    // +0x2c
	public uint ColorFondoAlt; // +0x30
	public uint ColorTexto;    // +0x34
	public uint ColorTextoAlt; // +0x38
	public Win Padre;          // +0x3c

	/// <summary>FUN_0047b4a3. Los seis colores van en el orden del constructor: fondo, borde, borde alterno, fondo alterno, texto, texto alterno.</summary>
	public Win(Interfaz ui, ushort id, short x, short y, short ancho, short alto, ushort estilo, ushort ayuda, byte fuente,
		uint fondo, uint borde, uint bordeAlt, uint fondoAlt, uint texto, uint textoAlt) : base(ui)
	{
		Id = id; Estilo = estilo; Ayuda = ayuda; Estado = 0;
		X0 = x; X1 = (short)(x - 1 + ancho); Y0 = y; Y1 = (short)(y - 1 + alto);
		ColorFondo = fondo; ColorBordeAlt = bordeAlt; ColorBorde = borde; ColorFondoAlt = fondoAlt; ColorTexto = texto; ColorTextoAlt = textoAlt;
		Fuente = fuente;
	}

	protected override int IdTraza => Id;

	/// <summary>vslot 0x8 (FUN_004122cb).</summary>
	public override string Nombre() { Traza(0x08); return "WinObj"; }

	/// <summary>Destructor FUN_0047b52a (vslot 0x0 = FUN_004766af, que además libera): ningún puntero del gestor queda apuntando al widget destruido.</summary>
	protected override void Liberar()
	{
		if (Ui != null)
		{
			if (Ui.Modal == this) Ui.Modal = null;
			if (Ui.Bajo == this) Ui.Bajo = null;
			if (Ui.Capturado == this) Ui.Capturado = null;
			if (Ui.Foco == this) Ui.Foco = null;
		}
		base.Liberar();
	}

	// ---- dibujo ----

	/// <summary>vslot 0x18 (FUN_0047b698): fondo (estilo 0x10) y borde: marco (0x20) o bisel (0x40).</summary>
	public virtual void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarFondo(p);
	}

	/// <summary>vslot 0x5c (FUN_00419887): lo que se dibuja encima de los hijos; nada en el Win (la carpeta del HUD pone su pestaña).</summary>
	public virtual void DibujarEncima(IPintor p) { Traza(0x5c); }

	/// <summary>FUN_0047b698 sin despacho virtual (como lo llaman los dibujos de las clases hijas).</summary>
	protected void DibujarFondo(IPintor p)
	{
		if ((Estilo & 0x10) != 0)
			Rellenar(p, Fondo());
		if ((Estilo & 0x60) != 0)
		{
			if ((Estilo & 0x20) == 0)
				Bisel(p, X0, Y0, X1, Y1, ColorBordeAlt, ColorBorde);
			else
				Marco(p, Borde());
		}
	}

	/// <summary>FUN_0041fb39: bisel con el color claro arriba e izquierda y el oscuro abajo y derecha, sin esquinas.</summary>
	public static void Bisel(IPintor p, int x0, int y0, int x1, int y1, uint claro, uint oscuro)
	{
		p.Horizontal(x0 + 1, y0, x1 - 1, claro);
		p.Horizontal(x0 + 1, y1, x1 - 1, oscuro);
		p.Vertical(x0, y0 + 1, y1 - 1, claro);
		p.Vertical(x1, y0 + 1, y1 - 1, oscuro);
	}

	/// <summary>FUN_0041fae1: marco de un color.</summary>
	public static void Recuadro(IPintor p, int x0, int y0, int x1, int y1, uint color)
	{
		p.Horizontal(x0, y0, x1, color);
		p.Horizontal(x0, y1, x1, color);
		p.Vertical(x0, y0 + 1, y1 - 1, color);
		p.Vertical(x1, y0 + 1, y1 - 1, color);
	}

	/// <summary>vslot 0x38 (FUN_0047b5cd): con el widget oculto, oscurece su rectángulo (PTR_FUN_004baac4: el aspecto de deshabilitado).</summary>
	public virtual void Restaurar(IPintor p)
	{
		Traza(0x38);
		if ((Estado & 0x10) != 0)
			p.Restaurar(X0, Y0, X1, Y1);
	}

	/// <summary>vslot 0x3c (FUN_0047b6ed): texto centrado en el widget con su fuente y el color de texto (+0x34).</summary>
	public virtual void DibujarTexto(IPintor p, string texto)
	{
		Traza(0x3c);
		p.Texto(CentroX(), CentroY(), texto, Fuente, ColorTexto, 0xf);
	}

	/// <summary>vslot 0x48 (FUN_0047b627): color de fondo; bajo el ratón, el alterno.</summary>
	public virtual uint Fondo() { Traza(0x48); return (Estado & 4) != 0 ? ColorFondoAlt : ColorFondo; }

	/// <summary>vslot 0x4c (FUN_0047b635): color del marco; bajo el ratón, el alterno.</summary>
	public virtual uint Borde() { Traza(0x4c); return (Estado & 4) != 0 ? ColorBordeAlt : ColorBorde; }

	/// <summary>vslot 0x50 (FUN_0047b643): color de texto; hundido, el alterno.</summary>
	public virtual uint ColorDeTexto() { Traza(0x50); return (Estado & 0x20) != 0 ? ColorTextoAlt : ColorTexto; }

	/// <summary>vslot 0x54 (FUN_0047b651): rellena el rectángulo.</summary>
	public virtual void Rellenar(IPintor p, uint color) { Traza(0x54); p.Rectangulo(X0, Y0, X1, Y1, color); }

	/// <summary>vslot 0x58 (FUN_0047b675): marco del rectángulo.</summary>
	public virtual void Marco(IPintor p, uint color) { Traza(0x58); Recuadro(p, X0, Y0, X1, Y1, color); }

	// ---- banderas y geometría ----

	/// <summary>vslot 0x1c (FUN_0047b56b).</summary>
	public virtual void PonerEstado(ushort b) { Traza(0x1c); Estado |= b; }
	/// <summary>vslot 0x20 (FUN_0047b577).</summary>
	public virtual void QuitarEstado(ushort b) { Traza(0x20); Estado &= (ushort)~b; }
	/// <summary>vslot 0x24 (FUN_0047b584).</summary>
	public virtual ushort TieneEstado(ushort b) { Traza(0x24); return (ushort)(Estado & b); }
	/// <summary>vslot 0x28 (FUN_0047b591).</summary>
	public virtual ushort Ancho() { Traza(0x28); return (ushort)(X1 - X0 + 1); }
	/// <summary>vslot 0x2c (FUN_0047b59d).</summary>
	public virtual ushort Alto() { Traza(0x2c); return (ushort)(Y1 - Y0 + 1); }
	/// <summary>vslot 0x30 (FUN_0047b5a9).</summary>
	public virtual int CentroX() { Traza(0x30); return (X1 + 1 + X0) / 2; }
	/// <summary>vslot 0x34 (FUN_0047b5bb).</summary>
	public virtual int CentroY() { Traza(0x34); return (Y1 + 1 + Y0) / 2; }

	/// <summary>vslot 0x40 (FUN_0047b717): deja en la capa 7 un Bar negro 1 px adentro y un Text en el centro (alineación 0xf).</summary>
	public virtual void Etiqueta(string texto, uint color, byte fuente)
	{
		Traza(0x40);
		new Bar(Ui, (short)(X0 + 1), (short)(Y0 + 1), (short)(X1 - 1), (short)(Y1 - 1), Ui.Negro, 7);
		int cy = CentroY(), cx = CentroX();
		new Text(Ui, (short)cx, (short)cy, texto, color, 0xf, fuente, 7);
	}

	/// <summary>vslot 0x44 (FUN_0047b5f1): ¿toca el recorte vigente (DAT_004c919c…)?</summary>
	public virtual bool Visible()
	{
		Traza(0x44);
		var r = Ui.Recorte;
		return r.X0 <= X1 && X0 <= r.X1 && r.Y0 <= Y1 && Y0 <= r.Y1;
	}

	/// <summary>vslot 0x9c (FUN_0047c4d2): guarda el recorte (si se pide) y lo reduce a la intersección con el widget.</summary>
	public virtual bool Recortar(short[] guardado)
	{
		Traza(0x9c);
		ref var r = ref Ui.Recorte;
		if (guardado != null)
		{
			guardado[0] = (short)r.X0; guardado[1] = (short)r.Y0; guardado[2] = (short)r.X1; guardado[3] = (short)r.Y1;
		}
		if (r.X0 <= X1 && X0 <= r.X1 && r.Y0 <= Y1 && Y0 <= r.Y1)
		{
			if (r.X0 < X0) r.X0 = X0;
			if (X1 < r.X1) r.X1 = X1;
			if (r.Y0 < Y0) r.Y0 = Y0;
			if (Y1 < r.Y1) r.Y1 = Y1;
			return true;
		}
		return false;
	}

	/// <summary>NOTA DEL REMAKE: en el exe la raíz de la interfaz ES el panel del menú (FUN_004427d3 → FUN_0047da94: DAT_004d6764 = el panel 0x2a) y la vslot 0x140
	/// de la raíz marca a sus hijos, no a sí misma; aquí el menú es un hijo de la raíz y el marcado lo salta.</summary>
	public virtual bool Persiste => false;

	/// <summary>vslot 0x60 (FUN_0047b78c).</summary>
	public virtual void Hundir() { Traza(0x60); Estado |= 0x20; }
	/// <summary>vslot 0x64 (FUN_0047b791).</summary>
	public virtual void Levantar() { Traza(0x64); Estado &= 0xffdf; }

	/// <summary>vslot 0x68 (FUN_0047b798): activo.</summary>
	public virtual void Activar()
	{
		Traza(0x68);
		ActivarWin();
	}

	/// <summary>FUN_0047b798 sin despacho virtual.</summary>
	protected void ActivarWin()
	{
		if (PuedeActivarse()) AlActivar();
		Estado = (ushort)(Estado & 0xff7f | 0x40);
	}

	/// <summary>vslot 0x6c (FUN_0047b7bb): inactivo.</summary>
	public virtual void Desactivar()
	{
		Traza(0x6c);
		DesactivarWin();
	}

	/// <summary>FUN_0047b7bb sin despacho virtual.</summary>
	protected void DesactivarWin()
	{
		if (PuedeDesactivarse()) AlDesactivar();
		Estado = (ushort)(Estado & 0xffbf | 0x80);
	}

	/// <summary>vslot 0x70 (FUN_00401f6e).</summary>
	public virtual bool PuedeDesactivarse() { Traza(0x70); return true; }
	/// <summary>vslot 0x74 (FUN_004020eb).</summary>
	public virtual bool PuedeActivarse() { Traza(0x74); return false; }
	/// <summary>vslot 0x78.</summary>
	public virtual void AlActivar() { Traza(0x78); }
	/// <summary>vslot 0x7c.</summary>
	public virtual void AlDesactivar() { Traza(0x7c); }
	/// <summary>vslot 0x80: llegó a su posición activa (la usan las ventanas que se deslizan).</summary>
	public virtual void AlLlegarActivo() { Traza(0x80); }
	/// <summary>vslot 0x84: llegó a su posición de reposo.</summary>
	public virtual void AlLlegarReposo() { Traza(0x84); }

	/// <summary>vslot 0x88 (FUN_0047b7de): cursor según el estilo: arrastrable 0x19, 0x400 → 0x17, si no la flecha.</summary>
	public virtual void CursorPorEstilo()
	{
		Traza(0x88);
		Ui.Raton.PonerCursor((Estilo & 0x300) != 0 ? (byte)0x19 : (Estilo & 0x400) != 0 ? (byte)0x17 : (byte)1);
	}

	/// <summary>vslot 0x8c (FUN_0047b7fd).</summary>
	public virtual void Resaltar() { Traza(0x8c); Estado |= 4; }
	/// <summary>vslot 0x90 (FUN_0047b802).</summary>
	public virtual void Apagar() { Traza(0x90); Estado &= 0xfffb; }
	/// <summary>vslot 0x94 (FUN_0047b809).</summary>
	public virtual void Ocultar() { Traza(0x94); Estado |= 0x10; }
	/// <summary>vslot 0x98 (FUN_0047b80e).</summary>
	public virtual void Mostrar() { Traza(0x98); Estado &= 0xffef; }

	/// <summary>vslot 0xa0 (FUN_0047b815): limita un desplazamiento para que el widget quede dentro de su padre (1 px de margen).</summary>
	public virtual void LimitarDesplazamiento(ref short dx, ref short dy)
	{
		Traza(0xa0);
		if (Padre == null)
		{
			dx = 0; dy = 0;
			return;
		}
		short s = (short)(Padre.X0 - X0 + 1);
		if (dx < s) dx = s;
		s = (short)(Padre.Y0 - Y0 + 1);
		if (dy < s) dy = s;
		s = (short)(Padre.X1 - X1 - 1);
		if (s < dx) dx = s;
		s = (short)(Padre.Y1 - Y1 - 1);
		if (s < dy) dy = s;
	}

	/// <summary>vslot 0xa4 (FUN_0047bb00): desplaza dentro del padre por los ejes que permite el estilo.</summary>
	public virtual void MoverDentro(short dx, short dy)
	{
		Traza(0xa4);
		LimitarDesplazamiento(ref dx, ref dy);
		Arrastrar(dx, dy);
	}

	/// <summary>vslot 0xa8 (FUN_0047b888): tamaño mínimo 8×8 (compara sin signo, como el exe).</summary>
	public virtual void TamanoMinimo()
	{
		Traza(0xa8);
		TamanoMinimoWin();
	}

	/// <summary>FUN_0047b888 sin despacho virtual (lo llama también el Panel sin hijos).</summary>
	protected void TamanoMinimoWin()
	{
		ushort u = (ushort)(X1 - 8);
		if (u < X0) X0 = (short)u;
		u = (ushort)(Y1 - 8);
		if (u < Y0) Y0 = (short)u;
		u = (ushort)(X0 + 8);
		if (X1 < u) X1 = (short)u;
		u = (ushort)(Y0 + 8);
		if (Y1 < u) Y1 = (short)u;
	}

	/// <summary>vslot 0xac (FUN_0047b8e7).</summary>
	public virtual void Mover(short dx, short dy)
	{
		Traza(0xac);
		X0 += dx; X1 += dx; Y0 += dy; Y1 += dy;
	}

	/// <summary>vslot 0xb0 (FUN_0047b902): mueve solo en los ejes arrastrables (estilo 0x100 x, 0x200 y).</summary>
	public virtual void Arrastrar(short dx, short dy)
	{
		Traza(0xb0);
		if ((Estilo & 0x100) != 0) { X0 += dx; X1 += dx; }
		if ((Estilo & 0x200) != 0) { Y0 += dy; Y1 += dy; }
	}

	// ---- ratón ----

	/// <summary>vslot 0xb4: dirección de desplazamiento (vacía en la raíz).</summary>
	public virtual void DireccionB4(int d) { Traza(0xb4); }
	/// <summary>vslot 0xb8: dirección de desplazamiento (vacía en la raíz).</summary>
	public virtual void DireccionB8(int d) { Traza(0xb8); }
	/// <summary>vslot 0xbc: ¿en su mínimo? (no en la raíz).</summary>
	public virtual bool EnMinimo() { Traza(0xbc); return false; }
	/// <summary>vslot 0xc0: ¿en su máximo? (no en la raíz).</summary>
	public virtual bool EnMaximo() { Traza(0xc0); return false; }
	/// <summary>vslot 0xc4: aumentar (vacía en la raíz).</summary>
	public virtual void Aumentar() { Traza(0xc4); }
	/// <summary>vslot 0xc8: disminuir (vacía en la raíz).</summary>
	public virtual void Disminuir() { Traza(0xc8); }

	/// <summary>vslot 0xcc (FUN_0047b92b): cursor de mano.</summary>
	public virtual void CursorMano() { Traza(0xcc); Ui.Raton.PonerCursor(0x19); }

	/// <summary>vslot 0xd0: el gestor le quita la captura al soltar todos los botones.</summary>
	public virtual void AlSoltarCaptura() { Traza(0xd0); }

	/// <summary>vslot 0xd4 (FUN_0047ba02): ¿w es este widget o uno de sus ancestros?</summary>
	public virtual bool DesciendeDe(Win w)
	{
		Traza(0xd4);
		for (var p = this; p != null; p = p.Padre)
			if (p == w)
				return true;
		return false;
	}

	/// <summary>vslot 0xd8 (FUN_0047ba8c): el widget bajo el ratón (él mismo si no está oculto y el ratón está dentro).</summary>
	public virtual Win Tocar()
	{
		Traza(0xd8);
		return (Estado & 0x10) == 0 && RatonDentro() ? this : null;
	}

	/// <summary>vslot 0xdc (FUN_0047ba1a): pasa a ser el widget bajo el ratón; apaga a los que dejan de estarlo y resalta su cadena.</summary>
	public virtual void Entrar()
	{
		Traza(0xdc);
		while (Ui.Bajo != null && !DesciendeDe(Ui.Bajo))
		{
			Ui.Bajo.Apagar();
			Ui.Bajo = Ui.Bajo.Padre;
		}
		for (var p = this; p != null; p = p.Padre)
			p.Resaltar();
		Ui.Bajo = this;
		CursorPorEstilo();
		Ui.BorrarAyuda();            // FUN_004469c9
		Ui.Ayuda = 0x32;
	}

	/// <summary>vslot 0xe0: sonido al pulsar (0 = ninguno en la raíz).</summary>
	public virtual ushort Sonido() { Traza(0xe0); return 0; }

	/// <summary>vslot 0xe4 (FUN_0047b939): pulsado. Hunde (o alterna en el modo 2), marca la pulsación y suena con el paneo de x.</summary>
	public virtual void Pulsar()
	{
		Traza(0xe4);
		int modo = Estilo & 3;
		if (modo == 2 && (Estado & 0x20) != 0)
			Levantar();
		else if (modo != 2 || (Estado & 0x20) == 0)
		{
			if ((Estado & 0x20) == 0) Hundir();
		}
		Estado |= 2;
		int x = (ushort)Ui.Raton.X;
		Ui.Sonar(Sonido(), x);       // el sonido con paneo del exe: paneo por la x del ratón
	}

	/// <summary>vslot 0xe8 (FUN_0047b9db): el ratón salió con el botón pulsado: el modo 2 deshace el alterno y se suelta.</summary>
	public virtual void Salir()
	{
		Traza(0xe8);
		if ((Estado & 2) != 0)
		{
			if ((Estilo & 3) == 2) Pulsar();
			Soltar();
		}
	}

	/// <summary>vslot 0xec (FUN_0047b991): elegido (radio): avisa al padre (0x118) y queda hundido.</summary>
	public virtual void Elegir()
	{
		Traza(0xec);
		Padre?.HijoElegido();
		Hundir();
	}

	/// <summary>vslot 0xf0 (FUN_0047b9ac): soltado. El modo 0 se levanta; el modo 3 se elige.</summary>
	public virtual void Soltar()
	{
		Traza(0xf0);
		int modo = Estilo & 3;
		if (modo == 0)
		{
			if ((Estado & 0x20) != 0) Levantar();
		}
		else if (modo == 3)
			Elegir();
		Estado &= 0xfffd;
	}

	/// <summary>vslot 0xf4: la acción del widget (vacía en la raíz).</summary>
	public virtual void Accion() { Traza(0xf4); }

	/// <summary>vslot 0xf8 (FUN_0047baa9): muestra su texto de ayuda (el texto de ayuda del exe).</summary>
	public virtual void MostrarAyuda()
	{
		Traza(0xf8);
		if (Ayuda != 0)
			Ui.MostrarAyuda(Ayuda);
	}

	/// <summary>vslot 0xfc (FUN_0047bb2d): arrastre con el desplazamiento del ratón desde el cuadro anterior.</summary>
	public virtual void Arrastre()
	{
		Traza(0xfc);
		MoverDentro((short)(Ui.Raton.X - Ui.Raton.XAnt), (short)(Ui.Raton.Y - Ui.Raton.YAnt));
	}

	/// <summary>vslot 0x100 (FUN_0047bb54): el ratón sobre el widget capturado, cada cuadro: arrastre, salida, soltar y acción,
	/// repetición (estilo 0x800, DAT_004d674c = 5) y pulsación.</summary>
	public virtual void ProcesarRaton()
	{
		Traza(0x100);
		var r = Ui.Raton;
		if ((Estilo & 0x300) != 0 && (Estado & 2) != 0 && (r.Palabra & 0x200) != 0)
			Arrastre();
		if ((Estado & 0x10) != 0 || !RatonDentro())
		{
			Salir();
			return;
		}
		if ((r.Palabra & 7) == 0)
		{
			if ((Estado & 2) == 0)
				return;
			Soltar();
			Accion();
			Estado &= 0xfdff;
			return;
		}
		if ((r.Palabra & 7) == 2)
			Estado |= 0x200;
		if ((Estado & 2) != 0)
		{
			if ((Estilo & 0x800) == 0 || Ui.Repeticion != 0)
				return;
			Ui.Repeticion = 5;
			Accion();
			return;
		}
		Pulsar();
	}

	/// <summary>vslot 0x104 (FUN_0047bac5).</summary>
	public virtual bool RatonDentro()
	{
		Traza(0x104);
		var r = Ui.Raton;
		if (Ui.RatonConSigno)
			return X0 <= r.X && Y0 <= r.Y && r.X <= X1 && r.Y <= Y1;
		return X0 <= (ushort)r.X && Y0 <= (ushort)r.Y && (ushort)r.X <= X1 && (ushort)r.Y <= Y1;
	}

	/// <summary>vslot 0x15c: la de cada clase que la tiene (Win y Panel no llegan a ella; aquí no hace nada); FUN_00479ed1 la llama con un
	/// argumento en el widget que encuentra.</summary>
	public virtual void Vslot15c(int arg) { }

	/// <summary>vslot 0x108 (FUN_0047bafd): cada cuadro, para el widget bajo el ratón.</summary>
	// medido igual al exe (docs/diferenciales.tsv): FUN_0047c3ef (heredada por Panel)
	public virtual bool TickBajo() { Traza(0x108); return true; }

	/// <summary>vslot 0x10c (FUN_0047bc1c): el widget con ese id (él mismo o nadie, en la raíz).</summary>
	public virtual Win Buscar(ushort id) { Traza(0x10c); return id == Id ? this : null; }

	/// <summary>vslot 0x110 (FUN_0047bc02).</summary>
	public virtual bool Buscar(ushort id, out Win w)
	{
		Traza(0x110);
		w = id == Id ? this : null;
		return w != null;
	}

	/// <summary>vslot 0x114: búsqueda por clave (nadie, en la raíz).</summary>
	public virtual bool BuscarClave(uint a, uint b, out Win w) { Traza(0x114); w = null; return false; }

	/// <summary>vslot 0x118: un hijo fue elegido (radio).</summary>
	public virtual void HijoElegido() { Traza(0x118); }
	/// <summary>vslot 0x11c.</summary>
	public virtual void Vslot11c() { Traza(0x11c); }
	/// <summary>vslot 0x120.</summary>
	public virtual void Vslot120() { Traza(0x120); }

	// ---- teclado ----

	/// <summary>vslot 0x124 (FUN_0047d887).</summary>
	public virtual bool TieneFoco() { Traza(0x124); return Ui.Foco == this; }

	/// <summary>vslot 0x128 (FUN_0047d87e): el teclado de cada cuadro; en la raíz el foco sube al padre.</summary>
	public virtual void Teclado() { Traza(0x128); Ui.Foco = Padre; }

	/// <summary>vslot 0x12c (FUN_0047d893): toma el foco si su estilo lo permite (0x1000).</summary>
	public virtual bool TomarFoco()
	{
		Traza(0x12c);
		if ((Estilo & 0x1000) == 0)
			return false;
		Ui.Foco = this;
		return true;
	}
}
