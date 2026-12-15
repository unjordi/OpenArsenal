using Recurso = OpenArsenal.Logica.Economia.Recurso;

namespace OpenArsenal.Motor.Unidades
{
	/// <summary>Lo que la producción de un edificio pide de la partida: los registros de recursos de su dueño, la diplomacia y los
	/// enlaces de otros objetos.</summary>
	public interface IPartidaFabrica
	{
		/// <summary>vslot 0x230 = FUN_00455c98 sobre un objeto de <paramref name="dueno"/>: variable 10 = <paramref name="pasos"/>; variable 9 = lo mismo, 0 en el editor y la
		/// mitad (solo la palabra baja) si la opción de partida 0x4c835b &amp; 1 está puesta, el objeto es del jugador local y la partida es de un jugador.</summary>
		void FijarPasos(Trabajos t, int dueno, int pasos)
		{
			t.Fijar(10, pasos);
			t.Fijar(9, pasos);
		}

		bool Verificar(int dueno, Recurso r, int cantidad);   // vslot 0x120 = FUN_00454909
		void Cobrar(int dueno, Recurso r, int cantidad);       // vslot 0x128 = FUN_00454964
		void Abonar(int dueno, Recurso r, int cantidad);       // vslot 0x124 = FUN_00454987
		void MarcarRegistro504(int dueno, uint bits);
		bool EnGuerra(int a, int b);
		void MarcarAgresion(int agresor, int victima);         // matriz [agresor][víctima] |= 4
		object Objeto(uint id);
		bool Enlace(object o, int rol, out object destino);
		int DuenoDe(object o);
		/// <summary>null = partida sin mapa (un edificio solo): no crea unidades y la entrega queda en la frontera.</summary>
		Mundo Mundo { get; }
		/// <summary>FUN_0041adfe: crea la unidad de tierra (fábrica FUN_00417936 + 0x268, id 0xc8, nombre 0xcc, XP 0xd4, registro 0x4c8504 |= 0x20)
		/// en la celda, y la da de alta en la lista de tierra.</summary>
		Unidad CrearUnidad(int tipo, int dueno, int duenoOriginal, int celda, int rumbo);
		/// <summary>Pasa la unidad de la lista de tierra a la de ADENTRO (DAT_004c8e48).</summary>
		void MeterAdentro(Unidad u);
		/// <summary>Bit <paramref name="tecnologia"/> de lo investigado por el dueño (DAT_004d4178 + dueño·16).</summary>
		bool Investigado(int dueno, int tecnologia);
		/// <summary>FUN_00419028: la primera unidad de la lista de adentro enlazada (rol 7) a ese edificio; null si no hay.</summary>
		Unidad AdentroDe(Edificio e);
		/// <summary>FUN_0042dc77: la unidad sale de la lista de adentro a la de tierra (repone combustible cobrándolo) y empieza a salir hacia
		/// <paramref name="destino"/> con <paramref name="rumbo"/>.</summary>
		void Sacar(Unidad u, Edificio e, int destino, int rumbo);
		/// <summary>Arranque de la rotonda (vslot 0x304 = FUN_0041665e); falso = sin portar (el edificio queda en la frontera 0x304).</summary>
		bool ArrancarRotonda(Edificio e) => false;
		/// <summary>Entrega de la rotonda (vslot 0x2e4 = FUN_0041688d); falso = sin portar (frontera 0x2e4).</summary>
		bool EntregarEnRotonda(Edificio e) => false;
		/// <summary>Entrega del búnker (vslot 0x2e4 = FUN_004164ec); falso = sin portar (frontera 0x2e4).</summary>
		bool EntregarEnBunker(Edificio e) => false;
		/// <summary>Vslot 0x198 del objeto: rearma su recuadro (el panel del jugador local si es el enfocado); lo hace la presentación.</summary>
		void Rearmar(object o) { }
	}

	/// <summary>Lo que el arranque del búnker (FUN_0041665e) pide de la partida.</summary>
	public interface IPartidaBunker
	{
		/// <summary>FUN_00455e57 + vslot 0x24: ¿el ocupante de la celda es una unidad (el arma montada)?</summary>
		bool UnidadEn(int x, int y);
		/// <summary>vslot 0xe8 = FUN_004547b5: registro +1 del dueño.</summary>
		bool EsCpu(int dueno);
		/// <summary>FUN_00416602 (vslot 0x258 del búnker): la variante de la entrada del plan de construcción del dueño (DAT_004c83cc) con
		/// ese tipo de edificio y esa celda; 0xff si no hay.</summary>
		int PlanDefensa(int dueno, int tipo, int celda);
		/// <summary>vslot 0x118(n): lo que tiene el dueño (0 finanzas, 1 metal, 2 combustible).</summary>
		uint Stock(int dueno, Recurso r);
	}

