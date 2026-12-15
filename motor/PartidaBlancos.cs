using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// LA ELECCIÓN DE BLANCOS DE UNA UNIDAD: alcance a tiro, barrido, candidatos y su orden.
	public sealed partial class Partida
	{
		// FUN_0043130f / FUN_0043133b: delta toroidal en píxeles (más de medio mundo → por el otro lado)
		static int DeltaPx(int a, int b, int t)
		{
			var d = (short)b - (short)a;
			return d > t / 2 ? d - t : d < -(t / 2) ? d + t : d;
		}

		/// <summary>vslot 0x308 = FUN_00419efb(arma, blanco): como el 0x168 pero con el arma dada y sin restar medio tamaño a las unidades
		/// (a un edificio, huella · 12 − 12).</summary>
		bool ATiroConArma(Unidad u, object b, int arma)
		{
			if (b == null || arma == 0)
				return false;
			var medio = EsUnidad(b) ? 0 : Datos.Edificios.Huella[Tipo(b)] * 0xc - 0xc;
			var (bx, by) = Px(b);
			var d = System.Math.Max(System.Math.Abs(DeltaPx(u.Movil.Px, bx, Mundo.Ancho * 24)), System.Math.Abs(DeltaPx(u.Movil.Py, by, Mundo.Alto * 24)));
			return (d & 0xffff) - (short)medio <= (short)(Datos.Armas.Alcance[arma] * 0x18);
		}

		/// <summary>0x328 del super tank (FUN_00471224) con la cuenta vencida: candidatos (0x14c); si hay, elección (0x154) y su segunda arma
		/// (0x324(lista, 0xc, 0xf) = BuscarEnFrente con el alcance del arma 0xc → enlace 0xf); sin enlace 0xf, toma el del enlace 0.</summary>
		void BarrerSuperTank(Unidad u)
		{
			var c = Candidatos(u);
			if (c.Count == 0)
				return;
			Elegir(u, c);
			var e = Logica.Unidades.ArmaTorreta.BuscarEnFrente(c, Datos.Armas.Alcance[0xc], u.Movil.Rumbo, o => DistanciaPx(u, o),
				o => !EsUnidad(o) || Tipo(o) < 44, o => RumboA(u, o), o => EsUnidad(o) && Unidad.Armada(Tipo(o)));
			if (e != null)
				u.Trabajos.Enlazar(0xf, e);
			if (u.Trabajos.Enlace<object>(0xf) == null && u.Trabajos.Enlace<object>(0) is { } b0)
				u.Trabajos.Enlazar(0xf, b0);
		}

		/// <summary>vslot 0x168 = FUN_00419e62: con arma (0xb0), ¿el blanco está a tiro? Distancia Chebyshev en píxeles menos su medio
		/// tamaño (12 una unidad; huella · 12 − 12 un edificio) ≤ alcance · 24.</summary>
		bool ATiro(Unidad u, object b)
		{
			var arma = u.ArmaActual;   // 0xb0 de su clase
			if (b == null || arma == 0)
				return false;
			var medio = MedioBlanco(b);
			var (bx, by) = Px(b);
			var d = System.Math.Max(System.Math.Abs(DeltaPx(u.Movil.Px, bx, Mundo.Ancho * 24)), System.Math.Abs(DeltaPx(u.Movil.Py, by, Mundo.Alto * 24)));
			return (d & 0xffff) - (short)medio <= (short)(Datos.Armas.Alcance[arma] * 0x18);
		}

		/// <summary>vslot 0x168 del PT Boat = FUN_00467723: la distancia Chebyshev en píxeles (FUN_004313d7) hasta el blanco ≤ 24 si es una unidad
		/// (0x24), ≤ 60 si es un edificio de tipo 3, ≤ 36 si es de tipo 5 u 11; los demás edificios, nunca.</summary>
		bool ATiroPtBoat(Unidad u, object b)
		{
			if (b == null)
				return false;
			var (bx, by) = Px(b);
			var d = (short)System.Math.Max(System.Math.Abs(DeltaPx(u.Movil.Px, bx, Mundo.Ancho * 24)), System.Math.Abs(DeltaPx(u.Movil.Py, by, Mundo.Alto * 24)));
			return EsUnidad(b) ? d <= 0x18 : Tipo(b) switch { 3 => d <= 0x3c, 5 or 11 => d <= 0x24, _ => false };
		}

		/// <summary>FUN_004191f2 (vslot 0x390), con la base de su enlace 7 (edificio, o la unidad: el portaaviones): +0x31 &amp;= ~1, edificio +0x33 &amp;= ~0x40. Sin pasos de reparación
		/// (variable 9 = 0): sin la mejora en curso (+0x30 &amp; 0x4000), si pide servicio (0x90) arranca la mejora en los dos (variables 9 y 10 =
		/// máx(10, pasos/4), +0x30 |= 0x4000); si no, o al acabarla (+0x30 |= 0x8000), +0x30 &amp;= 0xbefd, vida = la máxima y borra 9 y 10. Con
		/// pasos: cobra 100 de finanzas por paso (vida + 2 hasta la máxima) o, si faltan, el aviso 0xfe (0x11c), +0x31 |= 1 y edificio +0x33 |= 0x40.</summary>
		void Revisar(Unidad u)
		{
			if (u.Trabajos.Enlace<object>(7) is not { } b)
				return;
			var e = b as Unidades.Edificio;   // la base: un edificio o una unidad (el portaaviones: sus +0x30/+0x33 y variables, por la partida)
			var tb = e?.Trabajos ?? CuerpoODe(b)?.Trabajos;
			void Banderas33(bool poner)
			{
				if (e != null)
					e.Banderas33 = poner ? e.Banderas33 | 0x40 : e.Banderas33 & ~0x40;
				else
					FijarBanderasBase(b, poner ? BanderasBase(b) | 0x40000000 : BanderasBase(b) & ~0x40000000);
			}

			var m = u.Movil;
			var v9 = (short)u.Trabajos.Leer(9);
			var max = u.VidaMax;
			m.Banderas &= ~(Movil.Estado)0x100;
			Banderas33(false);
			if (v9 == 0)
			{
				if (((int)m.Banderas & 0x4000) == 0)
				{
					if (Unidad.Mejora(u.Tipo) is >= 0 and var mejora && ((int)m.Banderas & 0x8000) == 0 && ((IPartidaFabrica)this).Investigado(u.Dueno, mejora))
					{
						var pasos = (ushort)System.Math.Max(10, Datos.Unidades.Pasos[u.Tipo] >> 2);
						u.Trabajos.Fijar(9, pasos);
						u.Trabajos.Fijar(10, pasos);
						m.Banderas |= (Movil.Estado)0x4000;
						tb?.Fijar(10, pasos);
						tb?.Fijar(9, pasos);
						if (e != null)
							e.Banderas |= 0x4000;
						else
							FijarBanderasBase(b, BanderasBase(b) | 0x4000);
						return;
					}
				}
				else
					m.Banderas |= (Movil.Estado)0x8000;

				m.Banderas = (Movil.Estado)((int)m.Banderas & ~0x4102);
				u.Vida = max;
				u.Trabajos.Borrar(9);
				u.Trabajos.Borrar(10);
				return;
			}

			if ((uint)Finanzas[u.Dueno & 7] >= 100)
			{
				((IPartidaFabrica)this).Cobrar(u.Dueno, Logica.Economia.Recurso.Finanzas, 100);
				if (u.Vida < max)
					u.Vida += 2;
				if (max < u.Vida)
				{
					u.Vida = max;
					v9 = 0;
				}
				else
					v9--;
				u.Trabajos.Fijar(9, v9);
				tb?.Fijar(9, v9);
			}
			else
			{
				Falta(u.Dueno, Logica.Economia.Recurso.Finanzas);   // 0x11c(0, 100) = FUN_00454890: aviso 0xfe
				m.Banderas |= (Movil.Estado)0x100;
				Banderas33(true);
			}
		}

		/// <summary>FUN_00454f5e (vslot 0x14c): en la espiral de la visión de su tipo (tabla +0x15; sin la celda propia), cada objeto de la rejilla:
		/// enemigo (vslot 0xe0) y blanco directo (0x20: toda unidad; edificio salvo casa, HQ, plataforma, mina, campamento y grupo) →
		/// candidato; no enemigo → sus blancos de los enlaces 5, 0x17 y 0x18 que sean enemigos. Sin repetidos, en orden de aparición.</summary>
		List<object> Candidatos(Unidad u)
		{
			var vision = Datos.Unidades.Vision[u.Tipo];
			var n = vision * (vision + 1) * 4;   // cuenta de la espiral por radio (DAT_004c9848: 8, 24, 48, 80…)
			var lista = new List<object>();
			void Sumar(object o) { if (!lista.Contains(o)) lista.Add(o); }
			int x = u.Movil.Celda & 0xff, y = u.Movil.Celda >> 8;
			for (var i = 1; i <= n; i++)
			{
				var (cx, cy) = Mundo.Envolver(x + Logica.Terreno.Espiral.Celdas[i].X, y + Logica.Terreno.Espiral.Celdas[i].Y);
				if (Ocupacion.En(cx | cy << 8) is not IOcupante o)
					continue;
				if (o is Quieto { EsUnidad: true } qv && Vuelo.OfType<Avion>().FirstOrDefault(a => a.Id == qv.Id) is { } av)
					o = av;   // el avión del archivo que ya corre: la rejilla guarda su puntero, que es el mismo objeto (su posición viva)
				if (EnGuerra(u.Dueno, o.Dueno))
				{
					if (o.EsUnidad || Tipo(o) is not (0 or 10 or 11 or 12 or 13 or 14))
						Sumar(o);
				}
				else
					foreach (var rol in new[] { 5, 0x17, 0x18 })
						if (((IPartidaFabrica)this).Enlace(o, rol, out var b) && (b is Unidad bu ? bu.Movil : b) is { } bo
						    && (bo is IOcupante oc ? oc.Dueno : bo is Unidades.Edificio ed ? ed.Dueno : -1) is >= 0 and var duenoBlanco && EnGuerra(u.Dueno, duenoBlanco))
						{
							Sumar(bo);   // el agresor que anota el 0x174 queda como Unidad (su Movil) o es un edificio (0xe0 vale para cualquier objeto)
						}
			}

			return lista;
		}

		/// <summary>vslot 0x310 (¿puede atacar al blanco?), medido por clase: DCA 5 = FUN_00473525, solo en vuelo (0x38 del blanco: aviones en
		/// vuelo 45+); 6–14, 23, 24 = FUN_0042efc5, ni en vuelo ni sumergido (0x3c: el submarino 44; solo el destructor 22 detecta sumergidos, 0x4c); el PT
		/// Boat 27 = FUN_004676fd, solo barcos (0x30 del blanco: unidades 19–27) o edificios de agua (0x68: tipos 3, 5 y 11).</summary>
		public bool PuedeAtacar(Unidad u, object o)
		{
			bool enVuelo = EsUnidad(o) && Tipo(o) >= 45, sumergido = EsUnidad(o) && Tipo(o) == 44;
			if (u.Tipo == 27)
				return EsUnidad(o) ? Tipo(o) is >= 19 and <= 27 : Tipo(o) is 3 or 5 or 11;

			return u.Tipo == 5 ? enVuelo : !enVuelo && (!sumergido || u.Tipo == 22);   // el destructor detecta sumergidos (0x4c)
		}

		/// <summary>Celda (+0x34) de un objeto: la de su movimiento (también la de un camión), la esquina de un edificio o, en un Quieto, la de su cuerpo o su edificio.</summary>
		internal int CeldaDe(object o) => o switch
		{
			Movil m => m.Celda,
			Camion c => c.Movil.Celda,
			Unidad u => u.Movil.Celda,
			Unidades.Edificio e => e.X | e.Y << 8,
			Quieto q when CuerpoDe(q) is { } c => c.Movil.Celda,
			Quieto { EsUnidad: true } q => q.Celda,
			Avion a => a.Celda,
			Quieto q => Edificios.FirstOrDefault(e => e.Objeto == q) is { } e ? e.X | e.Y << 8 : 0,
			_ => 0,
		};

		// vslot 0xa8 (Datos.Vslots.UnidadTipo / EdificioTipo, medidas en el exe); el agresor que anota el 0x174 queda como Unidad
		static int Tipo(object o) => o switch
		{
			Quieto q => q.EsUnidad ? Datos.Vslots.UnidadTipo[q.Tipo] : Datos.Vslots.EdificioTipo[q.Tipo], Movil m => Datos.Vslots.UnidadTipo[m.Tipo],
			Unidad u => Datos.Vslots.UnidadTipo[u.Tipo], Unidades.Edificio e => Datos.Vslots.EdificioTipo[e.Tipo], Avion a => Datos.Vslots.UnidadTipo[a.Tipo], Camion c => Datos.Vslots.UnidadTipo[c.Movil.Tipo], _ => -1,
		};

		static bool EsUnidad(object o) => o is IOcupante { EsUnidad: true } or Unidad or Camion;

		static (int, int) Px(object o) => o switch { Quieto q => (q.Px, q.Py), Movil m => (m.Px, m.Py), Unidad u => (u.Movil.Px, u.Movil.Py), Avion a => (a.Px, a.Py),
			Camion c => (c.Movil.Px, c.Movil.Py), Unidades.Edificio { Objeto: Quieto eq } => (eq.Px, eq.Py), _ => (0, 0) };

		// ~FUN_004313d7: Chebyshev en píxeles, envuelto en el mundo
		int DistanciaPx(Unidad u, object o)
		{
			var (ox, oy) = Px(o);
			return DistanciaPx(u.Movil.Px, u.Movil.Py, ox, oy);
		}

		int DistanciaPx(int ax, int ay, int bx, int by)
		{
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			int dx = System.Math.Abs(ax - bx) % w, dy = System.Math.Abs(ay - by) % h;
			return System.Math.Max(System.Math.Min(dx, w - dx), System.Math.Min(dy, h - dy));
		}

		/// <summary>Barrido con candidatos (FUN_0041a627 → 0x14c + 0x154 = FUN_00455153, Logica.Autoapuntado.Elegir con los predicados de las
		/// clases medidos en el exe: 0x24 unidad, 0x28 común = tipos 0–43 y edificios, 0x38 = aviones en vuelo 45+, 0x3c = submarino
		/// sumergido 44, 0x8c armado) sobre los enlaces 0/5/0x17/0x18; liga los que salgan. Devuelve si quedó blanco en el enlace 0 (tiro
		/// con blanco: sin portar).</summary>
		internal bool Barrer(Unidad u)
		{
			var c = Candidatos(u);
			if (c.Count == 0)
				return false;
			return Elegir(u, c);
		}

		static readonly int[] RolesBlanco = { 0, 5, 0x17, 0x18 };

		/// <summary>FUN_00455153: liga los blancos que elige la unidad entre los candidatos. Antes, cada blanco actual más lejos que su tope
		/// se suelta (0x204 en FUN_004550ec); los elegidos se ligan en el orden 0, 5, 0x17, 0x18. Devuelve si quedó blanco en el enlace 0.</summary>
		public bool Elegir(Unidad u, List<object> c)
		{
			object E(int rol) => u.Trabajos.Enlace<object>(rol);
			var arma = u.ArmaActual;   // 0xb0 de su clase
			var p = new Logica.Unidades.Autoapuntado.Predicados<object>
			{
				Distancia = o => DistanciaPx(u, o),
				Armado = o => EsUnidad(o) && Unidad.Armada(Tipo(o)),
				Unidad = EsUnidad,
				Comun = o => !EsUnidad(o) || Tipo(o) < 44,
				Enlace17 = o => EsUnidad(o) && Tipo(o) >= 45,
				Enlace18 = o => EsUnidad(o) && Tipo(o) == 44,
			};
			var radio = Logica.Unidades.Autoapuntado.RadioArma(Datos.Armas.Alcance[arma]);
			foreach (var rol in RolesBlanco)
				if (E(rol) is { } actual && DistanciaPx(u, actual) > (rol == 0 ? radio : Logica.Unidades.Autoapuntado.RadioSecundario))
					u.Trabajos.Desenlazar(rol);
			var r = Logica.Unidades.Autoapuntado.Elegir(c, (E(0), E(5), E(0x17), E(0x18)), radio, p);
			var nuevos = new[] { r.E0, r.E5, r.E17, r.E18 };
			for (var k = 0; k < 4; k++)
				u.Trabajos.Enlazar(RolesBlanco[k], nuevos[k]);
			return E(0) != null;
		}
	}
}
