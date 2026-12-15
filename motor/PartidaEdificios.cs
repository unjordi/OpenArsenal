using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// LOS EDIFICIOS EN EL MUNDO: enlaces entre objetos, armas montadas, explosión, huella, demolición y territorio.
	public sealed partial class Partida
	{
		// 0x200(rol, destino) en cualquier objeto del Motor
		void EnlazarObjeto(object o, int rol, object destino)
		{
			switch (o)
			{
				case Unidades.Edificio e: e.Trabajos.Enlazar(rol, destino); break;
				case Unidad u: u.Trabajos.Enlazar(rol, destino); break;
				case Movil m when UnidadDe(m) is { } un: un.Trabajos.Enlazar(rol, destino); break;
				case Quieto q when cuerpos.TryGetValue(q, out var cq): cq.Trabajos.Enlazar(rol, destino); break;
				case Quieto q:
					if (!enlacesArchivo.TryGetValue(q.Id, out var l))
						enlacesArchivo[q.Id] = l = new List<(ushort Rol, uint Id)>();
					l.RemoveAll(x => x.Rol == rol);
					l.Add(((ushort)rol, IdDe(destino)));
					break;
			}
		}

		// 0x248 = FUN_00455ff5: +0x30 |= 4 y a la cola
		void SalirDelJuego(object o)
		{
			switch (o)
			{
				case Quieto q:
					q.BanderasObjeto |= 4;
					break;
				default:
					if (UnidadDe(o) is { } u)
					{
						u.Movil.Banderas |= (Movil.Estado)4;
						o = u;
					}
					break;
			}

			if (!Cola.Contains(o))
				Cola.Add(o);
		}

		/// <summary>FUN_0041adfe con la 0x268 de la defensa (FUN_0041696d): dueño, celda (+0x34 y +0x48), capa 3, vida, combustible y sprite de la
		/// tabla, rumbo +0x4c/+0x4d, los px del edificio de su celda, enlace 4 = ese edificio, que le cede sus celdas (0x330(ella) =
		/// FUN_00416403), la vista 0x190(1) y +0x30 |= 0x400100; luego id, XP del comandante, registro 0x4c8504 |= 0x20 y la lista de
		/// tierra, como toda unidad creada. Sin nombre propio (39–43).</summary>
		Unidad CrearArmaMontada(int tipo, int dueno, int duenoOriginal, int celda, int rumbo)
		{
			var edif = Ocupacion.En(celda);
			var b = edif switch { Quieto qe when EdificiosPorId.TryGetValue(qe.Id, out var eq) => eq, Unidades.Edificio e => e, _ => null };
			var m = new Movil(Mundo, Ocupacion, tipo, celda & 0xff, celda >> 8, rumbo, Datos.Unidades.CostoCombustible[tipo], false) { Dueno = dueno };
			m.EnGuerra = otro => EnGuerra(dueno, otro.Dueno);
			(m.Px, m.Py) = Px(edif);
			m.Siguiente = 0;
			m.Destino = 0;
			Ver(celda & 0xff, celda >> 8, tipo, dueno, true);   // 0x190(1)
			m.Banderas |= (Movil.Estado)0x400100;
			var u = new Unidad(tipo, m)
			{
				Dueno = dueno, DuenoOriginal = duenoOriginal, Vida = Datos.Unidades.VidaMax[tipo], Sprite = Datos.Unidades.Sprite[tipo],
			};
			Cablear(u);
			if (b != null)
			{
				u.Trabajos.Enlazar(4, b);
				Reasignar(b, m);
			}

			m.IdObjeto = u.Id = SiguienteId++;                                                    // 0xc8 = FUN_0045471e
			if (dueno < 8)                                                                        // 0xd4 = FUN_00419b1f
				u.Xp.AplicarComandante(comandante[dueno], Datos.Unidades.Dominio[tipo], Unidad.Armada(tipo));
			Registro504[dueno & 7] |= 0x20;                                                       // 0x12c(0x20) = FUN_00454a24
			Unidades.Add(u);
			Tierra.Insert(System.Math.Min(1, Tierra.Count), u);
			Objetos[u.Id] = m;
			return u;
		}

		// la parte de FUN_0040baae con explota: demolición, bolsa de esperas, humo, fragmentos y cráteres
		void Explotar(Unidades.Edificio e)
		{
			int n = e.Huella, w = Mundo.Ancho * 24, h = Mundo.Alto * 24;

			var id = (byte)OpenArsenal.Motor.Unidades.Edificio.IdDemolicion(e.Tipo, e.Variante);
			short cx = Efectos.Efecto.Envolver((short)(n * 12 + e.X * 24), w), cy = Efectos.Efecto.Envolver((short)(n * 12 + e.Y * 24), h);
			Efectos.Efecto.Crear(EfectosGlobales, id, 1, cx, cy, 1, 0x40, (byte)e.Dueno, w, h);
			Efectos.Efecto.Crear(EfectosGlobales, (byte)(id + 1), 1, cx, cy, 3, 0x40, (byte)e.Dueno, w, h);
			var bolsa = Enumerable.Range(0, n * n).Select(k => k % n).ToList();
			var (humo, a, b) = n < 4 ? (4, 2, 3) : (3, 1, 2);
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
				{
					var (x, y) = Mundo.Envolver(e.X + i, e.Y + j);
					if (e.Objeto == null || Ocupacion.En(x | y << 8) != e.Objeto)
						continue;
					int px = (e.X + i) * 24 + 12, py = (e.Y + j) * 24 + 12;   // FUN_0047ae7d, sin envolver
					var k = Azar.Siguiente(bolsa.Count);
					var espera = bolsa[k] * 6;
					bolsa.RemoveAt(k);
					for (var q = 0; q < humo; q++)   // FUN_004464e7
					{
						var tipo = (byte)(0x78 + Crt.Siguiente(3));
						var dx = Crt.Siguiente(30) - 15;
						var dy = Crt.Siguiente(30) - 15;
						Efectos.Efecto.CrearDiferido(EfectosGlobales, tipo, 1, (short)(px + dx), (short)(py + dy), 4, 0x40, (ushort)(espera + 5 * q), 0, w, h);
					}

					foreach (var (cuantos, armaF) in new[] { (a, 0x32), (b, 0x33) })
						foreach (var f in Logica.Unidades.Proyectil.Fragmentos(Datos.Armas.Proyectil(armaF), cuantos, (short)px, (short)py, espera, Azar, EfectoProyectil,
							         w, h, Crt))
							Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = f, Arma = armaF, Espera = f.Dato });
					Craterizar(x, y);
				}
		}

		// FUN_0043d369(x, y, huella), tras destruir la mina: los edificios territoriales (0x64) de la zona (n + 12)² desde (x − 6, y − 6), en
		// fila mayor y sin repetir, liberan su huella (0x268(1)); se recalcula la erosión de cada celda de la zona (FUN_00432823) y se toma su
		// FOTO; 4 pasadas de bajar el terreno (FUN_004329fc; en roca, FUN_00432986: polvo 0x6f y 3 escombros del arma 0x32) sobre (n + 8)²
		// desde (x − 4, y − 4); en (n + 4)² desde (x − 2, y − 2) la foto toma el bit 0x800 si el tile ya bajado es suelo pleno 0x8f; se repone la
		// foto; y cada edificio de la lista, si cabe en su celda (0x2c4), vuelve a ocupar su huella (0x268(0)), si no se destruye sin explotar.
		void RestaurarZonaMina(int x, int y, int n)
		{
			terreno ??= new Logica.Terreno.TerrenoMutable(new MapaMundo(Mundo));
			int lado = n + 12, w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			var lista = new List<Unidades.Edificio>();
			for (var j = 0; j < lado; j++)
				for (var i = 0; i < lado; i++)
				{
					var (cx, cy) = Mundo.Envolver(x - 6 + i, y - 6 + j);
					if (Ocupacion.En(cx | cy << 8) is Quieto { EsUnidad: false } q && q.Tipo <= 10 && EdificiosPorId.TryGetValue(q.Id, out var b)
						&& !lista.Contains(b))
					{
						lista.Add(b);
						MarcarHuella(b, true);
					}
				}

			var foto = new ushort[lado * lado];
			for (var j = 0; j < lado; j++)
				for (var i = 0; i < lado; i++)
				{
					terreno.Marcar(x - 6 + i, y - 6 + j);
					foto[j * lado + i] = (ushort)Mundo.Celda(x - 6 + i, y - 6 + j);
				}

			for (var pasada = 0; pasada < 4; pasada++)
				for (var j = 0; j < n + 8; j++)
					for (var i = 0; i < n + 8; i++)
						BajarTerreno(x - 4 + i, y - 4 + j);

			for (var j = 0; j < n + 4; j++)
				for (var i = 0; i < n + 4; i++)
				{
					ref var c = ref foto[(j + 4) * lado + i + 4];
					c = (ushort)((Mundo.Celda(x - 2 + i, y - 2 + j) & 0xff) == 0x8f ? c | 0x800 : c & 0xf7ff);
				}

			for (var j = 0; j < lado; j++)
				for (var i = 0; i < lado; i++)
					Mundo.PonerCelda(x - 6 + i, y - 6 + j, foto[j * lado + i]);
			foreach (var b in lista)
				if (Cabe(b))
					MarcarHuella(b, false);
				else
					Destruir(b, false);
		}

		// 0x268 = FUN_0040a181: huella construible (liberar) o no (ocupar), salvo plataforma y mina
		void MarcarHuella(Unidades.Edificio e, bool liberar) =>
			Logica.Construccion.Colocacion.MarcarHuella(e.Tipo is 11 or 12, e.Huella, liberar, (i, j) => Mundo.Tile(e.X + i, e.Y + j),
				(i, j, libre) => Mundo.PonerCelda(e.X + i, e.Y + j, libre ? Mundo.Celda(e.X + i, e.Y + j) | 0x800 : Mundo.Celda(e.X + i, e.Y + j) & ~0x800));

		// 0x2c4 en su propia celda: tierra FUN_0040a5b5 = todo el cuadrado con 0x800; astillero/refinería FUN_0040ca08 = vuelve a calcular su
		// variante (FUN_0040c87f, la guarda en +0x4c) y el lado del agua con tiles de costa, el resto con 0x800; variante 255, no cabe
		bool Cabe(Unidades.Edificio e)
		{
			int n = e.Huella;
			if (e.Tipo is not (3 or 5))
			{
				for (var j = 0; j < n; j++)
					for (var i = 0; i < n; i++)
						if ((Mundo.Celda(e.X + i, e.Y + j) & 0x800) == 0)
							return false;
				return true;
			}

			e.Variante = (byte)Logica.Construccion.Colocacion.Variante(new MapaColocacion(Mundo), e.X, e.Y, n);
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
				{
					var agua = e.Variante switch { 0 => j == 0, 1 => i == 0, 2 => j == n - 1, 3 => i == n - 1, _ => false };
					if (e.Variante > 3)
						return false;
					var c = Mundo.Celda(e.X + i, e.Y + j);
					if (agua ? !Logica.Construccion.Colocacion.EsCosta(c & 0xff) : (c & 0x800) == 0)
						return false;
				}

			return true;
		}

		sealed class MapaColocacion : Logica.Construccion.IMapaColocacion
		{
			readonly Mundo m;
			public MapaColocacion(Mundo m) => this.m = m;
			public int Tile(int x, int y) => m.Celda(x, y) & 0xff;
			public bool Libre(int x, int y) => true;
		}

		// 0x32c = FUN_0040ba61: 0x268(1) devuelve la huella construible (FUN_0040a181), 0x264(0) quita 0x100 a las celdas de su máscara
		// (FUN_0040a0d5), 0x31c y 0x22c (FUN_00455c8d) quitan sus partes, 0x328 libera sus celdas de ocupación (FUN_0040b9f6), 0x2a0 (nada salvo búnker,
		// rotonda y mina) y 0x2a4 re-inunda el territorio (FUN_0040aae1)
		void Desmontar(Unidades.Edificio e)
		{
			int n = e.Huella;
			MarcarHuella(e, true);
			var mascara = Datos.Edificios.Mascara(e.Tipo, e.Variante);
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
					if (mascara[j * n + i] != 0)
						Mundo.PonerCelda(e.X + i, e.Y + j, Mundo.Celda(e.X + i, e.Y + j) & 0xfeff);
			e.Partes.Clear();
			if (e.Tipo == 12)   // 0x2a0 de la mina = FUN_0040e0c1: su huella al tile 0xcf
				for (var j = 0; j < n; j++)
					for (var i = 0; i < n; i++)
						Mundo.PonerCelda(e.X + i, e.Y + j, (Mundo.Celda(e.X + i, e.Y + j) & 0xff00) | 0xcf);
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
				{
					var (x, y) = Mundo.Envolver(e.X + i, e.Y + j);
					if (e.Objeto != null && Ocupacion.En(x | y << 8) == e.Objeto)
						Ocupacion.Quitar(x | y << 8, e.Objeto);
				}

			ReinundarTerritorio(e);
		}

		// 0x2a4 = FUN_0040aae1 (tipos territoriales 0–10, sin re-inundación pendiente +0x30 & 0x400000): si su huella pisa territorio de otro
		// dueño < 8 (0x2b0 = FUN_0040a7ce) queda pendiente; si no, borra el territorio de la zona −6…huella+5 desde su esquina y lo re-inunda
		// desde los edificios territoriales que ocupan la zona −14…huella+12 (FUN_0040aa46: el ocupante, o el edificio del enlace 4 de una
		// defensa montada), en fila mayor y sin repetir, salvo los que tienen la re-inundación pendiente; al final, esos pendientes cuya huella
		// ya no pisa a otros la pierden.
		// el edificio que se activa es su propia fuente aunque aún no esté en la lista (el exe lo halla por su celda: FUN_0040aa46)
		void ReinundarTerritorio(Unidades.Edificio e)
		{
			if (e.Tipo > 10 || (e.Banderas & 0x400000) != 0)
				return;
			if (!HuellaPropia(e))
			{
				e.Banderas |= 0x400000;
				return;
			}

			e.Banderas &= ~0x400000u;
			int n = e.Huella;
			var fuentes = new List<Unidades.Edificio>();
			for (var j = -14; j < n + 13; j++)
				for (var i = -14; i < n + 13; i++)
				{
					var (x, y) = Mundo.Envolver(e.X + i, e.Y + j);
					var f = Ocupacion.En(x | y << 8) switch
					{
						Quieto { EsUnidad: false } q when q.Tipo <= 10 && (ReferenceEquals(e.Objeto, q) ? e : q.Id != 0 && EdificiosPorId.TryGetValue(q.Id, out var b) ? b : Edificios.FirstOrDefault(z => ReferenceEquals(z.Objeto, q)) ?? (EdificiosPorId.TryGetValue(q.Id, out var b0) ? b0 : null) ?? (edificioDeObjeto.TryGetValue(q, out var bh) ? bh : null)) is { } fb => fb,
						Quieto { EsUnidad: true } q when q.Tipo is >= 39 and <= 43 && enlacesArchivo.TryGetValue(q.Id, out var l)
							&& l.FindIndex(r => r.Rol == 4) is var k && k >= 0 && EdificiosPorId.TryGetValue(l[k].Id, out var b) => b,
						{ } ocupante when FuenteDeDefensaProducida(ocupante) is { } fp => fp,
						_ => null,
					};
					if (f != null && !fuentes.Contains(f))
						fuentes.Add(f);
				}

			Territorio.Reinundar(fuentes.Where(f => (f.Banderas & 0x400000) == 0).Select(f => (f.Dueno, f.X, f.Y, f.Huella)), 6,
				(x, y) => Logica.Terreno.TerrenoMutable.Banda(Mundo.Celda(x, y) & 0xff), (e.X - 6, e.Y - 6, e.X + n + 5, e.Y + n + 5));
			foreach (var f in fuentes)
				if ((f.Banderas & 0x400000) != 0 && HuellaPropia(f))
					f.Banderas &= ~0x400000u;
		}

		/// <summary>FUN_0040aa46 con una defensa montada producida (una unidad 39–43 que corre en el Motor): su enlace 4 (el edificio que la monta).</summary>
		Unidades.Edificio FuenteDeDefensaProducida(object ocupante) =>
			UnidadDe(ocupante) is { } ud && Unidad.Defensa(ud.Tipo)
				? ud.Trabajos.Enlace<object>(4) switch { Unidades.Edificio e => e, Quieto qe when EdificiosPorId.TryGetValue(qe.Id, out var eq) => eq, _ => null }
				: null;

		// 0x2b0 = FUN_0040a7ce: ninguna celda de su huella es territorio de OTRO dueño < 8
		bool HuellaPropia(Unidades.Edificio e)
		{
			for (var j = 0; j < e.Huella; j++)
				for (var i = 0; i < e.Huella; i++)
					if (Territorio.Dueno(e.X + i, e.Y + j) is var d && d >= 0 && d < 8 && d != e.Dueno)
						return false;
			return true;
		}

		Unidad UnidadDe(object o) => o switch
		{
			Movil mv => Unidades.Find(x => x.Movil == mv) ?? Camiones.Find(c => c.Movil == mv)?.Cuerpo,
			Camion c => c.Cuerpo,
			_ => o as Unidad,
		};
	}
}