	/// <summary>Producción de los edificios con vslot 0x1a8 = FUN_0040c178 (despacho por el trabajo de la cima) en el recuento.</summary>
	public static class Fabrica
	{
		public const int Arrancar = 0, Producir = 0x21, CerrarEntrega = 0x23, AbrirPuerta = 0x24, CerrarPuerta = 0x25, IniRepai = 0x40, Repair = 0x42;
		// fronteras: sin la unidad de adentro (astillero, aeródromo y demás sin portar) el edificio queda en la que la necesitaba
		public const int FronteraEntrega = 0x2e4, FronteraSalida = 0x2e8, FronteraLiberar = 0x2fc, FronteraIniRepai = 0x300, FronteraArranque = 0x304;

		/// <summary>¿Entrega el Motor este encargo? Las clases con el tick de tierra portado (<see cref="Unidad.TickDeTierra"/>); lo demás queda en
		/// la frontera 0x2e4.</summary>
		public static bool Entregable(Edificio e) => DeTierra(e.Encargo);

		/// <summary>Las clases que entrega y saca el Motor: las de <see cref="Unidad.TickDeTierra"/>, el Truck (1, como camión), el submarino (21), el
		/// transporte (25), el portaaviones (26), el aerodeslizador (28) y los posados que entrega el aeródromo (29–38).</summary>
		public static bool DeTierra(int tipo) => Unidad.TickDeTierra(tipo) || tipo is 1 or 21 or 25 or 26 or 28 or (>= 29 and <= 38);

		/// <summary>¿Corre este despacho? Fábrica, fundición, astillero, aeródromo, refinería, búnker (arranque FUN_0041665e; su entrega
		/// FUN_004164ec crea la defensa 39–41 en su celda), rotonda (arranque y entrega propios, en la partida), centro tecnológico y HQ
		/// (investigación: 0x304 y 0x2ec propios, <see cref="Investigacion"/>).</summary>
		public static bool Corre(int tipo) => tipo is 1 or 2 or 3 or 4 or 5 or 6 or 8 or 9 or 10;

		// unidades por las que el paso marca el bit 0x4000 del registro 0x4c8504 del dueño (conjunto 0x4c8cb8, FUN_0041b3d6)
		public static bool Marcada(int tipo) => ((tipo >= 6 && tipo < 0xf) || (tipo >= 0x15 && tipo < 0x37)) && tipo != 0x28 && tipo != 0x1d && tipo != 0x2d;

		/// <summary>FUN_0040c178: despacha la cima y, con enlace 8 (mina), el robo de mina (FUN_00412f9b con los roles 5 y 0x17).</summary>
		public static void Tick(Edificio e, IPartidaFabrica p)
		{
			if (e.Frontera != 0)
				return;
			switch (e.Trabajos.Actual)
			{
				case Arrancar when e.Tipo == 10 && p is IPartidaInvestigacion pi:   // FUN_0046207b
					Investigacion.Arrancar(e, p, pi);
					break;
				case Producir when e.Tipo == 10 && p is IPartidaInvestigacion pi:   // FUN_00461eba
					Investigacion.Paso(e, p, pi);
					break;
				case Arrancar when e.Tipo == 6 && p is IPartidaBunker pb:   // FUN_0041665e
					ArrancarBunker(e, pb, p);
					break;
				case Arrancar:
					if (e.Tipo is 1 or 3 or 4 or 9)   // FUN_0040b42b (FUN_0040c781 en el astillero); fundición y refinería: FUN_00419887 (nada)
						ArrancarEncargo(e, p);
					else if (e.Tipo == 8 && !p.ArrancarRotonda(e))   // FUN_0041665e (el búnker lo arranca ArrancarBunker, arriba)
						e.Frontera = FronteraArranque;
					break;
				case Producir:
					if (Paso(e, p) && e.Tipo == 3)
						Grua(e);
					break;
				case CerrarEntrega:
					CerrarEntregaTick(e, p);
					break;
				case AbrirPuerta:
					AbrirPuertaTick(e);
					break;
				case CerrarPuerta:
					CerrarPuertaTick(e, p);
					break;
				case IniRepai:
					IniciarReparacion(e);
					break;
				case Repair:
					Liberar(e, p);
					break;
			}

			if (e.Trabajos.Enlace<object>(8) is { } mina)
			{
				RoboDeMina(mina, 5, e.Dueno, p);
				RoboDeMina(mina, 0x17, e.Dueno, p);
			}
		}

