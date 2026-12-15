using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.SeleccionDelJugador
{
	/// <summary>Panel del menú del recuadro ("UserPanelObj", vtable 0x4ae31c, constructor FUN_004565a0): Panel de 0xbd×0x14 en (0, 0), estilo 0,
	/// fondo negro, borde gris, alterno blanco, fuente 6, con el id del tipo de menú (0x6f unidad, 0x70, 0x71 selección…) y el botón de
	/// cerrar arriba a la derecha (<see cref="MenuDelRecuadro.BotonCerrar"/>). Las celdas son <see cref="ToggleButton"/> de tres por fila.</summary>
	public sealed class UserPanel : Panel
	{
		readonly MenuDelRecuadro menu;

		public UserPanel(Interfaz ui, ushort tipo, MenuDelRecuadro menu)
			: base(ui, tipo, 0, 0, 0xbd, 0x14, 0, ui.Negro, ui.Gris, ui.Blanco, 6)
		{
			this.menu = menu;
			Agregar(menu.BotonCerrar());
		}

		/// <summary>vslot 0x8 (FUN_0045663b).</summary>
		public override string Nombre() { Traza(0x08); return "UserPanelObj"; }

		/// <summary>vslot 0x18 (FUN_00456641): el sprite 0x108f en (+0x61, +0x1f) y, según el tipo de menú (id), su ícono en (+0xc, +0xb) y su
		/// título con sombra negra (alineación 9, fuente 6) en (+0x1e, +0x12): 0x6f (ícono 0x1088) el de la enfocada si es unidad (0x24):
		/// «rango nombre» con el texto 0x69 + rango (+0x1e) si tiene rango, si no solo el nombre (0xd0), en blanco; 0x70 (0x1089) el texto
		/// 0x65 en blanco; 0x71 (0x108a, 0x108d en +0x21, 0x108e en +100) los textos 0x20 en +0x28 y 0x67 en +0x6b, en verde; 0x72 (0x108b)
		/// el texto 0xac + tipo de la enfocada (0xa8) en blanco si la hay; 0x73 (0x108c) su nombre en blanco. Luego como Panel (FUN_0047c28a)
		/// y otra vez su fondo y borde (FUN_0047b698). NOTA DEL REMAKE: con 0x73 el exe no mira si hay enfocada; aquí sin ella no hay título.</summary>
		public override void Dibujar(IPintor p)
		{
			Traza(0x18);
			p.Sprite(0x108f, (short)(X0 + 0x61), (short)(Y0 + 0x1f), 6);
			var e = menu.Enfocada?.Invoke();
			int x = X0 + 0x1e, y = Y0 + 0x12;
			switch (Id)
			{
				case 0x6f:
					p.Sprite(0x1088, (short)(X0 + 0xc), (short)(Y0 + 0xb), 6);
					if (e != null && e.EsUnidad)
						p.TextoSombra(x, y, e.Rango != 0 ? $"{Ui.Texto((ushort)(e.Rango + 0x69))} {e.NombreUnidad}" : e.NombreUnidad, Ui.Blanco, 9, 6, Ui.Negro);
					break;
				case 0x70:
					p.Sprite(0x1089, (short)(X0 + 0xc), (short)(Y0 + 0xb), 6);
					p.TextoSombra(x, y, Ui.Texto(0x65), Ui.Blanco, 9, 6, Ui.Negro);
					break;
				case 0x71:
					p.Sprite(0x108a, (short)(X0 + 0xc), (short)(Y0 + 0xb), 6);
					p.Sprite(0x108d, (short)(X0 + 0x21), (short)(Y0 + 0xb), 6);
					p.TextoSombra(X0 + 0x28, y, Ui.Texto(0x20), Ui.Verde, 9, 6, Ui.Negro);
					p.Sprite(0x108e, (short)(X0 + 100), (short)(Y0 + 0xb), 6);
					p.TextoSombra(X0 + 0x6b, y, Ui.Texto(0x67), Ui.Verde, 9, 6, Ui.Negro);
					break;
				case 0x72:
					p.Sprite(0x108b, (short)(X0 + 0xc), (short)(Y0 + 0xb), 6);
					if (e != null)
						p.TextoSombra(x, y, Ui.Texto((ushort)((e.Tipo & 0xff) + 0xac)), Ui.Blanco, 9, 6, Ui.Negro);
					break;
				case 0x73:
					p.Sprite(0x108c, (short)(X0 + 0xc), (short)(Y0 + 0xb), 6);
					if (e != null)
						p.TextoSombra(x, y, e.NombreUnidad, Ui.Blanco, 9, 6, Ui.Negro);
					break;
			}

			DibujarFondo(p);
			DibujarHijos(p);
			DibujarFondo(p);
		}
	}

	/// <summary>El menú flotante del recuadro (DAT_004d6680, uno a la vez) colgado de la raíz de la vista (DAT_004d667c).</summary>
	public sealed class MenuDelRecuadro
	{
		public readonly Interfaz Ui;
		/// <summary>DAT_004d667c: el panel de la vista del que cuelga el menú.</summary>
		public Panel Raiz;
		/// <summary>DAT_004d6680: el menú abierto (o nada).</summary>
		public UserPanel Actual;
		/// <summary>DAT_004d6674: la enfocada (la lee el título del menú).</summary>
		public System.Func<ISeleccionable> Enfocada;
		/// <summary>DAT_004d6678 &amp; 4: hay un menú de selección armado (lo pone quien lo arma, lo apaga <see cref="Cerrar"/>).</summary>
		public bool Opcion4;

		public MenuDelRecuadro(Interfaz ui, Panel raiz) => (Ui, Raiz) = (ui, raiz);

		/// <summary>El botón de cerrar (FUN_0047bc31 con la vtable de SprButton 0x496968): id 0x38 de 0x10×0x10 en (0xab, 2), sprite 0x168,
		/// fuente 6; su acción es <see cref="CerrarConBoton"/>.</summary>
		public SprButton BotonCerrar() => new(Ui, 0x38, 0xab, 2, 0x10, 0x10, _ => CerrarConBoton(), 0, 0, 0x168, 6, 0, false,
			Ui.Negro, Ui.Gris, Ui.Blanco, Ui.Negro, Ui.Blanco, Ui.Verde);

		/// <summary>FUN_004564bc: con un menú abierto, destruye sus hijos (FUN_0041c277), lo deja de 0x14 de alto, le pone el id del tipo y le
		/// agrega un botón de cerrar nuevo (0x134); sin menú, crea el UserPanel (FUN_004565a0) y lo cuelga de la raíz (0x134).</summary>
		public void Abrir(ushort tipo)
		{
			if (Actual != null)
			{
				Actual.Hijos.Cursor = Actual.Hijos.Inicio.Sig;
				while (Actual.Hijos.Cuenta != 0)
					Actual.Hijos.Baja()?.Destruir();
				Actual.Y1 = (short)(Actual.Y0 + 0x13);
				Actual.Id = tipo;
				Actual.Agregar(BotonCerrar());
				return;
			}

			Actual = new UserPanel(Ui, tipo, this);
			Raiz.Agregar(Actual);
		}

		/// <summary>FUN_00456941: al empezar una fila (x = 0) el menú crece 0x2a; agrega la celda (0x134) y avanza x 0x3f, o tras la tercera
		/// (x ≥ 0x7e) vuelve a 0 y baja y 0x2a.</summary>
		public void AgregarCelda(Win celda, ref short x, ref short y)
		{
			if (x == 0)
				Actual.Y1 += 0x2a;
			Actual.Agregar(celda);
			if (x < 0x7e)
				x += 0x3f;
			else
			{
				x = 0;
				y += 0x2a;
			}
		}

		/// <summary>FUN_00456bea: completa la última fila (las celdas sin contar el botón de cerrar, de tres en tres) con celdas vacías: sprite
		/// 0x6a, sin texto, ayuda 6, que cierran el menú como el botón.</summary>
		public void Rellenar(short x, short y)
		{
			var r = (uint)(Actual.Hijos.Cuenta - 1) % 3;
			if (r == 0)
				return;
			for (var i = 0; i < 3 - r; i++)
				AgregarCelda(new ToggleButton(Ui, x, y, 0, 0x6a, _ => CerrarConBoton(), false, false, 6), ref x, ref y);
		}

		/// <summary>FUN_00456987: la primera vez (sin el estado 8) a 0x32 px del ratón, a la derecha (abajo) si está en la mitad izquierda
		/// (de arriba) de la pantalla y si no a la izquierda (arriba), y se marca con el estado 8 (0x1c); se mueve (0xac) y, si se sale por
		/// arriba o por abajo de la raíz, se mete.</summary>
		public void Colocar(int ratonX, int ratonY)
		{
			short x = 0, y = 0;
			if (Actual.TieneEstado(8) == 0)
			{
				x = (short)(ratonX < Ui.AnchoPantalla / 2 ? ratonX + 0x32 : ratonX - Actual.X1 - 0x32);
				y = (short)(ratonY < Ui.AltoPantalla / 2 ? ratonY + 0x32 : ratonY - Actual.Y1 - 0x32);
				Actual.PonerEstado(8);
			}

			Actual.Mover(x, y);
			if (Actual.Y0 < Raiz.Y0)
				Actual.Mover(0, (short)(Raiz.Y0 - Actual.Y0));
			else if (Raiz.Y1 < Actual.Y1)
				Actual.Mover(0, (short)(Raiz.Y1 - Actual.Y1));
		}

		/// <summary>0x456b86 (la acción del botón de cerrar y de las celdas de relleno; Ghidra la toma por un thunk): DAT_004d6678 |= 2 y
		/// cierra (FUN_00456b6a).</summary>
		public void CerrarConBoton()
		{
			Opcion2 = true;
			Cerrar();
		}

		/// <summary>FUN_00456b6a: el menú se marca para borrarse (estado 1), queda sin menú y se apaga DAT_004d6678 &amp; 4.</summary>
		public void Cerrar()
		{
			if (Actual != null)
				Actual.Estado |= 1;
			Actual = null;
			Opcion4 = false;
		}

		/// <summary>DAT_004c835c: el jugador local.</summary>
		public byte JugadorLocal;
		/// <summary>DAT_004d6678 &amp; 8: modo editor.</summary>
		public bool Editor;
		/// <summary>Los grupos y la selección (comparten DAT_004d6678 &amp; 2, que apaga la deselección).</summary>
		public GruposDeControl Grupos;
		bool opcion2;
		/// <summary>DAT_004d6678 &amp; 2: no se arman menús de unidad ni de edificio (lo pone cerrar con el botón; lo apaga deseleccionar).</summary>
		public bool Opcion2
		{
			get => Grupos?.Opcion2 ?? opcion2;
			set { if (Grupos != null) Grupos.Opcion2 = value; else opcion2 = value; }
		}
		/// <summary>~FUN_00456410: la orden de patrullar a la enfocada (por la red, 0.4).</summary>
		public System.Action<ISeleccionable> Patrullar;
		/// <summary>~FUN_0044def2(id): el comando de red 5, destruir el objeto con ese id (+0x2c; 0.4).</summary>
		public System.Action<int> DestruirPorRed;
		/// <summary>~FUN_00475c46: la red está caída (muestra el aviso y la orden no sale; 0.4).</summary>
		public System.Func<bool> RedCaida = () => false;
		/// <summary>~FUN_004258fa: el id (+0x2c) del grupo (el punto de reunión) del jugador local en la celda del edificio (lista DAT_004d6628), o
		/// nada.</summary>
		public System.Func<ISeleccionable, int?> GrupoEnEdificio = _ => null;
		/// <summary>~FUN_00456aed: manda por la red la cantidad pulsada (0.4).</summary>
		public System.Action<Button> OrdenCantidad;
		/// <summary>La tabla de edificios (0x4b7cd8/0x4b7cd9 + tipo·0x40): el primer y el último tipo que produce.</summary>
		public System.Func<int, (int Desde, int Hasta)> RangoProduccion = _ => (1, 0);
		/// <summary>DAT_004d6687: poniendo el punto de reunión de una fábrica.</summary>
		public bool PoniendoReunion;

		/// <summary>FUN_00456c9f (la vslot 0x198 de las unidades): si la unidad es del jugador local, es la enfocada y no está DAT_004d6678
		/// &amp; 2, abre el menú 0x6f con su ícono (ayuda 0x75 + tipo), su información, sus armas si tiene vida (0x8c), la patrulla si puede
		/// patrullar (0x50; hundida si patrulla, +0x30 &amp; 0x40000) y, si se puede destruir (0x40), «Destroy it!» (FUN_00456c57: sprite
		/// 0x6c, ayuda 0x5f; cierra y manda destruirla por la red) y en el editor «Keep» (texto 0x52, hundida con +0x30 &amp; 0x80000000, alterna esa
		/// bandera); completa la fila y lo coloca junto al ratón.</summary>
		public void MenuUnidad(ISeleccionable u, int ratonX, int ratonY)
		{
			if (u.Dueno != JugadorLocal || Enfocada?.Invoke() != u || Opcion2)
				return;
			Abrir(0x6f);
			short x = 0, y = 0;
			AgregarCelda(new CeldaIcono(Ui, this, x, y, (ushort)((byte)u.Tipo + 0x75)), ref x, ref y);
			AgregarCelda(new CeldaInfo(Ui, this, x, y), ref x, ref y);
			if (u.TieneVida)
				AgregarCelda(new CeldaArmas(Ui, this, x, y), ref x, ref y);
			if (u.PuedePatrullar)
				AgregarCelda(new CeldaPatrulla(Ui, this, x, y, _ => Patrullar?.Invoke(Enfocada?.Invoke()), (u.Banderas30 >> 18 & 1) != 0), ref x, ref y);
			if (u.Destruible)
			{
				AgregarCelda(CeldaDestruir(x, y, false), ref x, ref y);
				if (Editor)
					AgregarCelda(CeldaConservar(x, y, u), ref x, ref y);
			}

			Rellenar(x, y);
			Colocar(ratonX, ratonY);
		}

		/// <summary>FUN_004575ba (la vslot 0x198 del bulldozer): si es del jugador local, el enfocado y no está DAT_004d6678 &amp; 2, con su variable 0xb
		/// (0xff si no la tiene) abre el menú 0x73 con su información y una celda por edificio 0–9 sin requisito (0x4b7ce0 + tipo·0x40 = 0xff) o
		/// con él investigado por su dueño (DAT_004d4178): ícono 0x38 + tipo (0x4b7cd0 + tipo·0x40), hundida la de la variable, ocultas si la
		/// tiene, ayuda 0xac + tipo, acción FUN_00456a51 (su vslot 0x19c = FUN_0040f829, <see cref="GruposDeControl.EncargoDeObra"/>); completa
		/// la fila y lo coloca.</summary>
		public void MenuBulldozer(ISeleccionable u)
		{
			if (u.Dueno != JugadorLocal || Enfocada?.Invoke() != u || Opcion2)
				return;
			var obra = (ushort)(u.VariableSi(0xb) ?? 0xff);
			Abrir(0x73);
			short x = 0, y = 0;
			AgregarCelda(new CeldaInfo(Ui, this, x, y), ref x, ref y);
			for (byte t = 0; t < 10; t++)
				if (Motor.Datos.Edificios.Tech[t] == 0xff || Investigado(u.Dueno, Motor.Datos.Edificios.Tech[t]))
					AgregarCelda(new ToggleButton(Ui, x, y, 0, (ushort)(0x38 + t), c =>
					{
						if (Enfocada?.Invoke() is { } b)
							Grupos?.EncargoDeObra(b.TrabajoActual, b.VariableSi(0xb), TipoDeIcono(((Button)c).Sprite));
					}, obra == t, obra != 0xff, (ushort)(0xac + t)), ref x, ref y);
			Rellenar(x, y);
			Colocar(Ui.Raton.X, Ui.Raton.Y);
		}

		/// <summary>«Destroy it!» (FUN_00456c57): sprite 0x6c, ayuda 0x5f; cierra el menú y manda destruir a la enfocada por la red
		/// (FUN_00456b52).</summary>
		ToggleButton CeldaDestruir(short x, short y, bool oculta) => new(Ui, x, y, 0, 0x6c, _ =>
		{
			Cerrar();
			var e = Enfocada?.Invoke();
			if (e != null)
				DestruirPorRed?.Invoke(e.Id);
		}, false, oculta, 0x5f);

		/// <summary>«Keep» (FUN_00456ba3, en el editor): texto 0x52, hundida si conservar (+0x30 &amp; 0x80000000), la alterna (FUN_00456b92).</summary>
		ToggleButton CeldaConservar(short x, short y, ISeleccionable o) =>
			new(Ui, x, y, 0x52, 0, _ => Enfocada?.Invoke()?.AlternarConservar(), (o.Banderas30 >> 31) != 0, false, 0);

		/// <summary>FUN_004579cd (la vslot 0x198 de los edificios): si el edificio es del jugador local, es el enfocado y no está DAT_004d6678
		/// &amp; 2, abre el menú 0x72 con «Destroy it!» (oculta si hay encargo, +0x48 ≠ 0xff); si produce (0x7c), una celda de producción por
		/// cada tipo de su rango que puede producir (0x138; en el editor, todos) o que es el encargo: ícono tipo + 1, hundida si es el
		/// encargo, oculta si hay encargo, ayuda 0x75 + tipo, acción FUN_00456a51 (vslot 0x19c con el tipo del ícono); con cantidades (0x80)
		/// el QtyPanel con sus nueve botones (hundido el de la cantidad +0x49); con punto de reunión (0x84) «Way Point» (texto y ayuda
		/// 0x3fa, hundida si ya lo tiene, 0x1a4, acción FUN_00474485); en el editor «Keep»; completa la fila y lo coloca junto al ratón.</summary>
		public void MenuEdificio(ISeleccionable b)
		{
			if (b.Dueno != JugadorLocal || Enfocada?.Invoke() != b || Opcion2)
				return;
			Abrir(0x72);
			var (desde, hasta) = RangoProduccion(b.Tipo & 0xff);
			short x = 0, y = 0;
			AgregarCelda(CeldaDestruir(x, y, b.Encargo != 0xff), ref x, ref y);
			if (b.Produce)
				for (var t = (byte)desde; t <= hasta; t++)
				{
					if (Editor || b.PuedeProducir(t) || b.Encargo == t)
						AgregarCelda(new CeldaProduccion(Ui, this, x, y, 0, (ushort)(t + 1), c => Enfocada?.Invoke()?.Encargar(TipoDeIcono(((Button)c).Sprite)),
							b.Encargo == t, b.Encargo != 0xff, (ushort)(t + 0x75)), ref x, ref y);
					if (t == 0xff)
						break;
				}

			if (b.ConCantidad)
			{
				var qty = new QtyPanel(Ui, x, y);
				AgregarCelda(qty, ref x, ref y);
				for (byte i = 0; i < 9; i++)
					qty.Agregar(new QtyButton(Ui, i, b.Cantidad == i + 1, c => OrdenCantidad?.Invoke(c)));
			}

			if (b.ConReunion)
				AgregarCelda(new ToggleButton(Ui, x, y, 0x3fa, 0, PuntoDeReunion, b.ConPuntoReunion, false, 0x3fa), ref x, ref y);
			if (Editor)
				AgregarCelda(CeldaConservar(x, y, b), ref x, ref y);
			Rellenar(x, y);
			Colocar(Ui.Raton.X, Ui.Raton.Y);
		}

		/// <summary>~FUN_0046202a: el dueño del HQ puede investigar el tema i (con lo investigado de su campamento, DAT_004d4178, más su nación +
		/// 0x27, +0x4c del HQ).</summary>
		public System.Func<ISeleccionable, int, bool> PuedeInvestigar = (_, _) => false;
		/// <summary>DAT_004d40f8 + dueño·0x10 (FUN_0045443e): el campamento ya tiene el tema i.</summary>
		public System.Func<int, int, bool> Investigado = (_, _) => false;
		/// <summary>DAT_004d40f8 + dueño·0x10: lo investigable del campamento (la lista del HQ en el editor, FUN_00457f44); sin asignar, <see cref="Investigado"/>.</summary>
		public System.Func<int, int, bool> Investigable;
		/// <summary>~FUN_004576e0: en el editor, da por investigado el tema i al campamento.</summary>
		public System.Action<int, int> MarcarInvestigado;

		/// <summary>FUN_00457f44 (la vslot 0x198 del HQ): si es del jugador local, el enfocado y no está DAT_004d6678 &amp; 2, abre el menú 0x70
		/// («Research Options») con una celda de producción por cada uno de los 39 temas que puede investigar o que es el encargo (+0x48):
		/// ícono 0x43 + tema (tabla 0x4c3830 + tema·0x14), hundida la del encargo, ocultas si hay encargo, ayuda 0xb9 + tema, acción
		/// FUN_00456a51 (encargar); en el editor, en cambio, una celda (sin variante) por cada tema que el campamento no tiene, que lo da
		/// por investigado (FUN_00457739), y «Destroy it!» (oculta si hay encargo). Con más de una celda completa la fila y lo coloca; si
		/// no, lo cierra.</summary>
		public void MenuInvestigacion(ISeleccionable hq)
		{
			if (hq.Dueno != JugadorLocal || Enfocada?.Invoke() != hq || Opcion2)
				return;
			Abrir(0x70);
			short x = 0, y = 0;
			for (var i = 0; i < 0x27; i++)
				if (!Editor)
				{
					if (PuedeInvestigar(hq, i) || hq.Encargo == i)
						AgregarCelda(new CeldaProduccion(Ui, this, x, y, 0, (ushort)(0x43 + i), c => Enfocada?.Invoke()?.Encargar(TipoDeIcono(((Button)c).Sprite)),
							hq.Encargo == i, hq.Encargo != 0xff, (ushort)(0xb9 + i)), ref x, ref y);
				}
				else if (!(Investigable ?? Investigado)(hq.Dueno, i))
					AgregarCelda(new ToggleButton(Ui, x, y, 0, (ushort)(0x43 + i), DarInvestigado, false, false, (ushort)(0xb9 + i)), ref x, ref y);
			if (Editor)
				AgregarCelda(CeldaDestruir(x, y, hq.Encargo != 0xff), ref x, ref y);
			if (UnaCelda())
			{
				Cerrar();
				return;
			}

			Rellenar(x, y);
			Colocar(Ui.Raton.X, Ui.Raton.Y);
		}

		/// <summary>FUN_00457739: si la enfocada es un HQ (no unidad, tipo 10), da por investigado el tema del ícono a su campamento y
		/// rearma su recuadro (0x198).</summary>
		void DarInvestigado(Button c)
		{
			var e = Enfocada?.Invoke();
			if (e == null || e.EsUnidad || (byte)e.Tipo != 10)
				return;
			MarcarInvestigado?.Invoke(e.Dueno, TipoDeIcono(c.Sprite));
			e.Recuadro();
		}

		/// <summary>FUN_00457798 (la vslot 0x198 de la casa): si es del jugador local, la enfocada y no está DAT_004d6678 &amp; 2, abre el 0x72
		/// con «Destroy it!», la celda de sus civiles (<see cref="CeldaCasa"/>) y en el editor «Keep»; completa la fila y lo coloca.</summary>
		public void MenuCasa(ISeleccionable casa)
		{
			if (casa.Dueno != JugadorLocal || Enfocada?.Invoke() != casa || Opcion2)
				return;
			Abrir(0x72);
			short x = 0, y = 0;
			AgregarCelda(CeldaDestruir(x, y, false), ref x, ref y);
			AgregarCelda(new CeldaCasa(Ui, this, x, y), ref x, ref y);
			if (Editor)
				AgregarCelda(CeldaConservar(x, y, casa), ref x, ref y);
			Rellenar(x, y);
			Colocar(Ui.Raton.X, Ui.Raton.Y);
		}

		/// <summary>DAT_004c8e48 (~FUN_0040f696): el objeto sigue en la lista de adentro.</summary>
		public System.Func<ISeleccionable, bool> Adentro = _ => true;

		/// <summary>FUN_004572d2 (la vslot 0x198 de los transportes): si es del jugador local, el enfocado y no está DAT_004d6678 &amp; 2: sin
		/// pasajeros cierra el menú; con ellos abre el 0x6f con su información (<see cref="CeldaInfo"/>) y una <see cref="CeldaPasajero"/> por
		/// cada uno, completa la fila y lo coloca.</summary>
		public void MenuTransporte(ISeleccionable t)
		{
			if (t.Dueno != JugadorLocal || Enfocada?.Invoke() != t || Opcion2)
				return;
			var pasajeros = t.Pasajeros;
			if (pasajeros.Count == 0)
			{
				Cerrar();
				return;
			}

			Abrir(0x6f);
			short x = 0, y = 0;
			AgregarCelda(new CeldaInfo(Ui, this, x, y), ref x, ref y);
			foreach (var p in pasajeros)
				AgregarCelda(new CeldaPasajero(Ui, this, x, y, p), ref x, ref y);
			Rellenar(x, y);
			Colocar(Ui.Raton.X, Ui.Raton.Y);
		}

		/// <summary>FUN_00458152 (la vslot 0x198 de los edificios 11 y 12): solo en el editor y si es el enfocado, FUN_0045811a: el menú 0x72
		/// con «Destroy it!», la fila completa y colocado.</summary>
		public void MenuSoloDestruir(ISeleccionable b)
		{
			if (!Editor || Enfocada?.Invoke() != b)
				return;
			Abrir(0x72);
			short x = 0, y = 0;
			AgregarCelda(CeldaDestruir(x, y, false), ref x, ref y);
			Rellenar(x, y);
			Colocar(Ui.Raton.X, Ui.Raton.Y);
		}

		// medido igual al exe (docs/diferenciales.tsv): FUN_0047448a, FUN_00474493 (entradas de FUN_00474485)
		/// <summary>FUN_00474485 («Way Point»): con la red caída, nada; hundida, empieza a poner el punto de reunión (DAT_004d6687 = 1,
		/// DAT_004d6678 |= 2) y cierra el menú como el botón; si no, si el jugador local ya tiene su punto de reunión (un grupo) en la celda del
		/// edificio, lo manda destruir por la red.</summary>
		void PuntoDeReunion(Button c)
		{
			if (RedCaida())
				return;
			if ((c.Estado & 0x20) != 0)
			{
				PoniendoReunion = true;
				CerrarConBoton();
				return;
			}

			var grupo = GrupoEnEdificio(Enfocada?.Invoke());
			if (grupo != null)
				DestruirPorRed?.Invoke(grupo.Value);
		}

		/// <summary>FUN_004182e9: el tipo de un ícono de los menús (1–0x37 unidades, 0x38–0x42 y 0x43–0x69 los otros bancos; si no, el
		/// sprite sin su byte bajo).</summary>
		public static int TipoDeIcono(ushort sprite) => sprite < 0x38 ? sprite - 1 : sprite < 0x43 ? sprite - 0x38 : sprite < 0x6a ? sprite - 0x43 : sprite & 0xff00;

		/// <summary>FUN_00474046 (al terminar una selección, FUN_00473f16): sin selección cierra el menú; con una sola unidad lo cierra y la
		/// selecciona (FUN_0047393e); sin <paramref name="armar"/> lo cierra. Si no, abre el 0x71 con la celda de servicio si alguna lo pide
		/// (0x344: sprite 0x16be, ayuda 0x61, su cuenta, FUN_00473f3c) y una celda por tipo con su cuenta (ícono 0x4b91e2 + tipo·0x54 =
		/// tipo + 1, ayuda 0x75 + tipo, FUN_00473fb6), en el orden de la selección, salvo si todas son del mismo tipo; con más de una celda
		/// pone DAT_004d6678 &amp; 4, completa la fila y lo coloca junto al ratón; si no, lo cierra. Las celdas filtran con el bit 7 de la
		/// palabra del ratón.</summary>
		public void MenuSeleccion(GruposDeControl g, bool armar)
		{
			var n = g.Seleccion.Count;
			if (n == 1)
			{
				Cerrar();
				g.Seleccionar(g.Seleccion[0]);
				return;
			}

			if (n == 0 || !armar)
			{
				Cerrar();
				return;
			}

			var resto = new List<ISeleccionable>(g.Seleccion);
			Abrir(0x71);
			short x = 0, y = 0;
			var servicio = (short)resto.Count(u => u.NecesitaServicio);
			if (servicio != 0)
				AgregarCelda(new CeldaSeleccion(Ui, x, y, 0x16be, _ => g.FiltrarServicio((Ui.Raton.Palabra & 0x80) != 0), 0x61, servicio), ref x, ref y);
			do
			{
				var tipo = resto[0].Tipo & 0xff;
				var cuenta = (short)resto.RemoveAll(u => (u.Tipo & 0xff) == tipo);
				if (cuenta != (short)n)
					AgregarCelda(new CeldaSeleccion(Ui, x, y, (ushort)(tipo + 1), c => g.FiltrarTipo(TipoDeIcono(((Button)c).Sprite), (Ui.Raton.Palabra & 0x80) != 0),
						(ushort)(tipo + 0x75), cuenta), ref x, ref y);
			} while (resto.Count != 0);

			if (UnaCelda())
			{
				Cerrar();
				return;
			}

			Opcion4 = true;
			Rellenar(x, y);
			Colocar(Ui.Raton.X, Ui.Raton.Y);
		}

		/// <summary>FUN_004564a6: no hay menú o solo tiene una celda además del botón de cerrar.</summary>
		public bool UnaCelda() => Actual == null || Actual.Hijos.Cuenta <= 1;
	}

	/// <summary>Celda de patrulla del menú de unidad (vtable 0x4ae470, la crea FUN_00456c9f con FUN_00456186): sprite 0xa3, ayuda 0x62,
	/// hundida si la unidad patrulla (+0x30 &amp; 0x40000).</summary>
	public sealed class CeldaPatrulla : ToggleButton
	{
		readonly MenuDelRecuadro menu;

		public CeldaPatrulla(Interfaz ui, MenuDelRecuadro menu, short x, short y, System.Action<Button> accion, bool hundida)
			: base(ui, x, y, 0, 0xa3, accion, hundida, false, 0x62) => this.menu = menu;

		/// <summary>vslot 0x18 (FUN_00456e60): como ToggleButton (FUN_004562c0) y, si la enfocada puede patrullar (0x50) con la patrulla en
		/// curso (+0x32 &amp; 4), «Patroling» (texto 0x62) con la variable 0x1d / 25 detrás si no es 0, con contorno en rojo, alineación 5,
		/// fuente 9, en (+4, +2).</summary>
		public override void Dibujar(IPintor p)
		{
			base.Dibujar(p);
			var e = menu.Enfocada?.Invoke();
			if (e == null || !e.PuedePatrullar || (e.Banderas32 & 4) == 0)
				return;
			var texto = Ui.Texto(0x62);
			var n = (short)((ushort)e.Variable(0x1d) / 0x19);
			if (n != 0)
				texto = $"{texto} {n}";
			p.TextoBoton(X0 + 4, Y0 + 2, texto, Ui.Rojo, 5, 9);
		}
	}

	/// <summary>Celda del menú de producción de un edificio (vtable 0x4aeba8, la crean FUN_004579cd y FUN_00457f44 con FUN_00456186).</summary>
	public sealed class CeldaProduccion : ToggleButton
	{
		readonly MenuDelRecuadro menu;

		public CeldaProduccion(Interfaz ui, MenuDelRecuadro menu, short x, short y, ushort texto, ushort sprite, System.Action<Button> accion,
			bool hundida, bool oculta, ushort ayuda)
			: base(ui, x, y, texto, sprite, accion, hundida, oculta, ayuda) => this.menu = menu;

		/// <summary>vslot 0x18 (FUN_00457c21): como ToggleButton; hundida y con la enfocada en producción (variable 10 = total ≠ 0), la barra
		/// de avance: fondo negro de 0x2a×5 en (+0xa, Y1 − 8) y verde de ((total − variable 9)·0x27)/total en (+0xb, Y1 − 7), alto 3; y en el
		/// centro + 1 el sprite 0x6d con +0x30 &amp; 0x4000 o el 0x6e con +0x30 &amp; 2, y encima el 0x6b con +0x30 &amp; 0x40000000.</summary>
		public override void Dibujar(IPintor p)
		{
			base.Dibujar(p);
			if ((Estado & 0x20) == 0)
				return;
			var e = menu.Enfocada?.Invoke();
			if (e == null)
				return;
			var total = (ushort)e.Variable(10);
			if (total == 0)
				return;
			var hecho = (ushort)e.Variable(9);
			int y = (short)(Y1 - 7), x = (short)(X0 + 0xb);
			p.Rectangulo(x - 1, y - 1, x + 0x28, y + 3, Ui.Negro);
			p.Rectangulo(x, y, (short)(unchecked((int)((uint)(total - hecho) * 0x27)) / total) + x, y + 2, Ui.Verde);
			short cy = (short)((Y0 + 1 + Y1) / 2), cx = (short)((X1 + 1 + X0) / 2);
			if ((e.Banderas30 & 0x4000) != 0)
				p.Sprite(0x6d, (short)(cx + 1), (short)(cy + 1), 6);
			else if ((e.Banderas30 & 2) != 0)
				p.Sprite(0x6e, (short)(cx + 1), (short)(cy + 1), 6);
			if ((e.Banderas30 & 0x40000000) != 0)
				p.Sprite(0x6b, (short)(cx + 1), (short)(cy + 1), 6);
		}
	}

	/// <summary>Celda de un tipo en el menú de la selección (vtable 0x4b1ebc, la crea FUN_00474046 con FUN_00456186): lleva cuántas unidades
	/// de ese tipo (o que piden servicio) hay en la selección (+0x48).</summary>
	public sealed class CeldaSeleccion : ToggleButton
	{
		public short Cuenta;   // +0x48

		public CeldaSeleccion(Interfaz ui, short x, short y, ushort sprite, System.Action<Button> accion, ushort ayuda, short cuenta)
			: base(ui, x, y, 0, sprite, accion, false, false, ayuda) => Cuenta = cuenta;

		/// <summary>vslot 0x18 (FUN_004742a9): como ToggleButton y la cuenta («%i», FUN_0047197d) con contorno en blanco, alineación 10,
		/// fuente 6, en (X1 − 2, Y1 − 1).</summary>
		public override void Dibujar(IPintor p)
		{
			base.Dibujar(p);
			p.TextoBoton(X1 - 2, Y1 - 1, Cuenta.ToString(), Ui.Blanco, 10, 6);
		}

		/// <summary>vslot 0x100 (FUN_00474251): oculta (estado 0x10) o con el ratón fuera (0x104), sale (0xe8); con los botones sueltos
		/// (palabra del ratón &amp; 3 = 0), si estaba pulsada se suelta (0xf0) y hace su acción (0xf4); con un botón, si no estaba pulsada se
		/// pulsa (0xe4).</summary>
		public override void ProcesarRaton()
		{
			Traza(0x100);
			if ((Estado & 0x10) != 0 || !RatonDentro())
			{
				Salir();
				return;
			}

			if ((Ui.Raton.Palabra & 3) == 0)
			{
				if ((Estado & 2) == 0)
					return;
				Soltar();
				Accion();
				return;
			}

			if ((Estado & 2) == 0)
				Pulsar();
		}
	}

	/// <summary>Celda de información del recuadro: un Win (FUN_0047b4a3) id 0x38 de 0x3f×0x2a en (x + 1, y + 0x14), estilo 0, fuente 6,
	/// colores negro, gris, blanco, negro, blanco, verde.</summary>
	public abstract class CeldaInfoBase : Win
	{
		protected readonly MenuDelRecuadro Menu;

		protected CeldaInfoBase(Interfaz ui, MenuDelRecuadro menu, short x, short y, ushort ayuda)
			: base(ui, 0x38, (short)(x + 1), (short)(y + 0x14), 0x3f, 0x2a, 0, ayuda, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
			=> Menu = menu;

		/// <summary>La sombra negra corrida 2 px.</summary>
		protected void Sombra(IPintor p) => p.Rectangulo(X0 + 2, Y0 + 2, X1 + 2, Y1 + 2, Ui.Negro);

		/// <summary>Los renglones de la enfocada desde (X1 − 3, Y0 + 10), alineación 10, sombra negra: el primero en la fuente 1 y los demás en
		/// la 9, 10 px más abajo cada uno que se escribe.</summary>
		protected void Renglones(IPintor p, ISeleccionable e, params int[] vslots)
		{
			int x = (short)(X1 - 3), y = (short)(Y0 + 10);
			for (var i = 0; i < vslots.Length; i++)
			{
				var t = e.Linea(vslots[i]);
				if (t == null)
					continue;
				p.TextoSombra(x, y, t, Ui.Blanco, 10, (byte)(i == 0 ? 1 : 9), Ui.Negro);
				y += 10;
			}
		}
	}

	/// <summary>Ícono de la unidad (vtable 0x4ae5a4, ayuda 0x75 + tipo).</summary>
	public sealed class CeldaIcono : CeldaInfoBase
	{
		// FUN_00456efd: constructor de CeldaIcono
		public CeldaIcono(Interfaz ui, MenuDelRecuadro menu, short x, short y, ushort ayuda) : base(ui, menu, x, y, ayuda) { }

		/// <summary>vslot 0x18 (FUN_00456f51): la sombra y, si la enfocada es unidad (0x24), su ícono de producción 1 + tipo (0xa8) en el
		/// centro.</summary>
		public override void Dibujar(IPintor p)
		{
			Traza(0x18);
			Sombra(p);
			var e = Menu.Enfocada?.Invoke();
			if (e != null && e.EsUnidad)
				p.Sprite((e.Tipo & 0xff) + 1, (short)((X0 + 1 + X1) / 2), (short)((Y0 + 1 + Y1) / 2), 6);
		}
	}

	/// <summary>Experiencia y blindaje de la unidad (vtable 0x4ae6d8).</summary>
	public sealed class CeldaInfo : CeldaInfoBase
	{
		// FUN_00456fe0: constructor de CeldaInfo
		public CeldaInfo(Interfaz ui, MenuDelRecuadro menu, short x, short y) : base(ui, menu, x, y, 0) { }

		/// <summary>vslot 0x18 (FUN_0045702b): la sombra, el fondo granate un píxel adentro y, si la enfocada es unidad, sus renglones 0x360
		/// (experiencia) y 0x358 (blindaje).</summary>
		public override void Dibujar(IPintor p)
		{
			Traza(0x18);
			Sombra(p);
			p.Rectangulo(X0 + 1, Y0 + 1, X1 - 1, Y1 - 1, Ui.Granate);
			var e = Menu.Enfocada?.Invoke();
			if (e != null && e.EsUnidad)
				Renglones(p, e, 0x360, 0x358);
		}
	}

	/// <summary>Impactos y armas de la unidad (vtable 0x4ae80c, ~FUN_0045711f; solo si tiene vida, 0x8c).</summary>
	public sealed class CeldaArmas : CeldaInfoBase
	{
		// FUN_0045711f: constructor de CeldaArmas
		public CeldaArmas(Interfaz ui, MenuDelRecuadro menu, short x, short y) : base(ui, menu, x, y, 0) { }

		/// <summary>vslot 0x18 (FUN_0045716a): la sombra, el fondo granate y, si la enfocada es unidad, sus renglones 0x364 (impactos), 0x368,
		/// 0x36c y 0x370 (armas), y su cuadro de alcance (0x304).</summary>
		public override void Dibujar(IPintor p)
		{
			Traza(0x18);
			Sombra(p);
			p.Rectangulo(X0 + 1, Y0 + 1, X1 - 1, Y1 - 1, Ui.Granate);
			var e = Menu.Enfocada?.Invoke();
			if (e == null || !e.EsUnidad)
				return;
			Renglones(p, e, 0x364, 0x368, 0x36c, 0x370);
			e.MostrarAlcance();
		}
	}

	/// <summary>Los civiles de una casa (vtable 0x4aea74, ayuda 0xac).</summary>
	public sealed class CeldaCasa : CeldaInfoBase
	{
		// FUN_0045784d: constructor de CeldaCasa
		public CeldaCasa(Interfaz ui, MenuDelRecuadro menu, short x, short y) : base(ui, menu, x, y, 0xac) { }

		/// <summary>vslot 0x18 (FUN_0045789e): la sombra, el fondo granate y, si la enfocada no es unidad, un muñequito (sprite 0x1b5 en el
		/// color de su dueño) por cada civil (+0x49), de cinco en cinco desde (+0xc, +6) cada 10 px; y con +0x30 &amp; 0x800 el sprite 0x94a en
		/// el centro.</summary>
		public override void Dibujar(IPintor p)
		{
			Traza(0x18);
			Sombra(p);
			p.Rectangulo(X0 + 1, Y0 + 1, X1 - 1, Y1 - 1, Ui.Granate);
			var e = Menu.Enfocada?.Invoke();
			if (e == null || e.EsUnidad)
				return;
			short x = (short)(X0 + 0xc), y = (short)(Y0 + 6);
			for (var k = 1; k <= e.Cantidad; k++)
			{
				p.Sprite(0x1b5, x, y, e.Dueno);
				if (k % 5 == 0)
				{
					x = (short)(X0 + 0xc);
					y += 10;
				}
				else
					x += 10;
			}

			if ((e.Banderas30 & 0x800) != 0)
				p.Sprite(0x94a, (short)((X0 + 1 + X1) / 2), (short)((Y0 + 1 + Y1) / 2), 6);
		}
	}

	/// <summary>Un pasajero del transporte (vtable 0x4ae940, ~FUN_004573a9: el pasajero en +0x40, ayuda 0x75 + su tipo).</summary>
	public sealed class CeldaPasajero : CeldaInfoBase
	{
		public readonly ISeleccionable Pasajero;   // +0x40

		// FUN_004573a9: constructor de CeldaPasajero
		public CeldaPasajero(Interfaz ui, MenuDelRecuadro menu, short x, short y, ISeleccionable p)
			: base(ui, menu, x, y, (ushort)((byte)p.Tipo + 0x75)) => Pasajero = p;

		/// <summary>vslot 0x18 (FUN_0045740e): la sombra y, con enfocada y el pasajero aún adentro (DAT_004c8e48), su ícono 1 + tipo en el
		/// centro; con su variable 10 (total) ≠ 0 la barra de avance (negra de 0x2a×5 en (+3, Y1 − 8), verde de ((total − variable 9)·0x27)/
		/// total en (+4, Y1 − 7)), en el centro + 1 el sprite 0x6d con +0x30 &amp; 0x4000 o el 0x6e con +0x30 &amp; 2, y el 0x6b con +0x30 &amp;
		/// 0x100.</summary>
		public override void Dibujar(IPintor p)
		{
			Traza(0x18);
			Sombra(p);
			if (Menu.Enfocada?.Invoke() == null || !Menu.Adentro(Pasajero))
				return;
			var u = Pasajero;
			short cy = (short)((Y0 + 1 + Y1) / 2), cx = (short)((X0 + 1 + X1) / 2);
			p.Sprite((u.Tipo & 0xff) + 1, cx, cy, 6);
			var total = (ushort)u.Variable(10);
			if (total == 0)
				return;
			var hecho = (ushort)u.Variable(9);
			int y = (short)(Y1 - 7), x = (short)(X0 + 4);
			p.Rectangulo(x - 1, y - 1, x + 0x28, y + 3, Ui.Negro);
			p.Rectangulo(x, y, (short)(unchecked((int)((uint)(total - hecho) * 0x27)) / total) + x, y + 2, Ui.Verde);
			if ((u.Banderas30 & 0x4000) != 0)
				p.Sprite(0x6d, (short)(cx + 1), (short)(cy + 1), 6);
			else if ((u.Banderas30 & 2) != 0)
				p.Sprite(0x6e, (short)(cx + 1), (short)(cy + 1), 6);
			if ((u.Banderas30 & 0x100) != 0)
				p.Sprite(0x6b, (short)(cx + 1), (short)(cy + 1), 6);
		}
	}
}
