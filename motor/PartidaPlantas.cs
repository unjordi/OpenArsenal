using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// LAS PLANTAS Y EL TERRENO QUE LAS RODEA: ciclo de vida, tala, siembra y los efectos de una explosión sobre ellas.
	public sealed partial class Partida
	{
		// ── PLANTAS (lista DAT_004d6610) ─────────────────────────────────────────────────────────────────────────────────────────────

		/// <summary>Las plantas en el orden de la lista del exe.</summary>
		public readonly List<Unidades.Planta> Plantas = new();

		/// <summary>Correr la lista de plantas (el exe siempre la corre; apagarla solo sirve para aislar una prueba).</summary>
		public bool ConPlantas = true;

		/// <summary>D = DAT_004d6608: 0xea6 al iniciar el programa ("Init TREES", FUN_00472bc7); el generador de mapas lo cambia (EPIC 0.2).</summary>
		public const int EsperaPlantas = 0xea6;

		/// <summary>D vigente (DAT_004d6608): el generador del bosque lo baja a 10 mientras siembra y crece, y lo deja en 0xea6.</summary>
		public int DPlantas = EsperaPlantas;

		/// <summary>FUN_004727f1: el tick de cada planta en orden; la que muere sale de la lista; la que nace al sembrar entra tras la que
		/// sembró (FUN_004438e5 con el cursor del recorrido) y no corre en este tick.</summary>
		void TickPlantas()
		{
			for (var i = 0; i < Plantas.Count;)
			{
				var p = Plantas[i];
				if (!TickPlanta(p, out var nueva))
				{
					Plantas.RemoveAt(i);   // FUN_0041c277
					continue;
				}

				if (nueva != null)
				{
					Plantas.Insert(i + 1, nueva);
					i += 2;
				}
				else
					i++;
			}
		}

		/// <summary>FUN_00472412: si su celda ya no es de semilla (0x4ca1a0) muere (FUN_00472701) y se tala (FUN_00472784); si no, el vaivén
		/// y el cuadro (Logica.Terreno.Planta.Latido) y, al oscilar, crecer (FUN_00472531). Vive mientras +0x1f &amp; 8 sea 0.</summary>
		bool TickPlanta(Unidades.Planta p, out Unidades.Planta nueva)
		{
			nueva = null;
			if (!Logica.Terreno.Planta.CeldaDeSemilla(Mundo.Celda(p.X, p.Y) & 0xff))
			{
				MuertePlanta(p);
				Talar(p);
				return false;
			}

			int vaiven = p.Vaiven, cuadro = p.Cuadro, b1f = p.B1f;
			Logica.Terreno.Planta.Latido(true, ref vaiven, ref cuadro, ref b1f, p.Base14, p.Especie, p.Etapa, false, out var crecer);
			(p.Vaiven, p.Cuadro, p.B1f) = (vaiven, cuadro, b1f);
			if (crecer)
				nueva = Crecer(p);
			return (p.B1f & 8) == 0;
		}

		// FUN_00472531: la espera +0x22 baja; en 0 vuelve a D + azar(D) y: etapa 3 → talar; etapa 1 con semillas → gasta una y siembra; si no,
		// la etapa siguiente
		Unidades.Planta Crecer(Unidades.Planta p)
		{
			if ((short)p.Espera != 0)
			{
				p.Espera = (short)(p.Espera - 1);
				return null;
			}

			p.Espera = (short)(Azar.Siguiente(DPlantas) + DPlantas);
			if ((byte)p.Etapa == 3)
			{
				Talar(p);
				return null;
			}

			if ((byte)p.Etapa == 1 && (p.B1f & 3) != 0)
			{
				p.B1f = (byte)(p.B1f - 1);
				return Sembrar(p);
			}

			FijarEtapa(p, p.Etapa + 1);
			return null;
		}

		// FUN_004723e0: etapa, base de cuadros de su fila (FUN_004723c3) y cuadro = azar(máx − base − 1) + 2
		void FijarEtapa(Unidades.Planta p, int etapa)
		{
			p.Etapa = (byte)etapa;
			var (min, max) = Logica.Terreno.Planta.Cuadros[(byte)p.Especie * 4 + (byte)etapa];
			p.Base14 = min;
			p.Cuadro = (byte)(Azar.Siguiente(((ushort)(max - p.Base14) - 1) & 0xffff) + 2);
		}

		// FUN_00472784: el tile de semilla pasa a uno al azar de su bosque (FUN_004545e1, azar de juego); otro tile se reescribe igual; +0x1f |= 8
		void Talar(Unidades.Planta p)
		{
			var c = Mundo.Celda(p.X, p.Y);
			var b1f = p.B1f;
			var tile = Logica.Terreno.Planta.Talar(c & 0xff, Azar, ref b1f);
			p.B1f = b1f;
			Mundo.PonerCelda(p.X, p.Y, c & 0xff00 | tile);   // FUN_00430dd9
		}

		// FUN_00472701 (sin el modo editor): el sonido 0x41 en su celda, los efectos diferidos 0x30 (y − 16, espera 6) y 0x2f (y − 8, espera 3) y
		// el 0x2e en su punto, capa 3
		void MuertePlanta(Unidades.Planta p)
		{
			SonarEn(0x41, (byte)p.X | (byte)p.Y << 8);
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			Efectos.Efecto.CrearDiferido(EfectosGlobales, 0x30, 1, (short)p.Px, (short)(p.Py - 0x10), 3, 0x40, 6, 0, w, h);
			Efectos.Efecto.CrearDiferido(EfectosGlobales, 0x2f, 1, (short)p.Px, (short)(p.Py - 8), 3, 0x40, 3, 0, w, h);
			Efectos.Efecto.Crear(EfectosGlobales, 0x2e, 1, (short)p.Px, (short)p.Py, 3, 0x40, 0, w, h);
		}

		// FUN_00472593: Logica.Terreno.Planta.Sembrar en la espiral 0x4bb668 (1..19) y, si toca, una planta nueva de su especie (FUN_004722cd)
		Unidades.Planta Sembrar(Unidades.Planta p)
		{
			var donde = Logica.Terreno.Planta.Sembrar(p.X, p.Y, p.Especie, false, i => Logica.Terreno.Disco.Celdas[i],
				(x, y) => { var (cx, cy) = Mundo.Envolver(x, y); return Mundo.Celda(cx, cy) & 0xff; },
				(x, y) => { var (cx, cy) = Mundo.Envolver(x, y); return Ocupacion.Ocupada(cx | cy << 8, null); },   // FUN_00455e57 != 0: una celda reservada (−1) también cuenta
				(x, y) => { var (cx, cy) = Mundo.Envolver(x, y); return Logica.Terreno.TerrenoMutable.Banda(Mundo.Celda(cx, cy) & 0xff); }, Azar, ProbSiembra);
			return donde is { } d ? Nacer(d.X, d.Y, p.Especie) : null;
		}

		// FUN_004722cd: especie, +0x1f = azar(2)·4 | 3, celda envuelta, px = azar(12) + 12 + x·24 y py = azar(12) + y·24 envueltos, el tile al de
		// semilla de su banda (4 → 0x5f, 5 → 0x9f, 6 → 0xb8), la erosión de la celda (FUN_00432823), vaivén = azar(2), espera = D + azar(D) y la
		// etapa 0
		Unidades.Planta Nacer(int x, int y, int especie)
		{
			var p = new Unidades.Planta { Especie = (byte)especie, B1f = (byte)(Azar.Siguiente(2) << 2 | 3) };
			(p.X, p.Y) = Mundo.Envolver(x, y);
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			p.Px = Movil.EnvolverPx((short)(Azar.Siguiente(0xc) + 0xc + (short)p.X * 0x18), w);
			p.Py = Movil.EnvolverPx((short)(Azar.Siguiente(0xc) + (short)p.Y * 0x18), h);
			if (Logica.Terreno.Planta.TileSemilla(Logica.Terreno.TerrenoMutable.Banda(Mundo.Celda(p.X, p.Y) & 0xff)) is { } semilla)
				Mundo.PonerCelda(p.X, p.Y, Mundo.Celda(p.X, p.Y) & 0xff00 | semilla);
			terreno ??= new Logica.Terreno.TerrenoMutable(new MapaMundo(Mundo));
			terreno.Marcar(p.X, p.Y);
			p.Vaiven = Azar.Siguiente(2);
			p.Espera = (short)(Azar.Siguiente(DPlantas) + DPlantas);
			FijarEtapa(p, 0);
			return p;
		}

		// FUN_00472aa3(x, y): la primera planta de la lista en esa celda, si su etapa es ≤ 2, pasa a la etapa 3
		void MatarPlanta(int x, int y)
		{
			if (ConPlantas && Plantas.Find(p => p.X == (byte)x && p.Y == (byte)y) is { Etapa: <= 2 } planta)
				FijarEtapa(planta, 3);
		}

		/// <summary>vslot 0x17c, medida por tipo: la CASA (FUN_004611e1) +0x31 |= 8, 0x330(1) = FUN_00461202 (mueren sus civiles +0x49) y var 0x14
		/// = 60; los demás edificios y las unidades 15–18, 21 y 44, nada (FUN_00419887); el resto de unidades (FUN_00454e5d) +0x31 |= 8 y var
		/// 0xe = 60. Una unidad del archivo sin cuerpo en el Motor es frontera.</summary>
		void Contaminar(object o)
		{
			if (!EsUnidad(o))
			{
				var e = o is Quieto q0 && EdificiosPorId.TryGetValue(q0.Id, out var ed) ? ed : o as Unidades.Edificio;
				if (e is { Tipo: 0 } && casas.TryGetValue(e.Id, out var casa))
				{
					e.Banderas |= 0x800;
					if (casa.Productor.Civiles != 0)   // 0x330(1) = FUN_00461202: puntúa sus civiles (9) y suena el 8 en su centro
					{
						PuntuarObjeto(e.Dueno, e.Objeto?.Px ?? 0, e.Objeto?.Py ?? 0, 9, casa.Productor.Civiles);
						SonarEn(8, e.Centro(Mundo));
					}

					casa.Productor.Contaminar(0x3c);
				}

				return;
			}

			if (Tipo(o) is >= 15 and <= 18 or 21 or 44)
				return;
			var u = UnidadDe(o) ?? (o is Quieto { EsUnidad: true } q ? CuerpoDe(q) : null);
			if (u == null)
			{
				FronteraCombate++;
				return;
			}

			u.Movil.Banderas |= (Movil.Estado)0x800;
			u.Trabajos.Fijar(0xe, 0x3c);
			if (o is Quieto qq)
				qq.BanderasObjeto |= 0x800;
		}

		void Explosion(Disparo d, int veces, int capa)
		{
			var id = Datos.Armas.Registro[d.Arma][0x11];
			if (id != 0x93)
				Efectos.Efecto.Crear(EfectosGlobales, id, veces, (short)d.P.X, (short)d.P.Y, (byte)capa, 0x40, 0, Mundo.Ancho * 24, Mundo.Alto * 24);
		}
	}
}