		// FUN_00412f9b: el objeto del rol de la mina, si no está en guerra con el dueño del edificio y su enlace 3 es esa mina, agrede
		static void RoboDeMina(object mina, int rol, int dueno, IPartidaFabrica p)
		{
			if (!p.Enlace(mina, rol, out var x) || x == null || p.EnGuerra(dueno, p.DuenoDe(x)))
				return;
			if (p.Enlace(x, 3, out var m) && ReferenceEquals(m, mina))
				p.MarcarAgresion(p.DuenoDe(x), dueno);
		}

		/// <summary>FUN_0041665e (vslot 0x304 del búnker): +0x33 &amp;= ~0x40; con un arma montada en su celda (el ocupante es una unidad) nada.
		/// Si es de la CPU, el encargo es el del plan de construcción (0x258) y, si no puede pagarlo (FUN_0040ae3a), 0xff. Con encargo: 0xc =
		/// él, 10 y 9 = sus pasos (0x230), 0x10/0xf/0x11 = 0, empuja 0x21 y +0x33 |= 0x10 y 0x198 (el panel).</summary>
		static void ArrancarBunker(Edificio e, IPartidaBunker p, IPartidaFabrica pf)
		{
			e.Banderas33 &= 0xbf;
			if (p.UnidadEn(e.X, e.Y))
				return;
			if (p.EsCpu(e.Dueno))
			{
				e.Encargo = (byte)p.PlanDefensa(e.DuenoOriginal, e.Tipo, e.X | e.Y << 8);
				if (!PuedePagar(e, p))
				{
					e.Encargo = 0xff;
					return;
				}
			}

			if (e.Encargo == 0xff)
				return;
			var t = e.Trabajos;
			t.Fijar(0xc, (byte)e.Encargo);
			var pasos = Datos.Unidades.Pasos[e.Encargo];
			FijarPasos(p, t, e.Dueno, pasos);   // 0x230 = FUN_00455c98
			t.Fijar(0x10, 0);
			t.Fijar(0xf, 0);
			t.Fijar(0x11, 0);
			t.Empujar(Producir);
			e.Banderas33 |= 0x10;
			pf.Rearmar(e);
		}

		internal static void FijarPasos(object p, Trabajos t, int dueno, int pasos)
		{
			if (p is IPartidaFabrica pf)
				pf.FijarPasos(t, dueno, pasos);
			else
			{
				t.Fijar(10, pasos);
				t.Fijar(9, pasos);
			}
		}

		/// <summary>FUN_0040ae3a: encargo válido, su tecnología investigada por el dueño (0x138 = FUN_00454a97) y MÁS de cada costo en metal,
		/// combustible y finanzas.</summary>
		static bool PuedePagar(Edificio e, IPartidaBunker p)
		{
			var u = e.Encargo;
			if (u == 0xff || u >= Datos.Requisito.Tecnologia.Length)
				return false;
			var req = Datos.Requisito.Tecnologia[u];
			if (req != 0xff && p is IPartidaFabrica pf && !pf.Investigado(e.Dueno, req))
				return false;
			return Datos.Unidades.CostoMetal[u] < p.Stock(e.Dueno, Recurso.Metal) && Datos.Unidades.CostoCombustible[u] < p.Stock(e.Dueno, Recurso.Combustible)
				&& Datos.Unidades.CostoFinanzas[u] < p.Stock(e.Dueno, Recurso.Finanzas);
		}

		/// <summary>FUN_0040b42b (vslot 0x304): arrancar el encargo; con +0x33 &amp; 4 arranca una reparación.</summary>
		static void ArrancarEncargo(Edificio e, IPartidaFabrica p)
		{
			e.Banderas33 &= 0xbf;
			var t = e.Trabajos;
			if ((e.Banderas33 & 4) == 0)
			{
				if (e.Encargo == 0xff)
					return;
				t.Fijar(0xc, (byte)e.Encargo);
				var pasos = Datos.Unidades.Pasos[e.Encargo];
				FijarPasos(p, t, e.Dueno, pasos);   // vslot 0x230 = FUN_00455c98
				t.Fijar(0x10, 0);
				t.Fijar(0xf, 0);
				t.Fijar(0x11, 0);
				foreach (var j in new[] { CerrarPuerta, CerrarEntrega, AbrirPuerta, Producir })
					t.Empujar(j);
				e.Banderas33 |= 0x10;
			}
			else
			{
				t.Fijar(0xc, (byte)e.Encargo);
				e.Encargo = 0xff;
				foreach (var j in new[] { CerrarPuerta, CerrarEntrega, AbrirPuerta, Repair, CerrarPuerta, IniRepai, AbrirPuerta })
					t.Empujar(j);
			}

			p.Rearmar(e);
		}

