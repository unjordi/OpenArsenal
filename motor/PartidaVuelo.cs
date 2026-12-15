using System.Linq;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	// AVIONES EN VUELO que corren en el Motor (Unidades/Avion.cs): los del archivo se activan uno a uno (el resto sigue Quieto).
	public sealed partial class Partida
	{
		/// <summary>El avión en vuelo del archivo con ese id pasa a correr (Avion) en su lugar de la lista de vuelo.</summary>
		public Avion ActivarAvion(uint id)
		{
			var i = Vuelo.FindIndex(o => o is Quieto q && q.Id == id);
			if (i < 0 || !archivoQuietos.TryGetValue(id, out var a))
				return null;
			var av = new Avion(this, a);
			av.Trabajos.ImportarDelArchivo(a.Trabajos.Select(t => (int)t), a.Variables.Select(v => ((int)v.Clave, (int)v.Valor)),
				a.Enlaces.Select(e => ((int)e.Rol, PorId(e.Id))));
			var viejo = Vuelo[i];
			Vuelo[i] = av;
			Objetos[id] = av;
			foreach (var t in TrabajosDeTodos())
				t.Sustituir(viejo, av);   // los enlaces de los demás a él pasan al Avion (el exe tiene un solo objeto)
			return av;
		}

		/// <summary>El avión del archivo que CAE (derribado por su golpe: +0x30 &amp; 0x40000000) pasa a correr como Avion en su lugar de la
		/// lista de vuelo, con el estado de su cuerpo (vida, XP, +0x30, posición, rumbo, +0x4e, +0x4f, +0x52, +0x54, sprite, +0x5c…+0x73 y
		/// +0x6f, pila, variables y enlaces); los enlaces de los demás a él pasan al Avion. Su tick de vuelo (0x380 = FUN_004061ae) y su
		/// despacho (0x1a8 = FUN_004079fc) son los del Avion. Sin registro del archivo, null.</summary>
		Avion CorrerCayendo(Quieto q, Unidad c)
		{
			var i = Vuelo.IndexOf(q);
			if (i < 0 || !archivoQuietos.TryGetValue(q.Id, out var a))
				return null;
			var m = c.Movil;
			var av = new Avion(this, a)
			{
				Vida = c.Vida, Banderas = (uint)q.BanderasObjeto, Px = (short)q.Px, Py = (short)q.Py, Celda = m.Celda, Rumbo = (byte)m.Rumbo,
				Giro = (byte)m.EsperaGiro, B4f = (byte)c.CuentaBarrido, Espera54 = (ushort)c.Recarga, Combustible = (ushort)m.Combustible,
				Sprite = c.Sprite, Palabras = m.Palabras, DeCaida = true,
			};
			av.Xp.Restaurar(c.Xp.NivelDef, c.Xp.XpDef, c.Xp.NivelOf, c.Xp.XpOf);
			var v = c.Vuelo;
			ushort W(int k) => (ushort)(v[k] | v[k + 1] << 8);
			(av.Dx, av.Dy) = (W(0), W(2));
			(av.P60, av.P62, av.Centro64, av.Centro66, av.Punto68, av.Punto6a) = ((short)W(4), (short)W(6), (short)W(8), (short)W(10), (short)W(12), (short)W(14));
			(av.Etapa, av.RumboMeta, av.B6e, av.Carga, av.Modo, av.Altura72, av.Altura73) = (v[16], v[17], v[18], v[20], v[21], v[22], v[23]);
			av.Velocidad = (byte)q.Velocidad;
			av.Trabajos.Importar(c.Trabajos.Pila(), c.Trabajos.Variables(), c.Trabajos.Enlaces());
			foreach (var t in TrabajosDeTodos())
			{
				t.Sustituir(q, av);
				t.Sustituir(c, av);
			}

			cuerpos.Remove(q);
			deCuerpo.Remove(c);
			Vuelo[i] = av;
			Objetos[q.Id] = av;
			return av;
		}

		/// <summary>GOLPE a un avión en vuelo que corre (0x178 = FUN_00419724, el genérico, con las vslots de 45–53 medidas iguales a las de
		/// tierra): sin vida, nada; daño efectivo por blindaje y nivel defensivo; si no lo mata resta y suma XP defensiva, si lo mata queda en 0 y
		/// muere (0x244 = FUN_00407b4d: Avion.Morir); con atacante en guerra, XP ofensiva del atacante = su fuerza × daño / 100, el agresor al
		/// enlace (0x174 = FUN_00454dda) y el aviso de ataque (0x348 = FUN_0041963c); al matarlo el atacante puntúa (FUN_004628d2). La voz es
		/// presentación.</summary>
		void GolpeAvion(Avion av, int danio, IAtacante atacante)
		{
			if (av.Vida == 0)
				return;
			av.Xp.Mejorada = (av.Banderas & 0x8000) != 0;
			var ef = av.Xp.DanioEfectivo(danio);
			if (ef <= 0)
				return;
			var vida = (ushort)av.Vida;
			if (ef < vida)
			{
				av.Vida = (ushort)(vida - ef);
				av.Xp.SumarDef(ef);
			}
			else
			{
				if (atacante != null)   // FUN_004628d2(atacante, 5, tipo, +0x10, dueño)
					Puntuar(atacante.Dueno, 5, av.Tipo, Palabra(av.Px, av.Py), av.Dueno);
				av.Vida = 0;
				av.Morir();
			}

			if (atacante == null || !EnGuerra(av.Dueno, atacante.Dueno))
				return;
			atacante.Xp.Mejorada = (atacante.Banderas30 & 0x8000) != 0;
			atacante.Xp.SumarOf(av.Xp.Fuerza * ef / 100);
			var rol = Unidad.RolAgresor(atacante.Tipo);   // FUN_00454dda: si ya había uno, solo si el nuevo está más cerca
			var c = av.Celda;
			var anotar = true;
			if (av.Trabajos.Enlace<object>(rol) is { } actual)
			{
				int ca = actual is IAtacante ia ? ia.CeldaAtacante : CeldaDe(actual), cn = atacante.CeldaAtacante;
				anotar = (byte)Mundo.Distancia(c & 0xff, c >> 8, ca & 0xff, ca >> 8) > (byte)Mundo.Distancia(c & 0xff, c >> 8, cn & 0xff, cn >> 8);
			}

			if (anotar)
				av.Trabajos.Enlazar(rol, atacante);
			ReporteAtaque(av.Tipo, av.Dueno, av.Celda, atacante);
		}

		// ── BASE UNIDAD (portaaviones) de un avión: su objeto es el Movil de la unidad que corre o el Quieto del archivo (con su cuerpo) ──

		/// <summary>+0x30 de la base (el Quieto del archivo lo lleva él; la unidad que corre, su Movil).</summary>
		internal int BanderasBase(object b) => b is Quieto q ? q.BanderasObjeto : CuerpoODe(b) is { } u ? (int)u.Movil.Banderas : 0;

		internal void FijarBanderasBase(object b, int v)
		{
			if (b is Quieto q)
				q.BanderasObjeto = v;
			else if (CuerpoODe(b) is { } u)
				u.Movil.Banderas = (Movil.Estado)v;
		}

		/// <summary>Palabras +0x20/+0x22 de la base: un edificio o la unidad (su Movil; la del archivo, en su cuerpo).</summary>
		internal Logica.Unidades.EstadoObjeto PalabrasBase(object b) => b is Edificio e ? new Logica.Unidades.EstadoObjeto { Actual = e.Palabra20, Anterior = e.Palabra22 }
			: CuerpoODe(b) is { } u ? u.Movil.Palabras : default;

		internal void FijarPalabrasBase(object b, Logica.Unidades.EstadoObjeto w)
		{
			if (b is Edificio e)
				(e.Palabra20, e.Palabra22) = (w.Actual, w.Anterior);
			else if (CuerpoODe(b) is { } u)
				u.Movil.Palabras = w;
		}

		/// <summary>vslot 0x100 = FUN_00454822 (sube el contador de las palabras) / 0x104 = FUN_0045484c (lo baja).</summary>
		internal void ContadorBase(object b, bool subir)
		{
			var w = PalabrasBase(b);
			if (subir)
				w.Subir();
			else
				w.Bajar();
			FijarPalabrasBase(b, w);
		}

		/// <summary>+0x5c/+0x5d de la base unidad (la celda siguiente de su movimiento): la del Movil o la del Quieto del archivo.</summary>
		internal int SiguienteDe(object b) => b switch { Quieto q => q.Siguiente, Movil m => m.Siguiente, _ => CuerpoODe(b) is { } u ? u.Movil.Siguiente : CeldaDe(b) };

		bool MismaBase(object a, object b) => ReferenceEquals(a, b) || (a != null && b != null && CuerpoODe(a) is { } ua && ReferenceEquals(ua, CuerpoODe(b)));

		/// <summary>Para el diferencial (fila "base"): id, +0x30, +0x20, +0x22 de la base unidad y los ids de adentro con enlace 7 = ella.</summary>
		public string EstadoBaseUnidad(object b)
		{
			var w = PalabrasBase(b);
			var ids = Adentro.Where(x => x.Trabajos.Enlace<object>(7) is { } e && MismaBase(e, b)).Select(x => x.Id);
			return $"{IdDe(b)} {(uint)BanderasBase(b)} {w.Actual} {w.Anterior} {string.Join("/", ids)}";
		}

		/// <summary>vslot 0x108 = FUN_004190b4: los de la lista de adentro con enlace 7 = la base (FUN_00419028 / FUN_00419040: sin enlace 7 queda
		/// el leído antes, que arranca en ecx = la base: el primero sin él cuenta) más el contador de su palabra ANTERIOR (0xf4(0xf)).</summary>
		/// <summary>vslot 0x2b0 del portaaviones (el «%i» de FUN_004669bb): los aviones a bordo, en un byte.</summary>
		public int AvionesABordo(Unidad portaaviones) => (byte)ABordo(portaaviones);

		internal int ABordo(object b)
		{
			object e7 = b;
			var n = 0;
			foreach (var x in Adentro)
			{
				if (x.Trabajos.Enlace<object>(7) is { } e)
					e7 = e;
				if (MismaBase(e7, b))
					n++;
			}

			return (byte)n + (PalabrasBase(b).Anterior & 0xf);
		}

		/// <summary>FUN_004076ad, rama de la base unidad (portaaviones), tras el modo de aterrizaje: TskAbort (FUN_00455d68), la selección
		/// (FUN_00473824: SalenDeLaSeleccion), 0x2ac = FUN_00419100(base, 8): enlace 7 = la base; con su +0x31 &amp; 8 la base +0x31 |= 8 y su variable
		/// 0xe = 0x3c (0x17c = FUN_00454e5d); +0x30 = (&amp; 0xffacbbfe) | 0x80; suelta los enlaces 5 y 0; entra SEGUNDO a la lista de adentro
		/// (FUN_004438e5) como su registro (Unidad); la base +0x30 &amp;= ~0x40 y baja su contador (0x104); si a bordo (enlace 7 = la base, el primero
		/// sin enlace 7 cuenta como ella) hay 8 o más, +0x30 |= 0x20; 0x198 de la base (su panel de pasajeros); a la cola de bajas sin la
		/// bandera 4. Luego la base 0xf8(0x20); con vida bajo la máxima, +0x30 |= 2 y 0x230 = (máx − vida)/2 en las variables 10 y 9; efecto 3
		/// (4 el tipo 50) en su posición (FUN_00446558: 1 vez, capa 3, 0x40, su dueño).</summary>
		internal void EntrarEnPortaaviones(Avion a, object b)
		{
			Sale(a.Id, a);   // FUN_00473824
			a.Trabajos.Reiniciar((a.Banderas & 0x800) != 0);
			a.Trabajos.Enlazar(7, b);
			if ((a.Banderas & 0x800) != 0)
			{
				FijarBanderasBase(b, BanderasBase(b) | 0x800);
				CuerpoODe(b)?.Trabajos.Fijar(0xe, 0x3c);
			}

			a.Banderas = (a.Banderas & 0xffacbbfe) | 0x80;
			a.Trabajos.Desenlazar(5);
			a.Trabajos.Desenlazar(0);
			var u = RegistroDe(a);
			vueloAbordo[a.Id] = a;
			Adentro.Insert(System.Math.Min(1, Adentro.Count), u);
			FijarBanderasBase(b, BanderasBase(b) & ~0x40);
			ContadorBase(b, false);
			object e7 = b;
			var n = 0;
			foreach (var x in Adentro)
			{
				if (x.Trabajos.Enlace<object>(7) is { } e)
					e7 = e;
				if (MismaBase(e7, b))
					n++;
			}

			if ((short)n >= 8)
				FijarBanderasBase(b, BanderasBase(b) | 0x20);
			RearmarObjeto(b);   // 0x198
			a.EntroEn = u;
			if (!Cola.Contains(a))
				Cola.Add(a);
			var w = PalabrasBase(b);
			w.Poner(0x20);
			FijarPalabrasBase(b, w);
			var max = Datos.Unidades.VidaMax[a.Tipo];
			if ((ushort)u.Vida < max)
			{
				u.Movil.Banderas |= (Movil.Estado)2;
				var falta = (max - (ushort)u.Vida) / 2;
				FijarPasos(u.Trabajos, u.Dueno, falta);   // 0x230 = FUN_00455c98
			}

			Efectos.Efecto.Crear(EfectosGlobales, (byte)(a.Tipo == 50 ? 4 : 3), 1, a.Px, a.Py, 3, 0x40, (byte)a.Dueno, Mundo.Ancho * 24, Mundo.Alto * 24);
		}

		/// <summary>El registro (Unidad) del avión que queda a bordo: el mismo objeto del exe (id, tipo, vida, XP, +0x30, palabras, posición,
		/// rumbo, +0x4e, +0x4f, +0x52, +0x54, sprite, +0x5c…+0x73, pila, variables y enlaces), sin ocupar celda.</summary>
		Unidad RegistroDe(Avion a)
		{
			var m = new Movil(Mundo, Ocupacion, a.Tipo, a.Celda & 0xff, a.Celda >> 8, a.Rumbo, a.Combustible, ocupar: false)
			{
				Dueno = a.Dueno, Px = a.Px, Py = a.Py, Palabras = a.Palabras, EsperaGiro = a.Giro, Banderas = (Movil.Estado)a.Banderas,
				IdObjeto = a.Id,
			};
			var u = new Unidad(a.Tipo, m)
			{
				Id = a.Id, Dueno = a.Dueno, DuenoOriginal = a.DuenoOriginal, Vida = a.Vida, Sprite = a.Sprite, Nombre = a.Nombre,
				Recarga = (short)a.Espera54, CuentaBarrido = a.B4f,
			};
			u.Xp.Restaurar(a.NivelDef, a.XpDef, a.NivelOf, a.XpOf);
			var v = new byte[0x18];
			void W(int k, int x) => (v[k], v[k + 1]) = ((byte)x, (byte)(x >> 8));
			W(0, a.Dx); W(2, a.Dy); W(4, a.P60); W(6, a.P62); W(8, a.Centro64); W(10, a.Centro66); W(12, a.Punto68); W(14, a.Punto6a);
			(v[16], v[17], v[18], v[19], v[20], v[21], v[22], v[23]) = (a.Etapa, a.RumboMeta, a.B6e, a.Velocidad, a.Carga, a.Modo, a.Altura72, a.Altura73);
			u.Vuelo = v;
			u.Trabajos.Importar(a.Trabajos.Pila(), a.Trabajos.Variables(), a.Trabajos.Enlaces());
			Cablear(u);
			return u;
		}

		// ── LANZAMIENTO desde el portaaviones (tipo 26) ──────────────────────────────────────────────────────────────────────────────

		// los de la lista de adentro a bordo de u (FUN_00419028 / FUN_00419040: sin enlace 7 queda el leído antes)
		System.Collections.Generic.IEnumerable<Unidad> ABordoDe(Unidad u)
		{
			object e7 = null;
			foreach (var x in Adentro.ToArray())
			{
				if (x.Trabajos.Enlace<object>(7) is { } e)
					e7 = e;
				if (e7 != null && (ReferenceEquals(e7, u) || ReferenceEquals(e7, u.Movil)))
					yield return x;
			}
		}

		static Efectos.Efecto ParteDe(Unidad u, int tipo) => u.Partes.Find(e => e.Tipo == tipo);   // 0x224 = FUN_00455c33

		/// <summary>0x31c del portaaviones = FUN_004665f5. Con la palabra 0x20 y una parte 3 o 4, 0xf8(0x20). Con la espera +0x54 en 0: sin la
		/// palabra 0x40, con +0x30 &amp; 0x40 en 0, blanco (enlace 0x10 o 0; el del 0 si está en vuelo pasa al 0x10) y 1000 de combustible del
		/// campamento (0x11c), el primer avión a bordo sin +0x30 &amp; 2 (y, si es el 50, con blanco en el enlace 0): palabra 0x10; con la palabra
		/// 0x80, nada; si no, la parte 3 (4 el 50) en (0xd, 1) (0x220: 1 vez, capa 3, banderas 2), espera 0x1e y palabra 0x40. Sin aviones,
		/// +0x30 |= 0x40; sin lanzar, suelta los enlaces 0 y 0x10 y espera 0x7d. Con la palabra 0x40: si sigue la parte 3, la quita (0x228) y
		/// despega un 47 (0x498(0x2f)); si no, con la parte 4, un 50. Con la espera, la baja 1 y con la palabra 0x40 pone 0xc0.</summary>
		void LanzamientoPortaaviones(Unidad u)
		{
			var m = u.Movil;
			if (m.Palabras.Tiene(0x20) && (ParteDe(u, 3) != null || ParteDe(u, 4) != null))
				m.Palabras.Poner(0x20);
			if ((short)u.Recarga != 0)
			{
				u.Recarga = (short)(u.Recarga - 1);
				if (m.Palabras.Tiene(0x40))
					m.Palabras.Poner(0xc0);
				return;
			}

			if (m.Palabras.Tiene(0x40))
			{
				if (ParteDe(u, 3) != null)
				{
					u.Partes.RemoveAll(e => e.Tipo == 3);
					DespegueDePortaaviones(u, 0x2f);
				}
				else if (ParteDe(u, 4) != null)
				{
					u.Partes.RemoveAll(e => e.Tipo == 4);
					DespegueDePortaaviones(u, 0x32);
				}

				return;
			}

			var e10 = u.Trabajos.Enlace<object>(0x10);
			var e0 = u.Trabajos.Enlace<object>(0);
			if (((int)m.Banderas & 0x40) != 0 || (e10 == null && e0 == null) || FaltaCombustible(u.Dueno, 1000))
				return;
			if (e0 != null && EnVueloDe(e0))   // 0x38 del blanco
			{
				e10 ??= e0;
				e0 = null;
			}

			var hay = false;
			foreach (var x in ABordoDe(u))
			{
				hay = true;
				var parte = x.Tipo == 0x32 ? 4 : 3;
				if (((int)x.Movil.Banderas & 2) != 0 || (parte == 4 && e0 == null))
					continue;
				m.Palabras.Poner(0x10);
				if (m.Palabras.Tiene(0x80))
					return;
				Efectos.Efecto.Crear(u.Partes, (byte)parte, 1, 0xd, 1, 3, 2 | Efectos.Efecto.Relativo, (byte)u.Dueno, 0, 0);   // 0x220 = FUN_00455c07
				u.Recarga = 0x1e;
				m.Palabras.Poner(0x40);
				return;
			}

			if (!hay)
				m.Banderas |= (Movil.Estado)0x40;
			u.Trabajos.Desenlazar(0);
			u.Trabajos.Desenlazar(0x10);
			u.Recarga = 0x7d;
		}

		/// <summary>0x498 del portaaviones = FUN_004667e5(tipo): espera +0x54 = 0x14; el primer avión a bordo de ese tipo sin +0x30 &amp; 2 sale
		/// de adentro (FUN_00421e49), el portaaviones +0x30 &amp;= ~0x20 y su 0x198 (el panel); su enlace 3 = el blanco del enlace 0x10 (si no es
		/// bombardero, 0x74) o el del 0 (si no es el portaaviones); enlace 4 = el portaaviones; +0x30 &amp;= ~0x80; su celda la del portaaviones y
		/// su posición la de él + (0xd, 1), envuelta; 0x3bc = FUN_00408354(destino +0x5e del portaaviones, su trabajo actual): despega.</summary>
		void DespegueDePortaaviones(Unidad u, int tipo)
		{
			u.Recarga = 0x14;
			var r = ABordoDe(u).FirstOrDefault(x => x.Tipo == tipo && ((int)x.Movil.Banderas & 2) == 0);
			if (r == null)
				return;
			Adentro.Remove(r);
			Unidades.Remove(r);   // su registro deja de ser una unidad de tierra: corre el Avion
			u.Movil.Banderas &= ~(Movil.Estado)0x20;
			RearmarObjeto(u);   // 0x198
			var a = AvionDesdeRegistro(r);
			var blanco = u.Trabajos.Enlace<object>(0x10) is { } e10 && !(tipo is 50 or 51 or 52) ? e10
				: u.Trabajos.Enlace<object>(0) is { } e0 && !ReferenceEquals(e0, u) && !ReferenceEquals(e0, u.Movil) ? e0 : null;
			if (blanco != null)
				a.Trabajos.Enlazar(3, blanco);
			a.Trabajos.Enlazar(4, u.Movil);
			a.Banderas &= ~0x80u;
			a.Celda = u.Movil.Celda;
			a.Px = Efectos.Efecto.Envolver((short)(u.Movil.Px + 0xd), Mundo.Ancho * 24);
			a.Py = Efectos.Efecto.Envolver((short)(u.Movil.Py + 1), Mundo.Alto * 24);
			foreach (var t in TrabajosDeTodos())
			{
				t.Sustituir(r.Movil, a);
				t.Sustituir(r, a);
			}

			Objetos[a.Id] = a;
			a.Despegue(u.Movil.Destino, u.Trabajos.Actual);
		}

		// lo del avión en vuelo que su registro de adentro no lleva (+0x48, +0x4a/+0x4b, +0x4c, +0x4f… +0x50, +0x58, +0x74), por id
		readonly System.Collections.Generic.Dictionary<uint, Avion> vueloAbordo = new();

		/// <summary>El registro de adentro (Unidad) del avión a bordo vuelve a ser Avion: el mismo objeto del exe. Parte de lo que llevaba al
		/// entrar (o, si vino a bordo en el archivo, de su registro del archivo) y le pone el estado vivo del registro.</summary>
		Avion AvionDesdeRegistro(Unidad r)
		{
			var m = r.Movil;
			var a = vueloAbordo.Remove(r.Id, out var previo) ? Copia(previo) : archivoUnidades.TryGetValue(r.Id, out var arch) ? new Avion(this, arch) : new Avion(this, r.Tipo);
			(a.Id, a.Dueno, a.DuenoOriginal, a.Vida, a.Sprite, a.Nombre) = (r.Id, r.Dueno, r.DuenoOriginal, r.Vida, r.Sprite, r.Nombre);
			(a.Banderas, a.Palabras, a.Px, a.Py, a.Celda, a.Rumbo) = ((uint)m.Banderas, m.Palabras, (short)m.Px, (short)m.Py, m.Celda, (byte)m.Rumbo);
			(a.Giro, a.Combustible, a.Espera54, a.B4f) = ((byte)m.EsperaGiro, (ushort)m.Combustible, (ushort)r.Recarga, (byte)r.CuentaBarrido);
			a.Xp.Restaurar(r.Xp.NivelDef, r.Xp.XpDef, r.Xp.NivelOf, r.Xp.XpOf);
			if (r.Vuelo is { Length: >= 0x18 } v)
			{
				ushort W(int k) => (ushort)(v[k] | v[k + 1] << 8);
				(a.Dx, a.Dy) = (W(0), W(2));
				(a.P60, a.P62, a.Centro64, a.Centro66, a.Punto68, a.Punto6a) = ((short)W(4), (short)W(6), (short)W(8), (short)W(10), (short)W(12), (short)W(14));
				(a.Etapa, a.RumboMeta, a.B6e, a.Velocidad, a.Carga, a.Modo, a.Altura72, a.Altura73) = (v[16], v[17], v[18], v[19], v[20], v[21], v[22], v[23]);
			}

			a.Trabajos.Importar(r.Trabajos.Pila(), r.Trabajos.Variables(), r.Trabajos.Enlaces());
			return a;
		}

		// un Avion nuevo con lo de vuelo de otro (para el registro de un avión que entró en la partida)
		Avion Copia(Avion o) => new Avion(this, o.Tipo)
		{
			Meta = o.Meta, PasoX = o.PasoX, PasoY = o.PasoY, B4c = o.B4c, B50 = o.B50, U58 = o.U58, Restante = o.Restante,
		};

		// ~FUN_004313d7 entre dos puntos en px
		internal int DistanciaPxVuelo(int ax, int ay, int bx, int by) => DistanciaPx(ax, ay, bx, by);

		// FUN_0043130f / FUN_0043133b: delta toroidal en px de a a b
		internal (int Dx, int Dy) DeltaVuelo(int ax, int ay, int bx, int by) => (DeltaPx(ax, bx, Mundo.Ancho * 24), DeltaPx(ay, by, Mundo.Alto * 24));

		// FUN_0041a9f8 entre dos puntos en px (delta toroidal)
		internal int RumboPx(int ax, int ay, int bx, int by) =>
			Logica.Unidades.Rumbo.DesdeDelta(DeltaPx(ax, bx, Mundo.Ancho * 24), DeltaPx(ay, by, Mundo.Alto * 24));

		/// <summary>FUN_0040e6e0(4, celda, dueño): el aeródromo del dueño, en el orden de la lista, más cercano por Chebyshev (FUN_0043121b, byte)
		/// de la celda a su centro (0xbc); estricto desde 0x7fff.</summary>
		internal Edificio AerodromoMasCercano(int celda, int dueno)
		{
			Edificio mejor = null;
			var tope = 0x7fff;
			foreach (var e in Edificios)
			{
				if (e.Tipo != 4 || (byte)e.Dueno != (byte)dueno)
					continue;
				var c = e.Centro(Mundo);
				var d = (byte)Mundo.Distancia(celda & 0xff, celda >> 8, c & 0xff, c >> 8);
				if (d < tope)
				{
					mejor = e;
					tope = d;
				}
			}

			return mejor;
		}

		// 0x344 = FUN_004195cd: vida bajo el umbral de reparación del dueño (registro +0x3f)
		public bool NecesitaRepararAvion(Avion a) =>
			Logica.Unidades.Servicio.NecesitaReparacion(a.Vida, Datos.Unidades.VidaMax[a.Tipo], a.Dueno < 8 ? umbralReparacion[a.Dueno] : 0);

		/// <summary>Posarse en un aeródromo (FUN_004076ad, rama de edificio): el estacionado (tipo − 0x10) nace por la fábrica FUN_00417936 y
		/// 0x268 = FUN_0042c37a (dueño, dueño original, su celda, rumbo 0) — sin id nuevo, nombre sorteado ni comandante, que copia del avión:
		/// id, vida, nivel y XP ofensivos y defensivos, nombre (+0x50 no se modela); falta = combustible de la tabla del avión − el suyo: si el
		/// campamento tiene menos (0x11c = FUN_00454890) conserva el del avión, si no se cobra (0x128) y queda lleno; enlace 0 o 5 del avión → 5,
		/// 4 = la base; +0x30 |= (+0x30 del avión &amp; 0xca801) | 8; meta = su celda con y + 1 y 0x3a8; entra SEGUNDO a tierra (FUN_004438e5);
		/// el de vuelo se reinicia (FUN_00455d68) y va a la cola de bajas (0x248 = FUN_00455ff5). La selección (FUN_0047389d) y el dibujo (0x14)
		/// son presentación.</summary>
		internal void Posar(Avion a)
		{
			var t = a.Tipo - 0x10;
			var c = a.Celda;
			var m = new Movil(Mundo, Ocupacion, t, c & 0xff, c >> 8, 0, Datos.Unidades.CostoCombustible[t], Ocupacion.Libre(c)) { Dueno = a.Dueno };
			var dueno = a.Dueno;
			m.EnGuerra = otro => EnGuerra(dueno, otro.Dueno);
			Ver(c & 0xff, c >> 8, t, dueno, true);   // la 0x190(1) de FUN_0042c37a
			var u = new Unidad(t, m) { Dueno = a.Dueno, DuenoOriginal = a.DuenoOriginal, Vida = a.Vida, Sprite = Datos.Unidades.Sprite[t], Nombre = a.Nombre, ObjetoNuevo = true };
			u.FijarTorreta(0);
			Cablear(u);
			m.IdObjeto = u.Id = a.Id;
			u.Xp.Restaurar(a.NivelDef, a.XpDef, a.NivelOf, a.XpOf);
			var falta = (ushort)(short)(Datos.Unidades.CostoCombustible[a.Tipo] - a.Combustible);
			if ((uint)Combustible[a.Dueno & 7] < falta)
			{
				Falta(a.Dueno, Logica.Economia.Recurso.Combustible);   // 0x11c(2, falta) = FUN_00454890: aviso 0xfc
				m.Combustible = a.Combustible;
			}
			else
				((IPartidaFabrica)this).Cobrar(a.Dueno, Logica.Economia.Recurso.Combustible, falta);
			if ((a.Trabajos.Enlace<object>(0) ?? a.Trabajos.Enlace<object>(5)) is { } b)
				u.Trabajos.Enlazar(5, b);
			if (a.Trabajos.Enlace<object>(4) is { } baseA)
				u.Trabajos.Enlazar(4, baseA);
			m.Banderas |= (Movil.Estado)((a.Banderas & 0xca801) | 8);
			var (_, y1) = Mundo.Envolver(0, (c >> 8) + 1);
			m.ApuntarMeta((c & 0xff) | y1 << 8);
			Unidades.Add(u);
			Tierra.Insert(System.Math.Min(1, Tierra.Count), u);
			Objetos[a.Id] = m;
			PasarGrupo(a.Trabajos, a, u.Trabajos, m, b2 => m.Banderas |= (Movil.Estado)b2);   // FUN_0047389d → FUN_00426d68
			a.Banderas &= a.Trabajos.Enlace<object>(0x12) == null ? ~0x2000u : ~0u;
			a.Trabajos.Reiniciar((a.Banderas & 0x800) != 0);
			a.Banderas |= 4;
			if (!Cola.Contains(a))
				Cola.Add(a);
		}

		// FUN_00455f2c(avión): los objetos de las listas sueltan sus enlaces a él salvo los de rol 7 y 0x12; los grupos lo sacan de su lista
		// y los campamentos de sus avistados (0x208 = FUN_0042306d)
		internal void SoltarAvion(Avion a)
		{
			foreach (var t in TrabajosDeTodos())
				t.SoltarASalvo(RolesQueSeQuedan, a);
			SoltarEnArchivo(a.Id, RolesQueSeQuedan);   // los objetos del archivo sin cuerpo también están en las listas del exe
			SalirDeListasDeGrupo(a.Id);
			OlvidarAvistado(a.Id);
		}

		/// <summary>El choque del avión (FUN_00407ad1) tras ponerlo en la cola de bajas: FUN_004447fd(sin atacante, arma del choque =
		/// Datos.VueloModos.ArmaChoque, de su punto al de un píxel arriba) en el 2.º lugar de la lista de proyectiles; 0x264 = FUN_00418cbb: efecto
		/// 0x78 diferido (1, capa 3, 0x40, espera 5), fragmentos 2 × arma 0x32 (dato 2) y 3 × 0x34 (dato 5), el ping del minimapa no se
		/// modela; cráter en su celda (FUN_0043291c).</summary>
		internal void EstrellarAvion(Avion a)
		{
			if (!Cola.Contains(a))
				Cola.Add(a);
			// FUN_00418b98(1): el aviso de la muerte de su tipo (0x31a con la vslot 0x78), vida 3, en su celda
			AvisarCerca(AvisoMuerte(a.Tipo, a.Banderas), a.Dueno, 3, a.Celda);
			PuntuarBaja(a.Tipo, a.Dueno, a.Px, a.Py);   // FUN_00418b98 → FUN_00462d1d(2, tipo)
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			var arma = Datos.VueloModos.ArmaChoque[a.Tipo - 0x2d];
			var pr = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(arma), a.Px, a.Py, a.Px, a.Py - 1, Azar, EfectoProyectil, w, h);
			Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = pr, Arma = arma });
			Efectos.Efecto.CrearDiferido(EfectosGlobales, 0x78, 1, a.Px, a.Py, 3, 0x40, 5, 0, w, h);
			foreach (var (n, ar, dato) in new[] { (2, 0x32, 2), (3, 0x34, 5) })
				foreach (var f in Logica.Unidades.Proyectil.Fragmentos(Datos.Armas.Proyectil(ar), n, a.Px, a.Py, dato, Azar, EfectoProyectil, w, h, Crt))
					Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = f, Arma = ar, Espera = f.Dato });
			SonarEn(0xb, a.Celda);   // 0x264 = FUN_00418cbb
			Craterizar(a.Celda & 0xff, a.Celda >> 8);
		}

		/// <summary>Humo del avión que cae sin vida (FUN_00405d94): efecto 0x71 inmediato (FUN_00446558, 1 vez, banderas 0x40) en (x − 6 +
		/// rand() % 12, y − 6 + rand() % 12), capa 6 − rand() % 2 (FUN_00471bd9 = rand() del CRT, en ese orden).</summary>
		internal void HumoCaida(Avion a)
		{
			var dx = Crt.Siguiente(0xc);
			var dy = Crt.Siguiente(0xc);
			var capa = 6 - Crt.Siguiente(2);
			Efectos.Efecto.Crear(EfectosGlobales, 0x71, 1, (short)(dx + a.Px - 6), (short)(dy + a.Py - 6), (byte)capa, 0x40, 0, Mundo.Ancho * 24,
				Mundo.Alto * 24);
		}

		// FUN_004447fd con el avión de atacante, de su posición a (x, y), en el 2.º lugar de la lista
		internal void LanzarAvion(Avion a, int arma, int x, int y)
		{
			var pr = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(arma), a.Px, a.Py, (short)x, (short)y, Azar, EfectoProyectil,
				Mundo.Ancho * 24, Mundo.Alto * 24);
			Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = pr, Arma = arma, AtacanteAvion = a });
		}

		// +0x10/+0x12 de un blanco del avión (un edificio, por su ocupante)
		internal (int X, int Y) PosDe(object o) => o is Unidades.Edificio e ? (e.Objeto?.Px ?? 0, e.Objeto?.Py ?? 0) : Px(o);

		internal static int DuenoDe(object o) => o switch { IOcupante x => x.Dueno, Unidades.Edificio e => e.Dueno, Unidad u => u.Dueno, _ => 0xff };

		// vslots de clase de un blanco: 0x38 avión en vuelo (45+), 0x3c sumergido (44), 0x8c armado (unidades, Unidad.Armada), 0x20 (todas
		// las unidades; edificios 1–9)
		internal static int TipoDe(object o) => Tipo(o);
		internal static bool EnVueloDe(object o) => EsUnidad(o) && Tipo(o) >= 45;
		internal static bool SumergidoDe(object o) => EsUnidad(o) && Tipo(o) == 44;
		internal static bool ArmadoDe(object o) => EsUnidad(o) && Unidad.Armada(Tipo(o));
		internal static bool Clase20De(object o) => EsUnidad(o) || Tipo(o) is >= 1 and <= 9;

		// FUN_00455e57(x, y): la rejilla de ocupación con la celda envuelta (FUN_00431164); null o −1 (reserva) = sin blanco
		internal object OcupanteEn(int x, int y)
		{
			var (cx, cy) = Mundo.Envolver(x, y);
			return Ocupacion.En(cx | cy << 8);
		}

		// +0x32 & 2 y +0x33 & 0x40 de un objeto de la lista de vuelo
		internal static uint BanderasDe(object o) => o switch { Avion a => a.Banderas, Quieto q => (uint)q.BanderasObjeto, _ => 0 };
		internal static int VelocidadDe(object o) => o switch { Avion a => a.Velocidad, Quieto q => q.Velocidad, Movil m => m.VelocidadTabla, _ => 0 };
		internal static int RumboDe(object o) => o switch { Avion a => a.Rumbo, Quieto q => q.Rumbo, _ => 0 };

		/// <summary>0x338 del avión = FUN_0041a081(arma, x, y, &amp;recarga): con la recarga en 0 y arma, un proyectil (FUN_004447fd con el
		/// avión de atacante) de su posición a (x, y), en el 2.º lugar; el sonido del arma (+0xe) en su celda; recarga = arma +0xc (u16).</summary>
		internal bool DispararAvion(Avion a, int arma, int x, int y)
		{
			if (a.Espera54 != 0 || arma == 0)
				return false;
			LanzarAvion(a, arma, x, y);
			SonidoArma(arma, a.Celda);
			var r = Datos.Armas.Registro[arma];
			a.Espera54 = (ushort)(r[0xc] | r[0xd] << 8);
			return true;
		}

		/// <summary>0x328 del estacionado = FUN_004045e2 (Logica.Autoapuntado.ElegirAvion): con +0x4f en 0 lo pone en 0x32 y, si hay candidatos
		/// (0x14c = FUN_00454f5e), el 5 y el 0x17 actuales siguen si están a ≤ 0xf0 / 0x168 px (0x150 = FUN_004550ec; si no se sueltan) y se
		/// eligen entre los armados (0x8c) el de tierra (0x28) más cercano para el 5 y el aéreo (0x38) para el 0x17; si no, +0x4f − 1. Con el
		/// editor (DAT_004d6678 &amp; 8) nada.</summary>
		void BarrerEstacionado(Unidad u)
		{
			if (u.CuentaBarrido != 0)
			{
				u.CuentaBarrido--;
				return;
			}

			u.CuentaBarrido = 0x32;
			var c = Candidatos(u);
			if (c.Count == 0)
				return;
			object E(int rol) => u.Trabajos.Enlace<object>(rol);
			var p = new Logica.Unidades.Autoapuntado.Predicados<object>
			{
				Distancia = o => DistanciaPx(u, o),
				Armado = o => EsUnidad(o) && Unidad.Armada(Tipo(o)),
				Unidad = EsUnidad,
				Comun = o => !EsUnidad(o) || Tipo(o) < 44,
				Enlace17 = o => EsUnidad(o) && Tipo(o) >= 45,
			};
			if (E(5) is { } a5 && DistanciaPx(u, a5) > Logica.Unidades.Autoapuntado.RadioTierraAvion)
				u.Trabajos.Desenlazar(5);
			if (E(0x17) is { } a17 && DistanciaPx(u, a17) > Logica.Unidades.Autoapuntado.RadioSecundario)
				u.Trabajos.Desenlazar(0x17);
			var (e5, e17) = Logica.Unidades.Autoapuntado.ElegirAvion(c, (E(5), E(0x17)), p);
			if (e5 != null)
				u.Trabajos.Enlazar(5, e5);
			if (e17 != null)
				u.Trabajos.Enlazar(0x17, e17);
		}

		/// <summary>Lanzarse (FUN_00404467 tras liberar la pista): FUN_00408243 crea el avión en vuelo (tipo + 0x10) con id, vida, celda,
		/// posición, dueños, combustible, niveles y XP, nombre y +0x30 &amp; 0xca801 del estacionado, sus enlaces 4 y 3, y su 0x3bc con la celda
		/// de la variable 2 (bytes cambiados, FUN_00471ae9) y el trabajo que le queda; luego la celda pasa a la base (FUN_00455e85), su terreno
		/// lleva la bandera 0x100 (FUN_00430e46) y el estacionado va a la cola de bajas (0x248). La selección (FUN_0047389d) es presentación.</summary>
		void Lanzar(Unidad u, Unidades.Edificio b)
		{
			var m = u.Movil;
			var a = new Avion(this, u.Tipo + 0x10)
			{
				Id = u.Id, Vida = u.Vida, Celda = m.Celda, Px = (short)m.Px, Py = (short)m.Py, Dueno = u.Dueno, DuenoOriginal = u.DuenoOriginal,
				Combustible = (ushort)m.Combustible, Nombre = u.Nombre, Banderas = (uint)m.Banderas & 0xca801,
			};
			a.Xp.Restaurar(u.Xp.NivelDef, u.Xp.XpDef, u.Xp.NivelOf, u.Xp.XpOf);
			PasarGrupo(u.Trabajos, m, a.Trabajos, a, b2 => a.Banderas |= (uint)b2);   // FUN_0047389d → FUN_00426d68, antes que los enlaces 4 y 3
			if (u.Trabajos.Enlace<object>(4) is { } b4)
				a.Trabajos.Enlazar(4, b4);
			if (u.Trabajos.Enlace<object>(3) is { } b3)
				a.Trabajos.Enlazar(3, b3);
			if (u.Trabajos.Enlace<object>(0x12) == null)
				m.Banderas &= ~(Movil.Estado)0x2000;
			var v2 = u.Trabajos.Leer(2);
			a.Despegue((v2 & 0xff) << 8 | v2 >> 8 & 0xff, u.Trabajos.Actual);
			Objetos[a.Id] = a;
			Ocupacion.Poner(m.Celda, b.Objeto);
			Mundo.PonerCelda(m.Celda & 0xff, m.Celda >> 8, Mundo.Celda(m.Celda & 0xff, m.Celda >> 8) | 0x100);
			m.Banderas |= (Movil.Estado)4;
			if (!Cola.Contains(u))
				Cola.Add(u);
		}

		/// <summary>FUN_00426d68(grupo, viejo, nuevo), desde FUN_0047389d: con grupo de la IA (enlace 0x12 del viejo), el nuevo ocupa su lugar en la
		/// lista +0x4c (los ids no cambian: el mismo); si el enlace 0x11 del grupo era el viejo pasa al nuevo y el nuevo +0x31 |= 0x20; el nuevo
		/// toma el enlace 0x12 y el viejo lo suelta (+0x31 &amp;= ~0x20 lo hace el llamador). La selección y los grupos de control (+0x50) son
		/// presentación.</summary>
		void PasarGrupo(Unidades.Trabajos tv, object viejo, Unidades.Trabajos tn, object nuevo, System.Action<int> marcar)
		{
			if (tv.Enlace<object>(0x12) is not Unidades.Edificio g)
				return;
			if (Grupos.TryGetValue(g.Id, out var miembros) && miembros.IndexOf(IdDeObjeto(viejo)) is var i and >= 0)
			{
				// FUN_0040f696 (cursor en el viejo) + FUN_00421e49 (lo borra; el cursor pasa al siguiente) + FUN_004438e5 (inserta DESPUÉS del cursor;
				// si el cursor quedó en el centinela, al final): el nuevo entra detrás del que seguía al viejo
				miembros.RemoveAt(i);
				miembros.Insert(i < miembros.Count ? i + 1 : miembros.Count, IdDeObjeto(nuevo));
			}

			if (g.Trabajos.Enlace<object>(0x11) is { } e11 && (e11 == viejo || (viejo is Movil mv && e11 == UnidadDe(mv)) || (viejo is Avion && e11 == viejo)))
			{
				g.Trabajos.Enlazar(0x11, nuevo);
				marcar(0x2000);
			}

			tn.Enlazar(0x12, g);
			tv.Desenlazar(0x12);
		}
	}
}