		/// <summary>FUN_0040aead (vslot 0x2ec): un paso de producción. Con el encargo vigente (+0x48 = variable 0xc) cobra 1/T de cada costo
		/// (con la variable 9 = T, solo el remanente), verificando metal → finanzas → combustible (sin alcance: +0x33 |= 0x40 y espera), lo suma a
		/// lo pagado (0x10 metal, 0xf finanzas, 0x11 combustible) y cuenta la variable 9; en 0 saca el trabajo y entrega (vslot 0x2e4). Sin
		/// encargo vigente reembolsa lo pagado y aborta. Devuelve si contó un paso.</summary>
		static bool Paso(Edificio e, IPartidaFabrica p)
		{
			var t = e.Trabajos;
			int pf0 = t.Leer(0xf), pc0 = t.Leer(0x11), pm0 = t.Leer(0x10);
			if (e.Encargo != 0xff && e.Encargo == (ushort)t.Leer(0xc))
			{
				var u = e.Encargo;
				if (Marcada(u))
					p.MarcarRegistro504(e.Dueno, 0x4000);
				int pasos = Datos.Unidades.Pasos[u], cf = Datos.Unidades.CostoFinanzas[u], cc = Datos.Unidades.CostoCombustible[u],
					cm = Datos.Unidades.CostoMetal[u];
				var v9 = (ushort)t.Leer(9);
				int pf = cf / pasos, pc = cc / pasos, pm = cm / pasos;
				if (v9 == pasos)
				{
					pf = cf - pf * pasos;
					pc = cc - pc * pasos;
					pm = cm - pm * pasos;
				}

				if ((short)pf != 0 || (short)pc != 0 || (short)pm != 0)
				{
					if (!p.Verificar(e.Dueno, Recurso.Metal, pm) || !p.Verificar(e.Dueno, Recurso.Finanzas, pf) ||
						!p.Verificar(e.Dueno, Recurso.Combustible, pc))
					{
						e.Banderas33 |= 0x40;
						return false;
					}

					e.Banderas33 &= 0xbf;
					p.Cobrar(e.Dueno, Recurso.Metal, pm);
					p.Cobrar(e.Dueno, Recurso.Finanzas, pf);
					p.Cobrar(e.Dueno, Recurso.Combustible, pc);
					t.Fijar(0x10, (short)(pm + pm0));
					t.Fijar(0xf, (short)(pf + pf0));
					t.Fijar(0x11, (short)(pc + pc0));
				}

				if (v9 != 0)
				{
					t.Fijar(9, (short)(v9 - 1));
					return true;
				}

				t.Sacar();
				if (e.Tipo == 8)
				{
					if (!p.EntregarEnRotonda(e))   // 0x2e4 = FUN_0041688d
						e.Frontera = FronteraEntrega;
				}
				else if (e.Tipo == 6)
				{
					if (!p.EntregarEnBunker(e))   // 0x2e4 = FUN_004164ec
						e.Frontera = FronteraEntrega;
				}
				else if (Entregable(e))
					Entrega(e, p);
				else
					e.Frontera = FronteraEntrega;
				return false;
			}

			p.Abonar(e.Dueno, Recurso.Finanzas, pf0);
			p.Abonar(e.Dueno, Recurso.Combustible, pc0);
			p.Abonar(e.Dueno, Recurso.Metal, pm0);
			e.Banderas33 &= 0xef;
			t.Reiniciar((e.Banderas & 0x800) != 0);   // vslot 0x1ac = FUN_00455d68
			return false;
		}

		/// <summary>FUN_0040b0e8 (vslot 0x2e4): sin encargo no hace nada; si no, crea la unidad del encargo en la celda de la vslot 0xc0 con el
		/// rumbo de la 0x274, descuenta la cantidad (en 1 borra la variable 0xc), la enlaza al edificio (rol 7) y la mete adentro
		/// (FUN_0042da50); si la unidad pide servicio (vslot 0x90) empuja la reparación 0x42 (sin el modo editor DAT_004d6678 &amp; 8).</summary>
		static void Entrega(Edificio e, IPartidaFabrica p)
		{
			if (e.Encargo == 0xff)
				return;
			if (p.Mundo == null)
			{
				e.Frontera = FronteraEntrega;
				return;
			}

			var u = p.CrearUnidad(e.Encargo, e.Dueno, e.DuenoOriginal, e.Salida(p.Mundo), e.RumboSalida);
			if (e.Cantidad <= 1)
				e.Trabajos.Borrar(0xc);
			else
				e.Cantidad--;
			p.Rearmar(e);
			u.Trabajos.Enlazar(7, e);
			Entrar(u, e, p);
			if (PideServicio(u, p))
				e.Trabajos.Empujar(Repair);
		}

		/// <summary>FUN_0040b210 (vslot 0x2f8): borra la variable 10 y saca la unidad (0x2e8); el encargo vuelve a ser la variable 0xc (0xff si no
		/// hay), +0x30 &amp;= 0xedffbffd y saca el trabajo.</summary>
		static void CerrarEntregaTick(Edificio e, IPartidaFabrica p)
		{
			e.Trabajos.Borrar(10);
			if (!Salida(e, p))
				return;
			e.Encargo = e.Trabajos.TryLeer(0xc, out var v) ? (byte)v : 0xff;
			e.Banderas &= 0xedffbffd;
			e.Trabajos.Sacar();
			p.Rearmar(e);
		}

		/// <summary>FUN_0040b19e (vslot 0x2e8): la unidad de adentro enlazada al edificio toma el enlace 4 = edificio y sale (FUN_0042dc77) hacia la
		/// celda de la vslot 0xc4 con el rumbo de la 0x274. Sin esa unidad, o si su clase no tiene el tick de tierra portado, queda en la
		/// frontera. Al salir avisa "disponible" (tabla +0x3a, FUN_00442f90).</summary>
		static bool Salida(Edificio e, IPartidaFabrica p)
		{
			if (p.Mundo == null || p.AdentroDe(e) is not { } u || !DeTierra(u.Tipo))
			{
				e.Frontera = FronteraSalida;
				return false;
			}

			u.Trabajos.Enlazar(4, e);
			p.Sacar(u, e, e.PuntoSalida(p.Mundo), e.RumboSalida);
			(p as IPartidaAvisos)?.AvisarCerca(Datos.Unidades.AvisoDisponible[u.Tipo], e.Dueno, 5, e.X | e.Y << 8);   // "disponible", FUN_00442f90
			return true;
		}

		/// <summary>FUN_0040b33c (vslot 0x2fc): la unidad de adentro enlazada al edificio, si ya no está en reparación (+0x30 &amp; 2) o el edificio
		/// no tiene encargo, vacía sus variables (0x1f0), +0x30 &amp;= 0xbffd y el edificio saca el trabajo. Sin esa unidad queda en la frontera.</summary>
		static void Liberar(Edificio e, IPartidaFabrica p)
		{
			if (p.AdentroDe(e) is not { } u)
			{
				e.Frontera = FronteraLiberar;
				return;
			}

			if (((int)u.Movil.Banderas & 2) == 0 || e.Encargo == 0xff)
			{
				u.Trabajos.BorrarVariables();
				u.Movil.Banderas &= ~(Movil.Estado)0x4002;
				e.Trabajos.Sacar();
			}
		}

		/// <summary>FUN_0040b3c2 (vslot 0x300): +0x30 &amp;= 0xf3ffffff; con 0x2000000 saca el trabajo; si no, con el contador de las palabras en 0
		/// (0xf4(0xf) de la +0x22): sin 0x4000000 el encargo vuelve a ser la variable 0xc (0 si falta), reinicia (0x1ac) y empuja 0x25; con
		/// 0x4000000, +0x33 |= 8.</summary>
		static void IniciarReparacion(Edificio e)
		{
			var v = e.Banderas;
			e.Banderas &= 0xf3ffffff;
			if ((v & 0x2000000) != 0)
			{
				e.Trabajos.Sacar();
				return;
			}

			if ((e.Palabra22 & 0xf) != 0)
				return;
			if ((v & 0x4000000) == 0)
			{
				e.Encargo = (byte)e.Trabajos.Leer(0xc);
				e.Trabajos.Reiniciar((e.Banderas & 0x800) != 0);
				e.Trabajos.Empujar(CerrarPuerta);
			}
			else
				e.Banderas33 |= 8;
		}

		/// <summary>vslot 0x90: ¿pide la mejora de su clase? (<see cref="Unidad.Mejora"/>).</summary>
		static bool PideServicio(Unidad u, IPartidaFabrica p) =>
			Unidad.Mejora(u.Tipo) is >= 0 and var t && ((int)u.Movil.Banderas & 0x8000) == 0 && p.Investigado(u.Dueno, t);

		/// <summary>FUN_0042da50 con +0x4e = 0, la unidad recién creada junto al edificio de su enlace 7: el edificio sube su contador (0x100) y
		/// quita la bandera 0x20 de sus palabras (0xfc); +0x33 |= 2; la unidad +0x30 &amp;= 0xffacbafe, 0x180 (+0x31 &amp;= ~8, borra la
		/// variable 0xe), pasa a la lista de adentro con +0x30 |= 0x82, recorta la vida a la máxima y fija 0x230 = (máx − vida)/2 en las
		/// variables 10 y 9; luego FUN_0040b372: edificio +0x30 |= 2, encargo = tipo de la unidad y sus variables 10 y 9 = la 10 de la
		/// unidad.</summary>
		internal static void Entrar(Unidad u, Edificio e, IPartidaFabrica p)
		{
			var w = new Logica.Unidades.EstadoObjeto { Actual = e.Palabra20, Anterior = e.Palabra22 };
			w.Subir();
			w.Quitar(0x20);
			(e.Palabra20, e.Palabra22) = (w.Actual, w.Anterior);
			e.Banderas33 |= 2;
			var m = u.Movil;
			m.Banderas = (Movil.Estado)((int)m.Banderas & unchecked((int)0xffacbafe) & ~0x800);
			u.Trabajos.Borrar(0xe);
			p.MeterAdentro(u);
			m.Banderas |= (Movil.Estado)0x82;
			if (u.Vida > u.VidaMax)
				u.Vida = u.VidaMax;
			var falta = (u.VidaMax - u.Vida) / 2;
			FijarPasos(p, u.Trabajos, u.Dueno, falta);   // 0x230 = FUN_00455c98
			e.Banderas = e.Banderas | 2;
			e.Encargo = u.Tipo;
			e.Trabajos.Fijar(10, u.Trabajos.Leer(10));
			e.Trabajos.Fijar(9, u.Trabajos.Leer(10));
			p.Rearmar(e);
		}

		// FUN_0040d7cc (astillero): tras un paso contado, con la variable 9 % 5 == 4 anima una vez la grúa (parte 5, o 6)
		static void Grua(Edificio e)
		{
			if ((ushort)e.Trabajos.Leer(9) % 5 != 4)
				return;
			(Parte(e, 5) ?? Parte(e, 6))?.Armar(1, 0);
		}

		static Efectos.Efecto Parte(Edificio e, int tipo) => e.Partes.Find(x => x.Tipo == tipo);   // vslot 0x224 = FUN_00455c33

		static int ParteDelTipo(Edificio e) => Logica.Edificios.ParteAnimada.PartePorTipo[e.Tipo];   // byte +1 de la tabla 0x4b7cd4

		/// <summary>FUN_0040b26d (vslot 0x2f0): si su parte (la puerta) aún se anima, espera; si no, la anima una vez; +0x33 |= 0x20 y saca.</summary>
		static void AbrirPuertaTick(Edificio e)
		{
			var tp = ParteDelTipo(e);
			if (tp != 0x93 && Parte(e, tp) is { } parte)
			{
				if ((parte.Banderas & Efectos.Efecto.Animando) != 0)
					return;
				parte.Armar(1, 0);
			}

			e.Banderas33 |= 0x20;
			e.Trabajos.Sacar();
		}

		/// <summary>FUN_0040b2c2 (vslot 0x2f4): sin +0x22 &amp; 0x40 anima su parte una vez en reversa, +0x33 &amp;= ~0x20, sin encargo borra
		/// las variables, y saca el trabajo.</summary>
		static void CerrarPuertaTick(Edificio e, IPartidaFabrica p)
		{
			if ((e.Palabra22 & 0x40) != 0)
				return;
			var tp = ParteDelTipo(e);
			if (tp != 0x93 && Parte(e, tp) is { } parte)
				parte.Armar(1, 2);
			e.Banderas33 &= 0xdf;
			if (e.Encargo == 0xff)
			{
				e.Trabajos.BorrarVariables();
				p.Rearmar(e);
			}

			e.Trabajos.Sacar();
		}
	}
}
