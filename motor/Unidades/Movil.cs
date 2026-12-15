using System;
using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Logica.Unidades;
using OpenArsenal.Motor.Rutas;

namespace OpenArsenal.Motor.Unidades
{
	// MOVIMIENTO DE UNA UNIDAD DE TIERRA (cadena de vslots de GroundObj; docs/diseno-juego.md §Movimiento). Campos con su offset del exe.
	// Por tick: Seguir (UnitFollowPath FUN_0042cf64, lo llama el trabajo de mover) y luego Tick (tick de tierra FUN_0042ca59).
	public sealed class Movil : IOcupante
	{
		[Flags]
		public enum Estado
		{
			Desplazandose = 0x10000,    // entre dos celdas (0x3bc)
			Girando = 0x20000,          // esperando alinear el rumbo (0x384)
			YendoAMeta = 0x100000,      // Bresenham cargado hacia +0x48
			CambioDeCelda = 0x200000,   // este tick cambió de celda
			Bloqueado = 0x400000,       // la celda siguiente estaba ocupada
			Inmovil = 0x100,            // sin combustible (FUN_0045480a); dura mientras la palabra +0x22 tenga 0x100
			SinCombustible = 0x4000,    // se acabó el combustible al centrarse en una celda (0x3bc)
			Salida1 = 0x200, Salida2 = 0x400,
			SinHueco = 0x800000,        // al apartarse no encontró celda libre (0x3c4)
			Empujado = 0x1000000,       // otra unidad quiere su celda (0x18c); dura hasta el final del tick
			Ocioso = 0x2000000,         // en ocio (0x480): responde a los empujes
			EsperaFerry = 0x8000000,    // +0x33 & 8: espera un transporte junto al muelle (SetFerry, FUN_0042d4aa)
		}

		public enum Seguimiento { Fallo = 0, Llego = 1, Ocupado = 2, Esperando = 3, NuevaMeta = 4 }

		public readonly int Tipo;
		public int Celda, Siguiente, Meta, Destino;               // +0x34, +0x5c, +0x48, +0x5e (x | y << 8)
		public int Px, Py;                                        // posición en píxeles (+0x10/+0x12)
		public int Rumbo, RumboDeseado, EsperaGiro;               // +0x4d, +0x4c, +0x4e
		public int Combustible;                                   // +0x52
		public Estado Banderas;                                   // +0x30
		public EstadoObjeto Palabras;                             // +0x20 / +0x22
		public readonly List<int> Puntos = new();                 // +0x6c
		int sx, sy, ax, ay, error;                                // +0x4a, +0x4b, +0x60, +0x61, +0x58
		int dirX, dirY, vx, vy, restoX, restoY, esperaBloqueo;    // +0x64/65, +0x62/63, +0x66/67, +0x69

		readonly Mundo mundo;
		public Mundo Mundo => mundo;
		readonly Ocupacion ocupacion;
		readonly Buscador buscador;
		int Velocidad => Datos.Unidades.Velocidad[Tipo];
		public int VelocidadTabla => Velocidad;   // +0x6f del objeto (la fábrica lo deja con la velocidad de la tabla)

		/// <param name="ocupar">ponerse en la rejilla de ocupación (FUN_0042c37a solo lo hace si la celda está libre)</param>
		public Movil(Mundo mundo, Ocupacion ocupacion, int tipo, int x, int y, int rumbo = 0, int combustible = 0, bool ocupar = true)
		{
			this.mundo = mundo;
			this.ocupacion = ocupacion;
			Tipo = tipo;
			Celda = Siguiente = Meta = Destino = x | y << 8;
			Px = x * 24 + 12;
			Py = y * 24 + 12;
			Rumbo = RumboDeseado = rumbo;
			Combustible = combustible;
			buscador = new Buscador(mundo.Ancho, mundo.Alto, (cx, cy) => mundo.Pasable(tipo, cx, cy));
			if (ocupar)
				ocupacion.Poner(Celda, this);
		}

		static int X(int c) => c & 0xff;
		static int Y(int c) => (c >> 8) & 0xff;

		// celda + dirección, envuelta (FUN_0043111c / FUN_00431140)
		int Vecina()
		{
			var (x, y) = mundo.Envolver(X(Celda) + dirX, Y(Celda) + dirY);
			return x | y << 8;
		}

		int Delta(int desde, int hasta, int tam)
		{
			var d = hasta - desde;
			return d > tam / 2 ? d - tam : d < -(tam / 2) ? d + tam : d;
		}

		// FUN_0042c105 (vslot 0x29c): borra la lista, guarda el destino (+0x5e) AUNQUE no haya tramo, y pide el tramo desde +0x5c.
		// La orden del jugador (FUN_0042c5cb) es esto mismo + el aviso 0x366 si falla.
		public bool Mover(int destino)
		{
			Destino = destino;
			return RePedir();
		}

		/// <summary>FUN_0045aff1 con la locomoción de esta unidad: el tramo de <paramref name="origen"/> a <paramref name="destino"/>.</summary>
		public (bool Ok, System.Collections.Generic.List<int> Puntos) Tramo(int origen, int destino) => buscador.Tramo(origen, destino);

		/// <summary>El tramo de la orden del jugador (FUN_0042c5cb con FUN_0045aff1): pide el tramo desde +0x5c a la celda; con él, destino
		/// (+0x5e) = la celda; sin él, la lista queda vacía y el destino no cambia.</summary>
		public bool PedirTramo(int celda)
		{
			Puntos.Clear();
			var (ok, puntos) = buscador.Tramo(Siguiente, celda);
			if (!ok)
				return false;
			Puntos.AddRange(puntos);
			Destino = celda;
			return true;
		}

		// vslot 0x3d4 = FUN_0042ce37 (la re-ruta del bloqueo FUN_0042ce67): con la 0x3d0 encendida pide el tramo al destino +0x5e (0x29c) y
		// la apaga
		bool ReRuta()
		{
			MarcarVecinas(true);
			var ok = RePedir();
			MarcarVecinas(false);
			return ok;
		}

		// vslot 0x29c = FUN_0042c105 hacia el destino +0x5e: el tramo sin marcas
		// FUN_0042c105: un destino fuera del mundo (x ≥ ancho o y ≥ alto: el HQ ausente 0xFFFF) no pide ruta y falla sin tocar la que hubiera
		bool RePedir()
		{
			if (X(Destino) >= mundo.Ancho || Y(Destino) >= mundo.Alto)
				return false;
			Puntos.Clear();
			var (ok, puntos) = buscador.Tramo(Siguiente, Destino);
			if (ok)
				Puntos.AddRange(puntos);
			return ok;
		}

		// vslot 0x3d0 = FUN_0042cd9d: las 24 celdas del anillo de la espiral (DAT_004c9978, índices 1–24) alrededor de +0x5c ocupadas por una
		// reserva o por una unidad (0x24) que no sea defensa (0x40) llevan (FUN_00430e46) o pierden (FUN_00430f08) el bit 0x100 de su
		// palabra de terreno: el tile sale del conjunto transitable y el tramo las rodea
		// La del sumergido = FUN_00470e90: solo las 8 primeras del anillo (índices 1–8) que ocupa otro sumergido (FUN_00470f1e).
		/// <summary>FUN_00470e90 sobre la celda <paramref name="siguiente"/>: las 8 primeras del anillo que ocupa otro sumergido ponen (o quitan) 0x100 en su palabra.</summary>
		public static void MarcarVecinasSumergido(Mundo mundo, int siguiente, Func<int, (IOcupante Otro, int Meta)?> sumergidoEn, bool poner)
		{
			for (var i = 1; i <= 8; i++)
			{
				var (x, y) = mundo.Envolver((siguiente & 0xff) + Logica.Terreno.Espiral.Celdas[i].X, (siguiente >> 8) + Logica.Terreno.Espiral.Celdas[i].Y);
				if (sumergidoEn(x | y << 8) != null)
					mundo.PonerCelda(x, y, poner ? mundo.Celda(x, y) | 0x100 : mundo.Celda(x, y) & 0xfeff);
			}
		}

		void MarcarVecinas(bool poner)
		{
			if (SumergidoEn != null)
			{
				MarcarVecinasSumergido(mundo, Siguiente, SumergidoEn, poner);
				return;
			}
			for (var i = 1; i <= 24; i++)
			{
				var (x, y) = mundo.Envolver((Siguiente & 0xff) + Logica.Terreno.Espiral.Celdas[i].X, (Siguiente >> 8) + Logica.Terreno.Espiral.Celdas[i].Y);
				var c = x | y << 8;
				var o = ocupacion.En(c);
				var tipo = o switch { Movil m => m.Tipo, Quieto q => q.Tipo, _ => -1 };
				if (!ocupacion.EsReserva(c) && !(o is IOcupante { EsUnidad: true } && !Unidad.SinNombre(tipo)))
					continue;
				mundo.PonerCelda(x, y, poner ? mundo.Celda(x, y) | 0x100 : mundo.Celda(x, y) & 0xfeff);
			}
		}

		/// <summary>Estado de movimiento de una unidad de tierra leída de un escenario o partida (FUN_0041b1be + FUN_0042c2ce).</summary>
		/// <param name="ocupar">ponerse en la rejilla de ocupación (las que están adentro de algo no la ocupan)</param>
		public static Movil Restaurar(Mundo mundo, Ocupacion ocupacion, Archivos.Unidad u, bool ocupar = true)
		{
			var m = new Movil(mundo, ocupacion, u.Tipo, u.X, u.Y, u.B4c[1], u.Combustible, ocupar);
			m.Px = u.Px;
			m.Py = u.Py;
			m.Banderas = (Estado)u.Banderas;
			m.Palabras = new EstadoObjeto { Actual = u.Palabra20, Anterior = u.Palabra22 };
			m.Meta = u.U48;
			m.sx = (sbyte)(u.U4a & 0xff);
			m.sy = (sbyte)(u.U4a >> 8);
			m.RumboDeseado = u.B4c[0];
			m.EsperaGiro = u.B4c[2];
			m.error = (short)u.U58;
			var v = u.Vehiculo;
			if (v == null)
			{
				if (u.Tipo is >= 39 and <= 43)
					m.Destino = 0;   // la defensa (fábrica FUN_00417936) no tiene vehículo: su +0x5e queda en 0
				return m;   // sin la parte de vehículo (aviones en vuelo, defensas)
			}
			m.Siguiente = v[0];
			m.Destino = v[1];
			m.ax = v[2] & 0xff;
			m.ay = v[2] >> 8;
			m.vx = (sbyte)(v[3] & 0xff);
			m.vy = (sbyte)(v[3] >> 8);
			m.dirX = (sbyte)(v[4] & 0xff);
			m.dirY = (sbyte)(v[4] >> 8);
			m.restoX = (sbyte)(v[5] & 0xff);
			m.restoY = (sbyte)(v[5] >> 8);
			m.Campo68 = u.B68;
			m.esperaBloqueo = u.B69;
			m.Puntos.AddRange(u.Ruta.Select(c => (int)c));
			return m;
		}

		public int Campo68;                                       // +0x68: dirección (0–7) del último empuje

		/// <summary>Movimiento del SUBMARINO SUMERGIDO (44): no nulo = sus vslots 0x3bc/0x3b8/0x3c4/0x3c8/0x3dc; da el sumergido de una celda
		/// (FUN_00470f1e) y su meta (+0x48).</summary>
		public Func<int, (IOcupante Otro, int Meta)?> SumergidoEn;

		/// <summary>FUN_0046fe6f: el estado de movimiento del objeto que reemplaza (meta +0x48 = su +0x5c, +0x69 = 0, sin la lista de puntos
		/// +0x6c; las banderas las fija quien llama).</summary>
		public void CopiarDe(Movil o)
		{
			(Celda, Siguiente, Meta, Destino, Px, Py) = (o.Celda, o.Siguiente, o.Siguiente, o.Destino, o.Px, o.Py);
			(Rumbo, RumboDeseado, EsperaGiro, Combustible, Palabras, Campo68) = (o.Rumbo, o.RumboDeseado, o.EsperaGiro, o.Combustible, o.Palabras, o.Campo68);
			(sx, sy, ax, ay, error, dirX, dirY, vx, vy, restoX, restoY) = (o.sx, o.sy, o.ax, o.ay, o.error, o.dirX, o.dirY, o.vx, o.vy, o.restoX, o.restoY);
			esperaBloqueo = 0;
			Puntos.Clear();
		}
		public int DirX => dirX;                                  // +0x64: paso x del tramo en curso
		public int DirY => dirY;                                  // +0x65: paso y del tramo en curso

		/// <summary>Estado completo del movimiento (para la partida guardada).</summary>
		public int[] Exportar() => new[]
		{
			Celda, Siguiente, Meta, Destino, Px, Py, Rumbo, RumboDeseado, EsperaGiro, Combustible, (int)Banderas, Palabras.Actual,
			Palabras.Anterior, sx, sy, ax, ay, error, dirX, dirY, vx, vy, restoX, restoY, esperaBloqueo, Campo68, Dueno,
		};

		public void Importar(int[] e, IEnumerable<int> puntos)
		{
			(Celda, Siguiente, Meta, Destino, Px, Py, Rumbo, RumboDeseado, EsperaGiro, Combustible) =
				(e[0], e[1], e[2], e[3], e[4], e[5], e[6], e[7], e[8], e[9]);
			Banderas = (Estado)e[10];
			Palabras = new EstadoObjeto { Actual = (ushort)e[11], Anterior = (ushort)e[12] };
			(sx, sy, ax, ay, error, dirX, dirY, vx, vy, restoX, restoY, esperaBloqueo, Campo68, Dueno) =
				(e[13], e[14], e[15], e[16], e[17], e[18], e[19], e[20], e[21], e[22], e[23], e[24], e[25], e[26]);
			Puntos.Clear();
			Puntos.AddRange(puntos);
		}
		public int Dueno { get; set; }                            // +0x1c
		public uint IdObjeto;                                     // +0x2c
		public bool EsUnidad => true;
		public int BanderasObjeto => (int)Banderas;

		/// <summary>vslot 0xe0 (FUN_00411a22): ¿en guerra con el dueño de la otra unidad?</summary>
		public Func<IOcupante, bool> EnGuerra = _ => false;

		// 0x4bb370: por dirección de empuje (0–7), 8 vecinas (dx, dy, dirección) en orden de preferencia
		static readonly (int Dx, int Dy, int Dir)[] Vecinas =
		{
			(-1, -1, 1), (-1, 1, 7), (0, -1, 2), (0, 1, 6), (1, -1, 3), (1, 1, 5), (-1, 0, 0), (1, 0, 4),
			(0, -1, 2), (-1, 0, 0), (1, -1, 3), (-1, 1, 7), (1, 0, 4), (0, 1, 6), (-1, -1, 1), (1, 1, 5),
			(1, -1, 3), (-1, -1, 1), (1, 0, 4), (-1, 0, 0), (1, 1, 5), (-1, 1, 7), (0, -1, 2), (0, 1, 6),
			(1, 0, 4), (0, -1, 2), (1, 1, 5), (-1, -1, 1), (0, 1, 6), (-1, 0, 0), (1, -1, 3), (-1, 1, 7),
			(1, 1, 5), (1, -1, 3), (0, 1, 6), (0, -1, 2), (-1, 1, 7), (-1, -1, 1), (1, 0, 4), (-1, 0, 0),
			(0, 1, 6), (1, 0, 4), (-1, 1, 7), (1, -1, 3), (-1, 0, 0), (0, -1, 2), (1, 1, 5), (-1, -1, 1),
			(-1, 1, 7), (1, 1, 5), (-1, 0, 0), (1, 0, 4), (-1, -1, 1), (1, -1, 3), (0, 1, 6), (0, -1, 2),
			(-1, 0, 0), (0, 1, 6), (-1, -1, 1), (1, 1, 5), (0, -1, 2), (1, 0, 4), (-1, 1, 7), (1, -1, 3),
		};

		int CeldaMas(int dx, int dy)
		{
			var (x, y) = mundo.Envolver(X(Celda) + dx, Y(Celda) + dy);
			return x | y << 8;
		}

		/// <summary>vslot 0x18c = FUN_0042c79c: si está quieta (sin 0x1110000), queda empujada hacia <paramref name="dir"/>.</summary>
		public void Empujar(int dir)
		{
			if (Tipo is >= 39 and <= 43 || ((int)Banderas & 0x1110000) != 0)   // las defensas 39–43 usan FUN_00401f71 (no hace nada)
				return;
			Banderas |= Estado.Empujado;
			Campo68 = dir;
		}

		// vslot 0x3c8 = FUN_0042cc50: empujada, se aparta a una vecina (0x3c4); si no hay, empuja a su vez a las vecinas no enemigas
		// (las 7 primeras de su fila de empuje)
		void ResponderEmpuje()
		{
			if ((Banderas & Estado.Empujado) == 0)
			{
				Banderas &= ~Estado.SinHueco;
				return;
			}

			if (Apartarse(Rumbo >> 1))
				return;
			if (SumergidoEn != null)   // 0x3c8 del sumergido = FUN_00470df8: empuja a los sumergidos propios quietos (+0x32 & 0x151) de su fila
			{
				for (var k = 0; k < 7; k++)
				{
					var (dx, dy, dir) = Vecinas[Campo68 * 8 + k];
					if (SumergidoEn(CeldaMas(dx, dy)) is { } s && s.Otro.Dueno == Dueno && (s.Otro.BanderasObjeto >> 16 & 0x151) == 0)
						s.Otro.Empujar(dir);
				}

				return;
			}

			for (var k = 0; k < 7; k++)
			{
				var (dx, dy, dir) = Vecinas[Campo68 * 8 + k];
				if (ocupacion.En(CeldaMas(dx, dy)) is IOcupante m && m.EsUnidad && !EnGuerra(m) && (m.BanderasObjeto & 0x1514100) == 0)
					m.Empujar(dir);
			}
		}

		// vslot 0x3c4 = FUN_0042cbb3: primera vecina (fila del rumbo) transitable y libre → se mueve a ella (0x3c0)
		bool Apartarse(int fila)
		{
			for (var k = 0; k < 8; k++)
			{
				var (dx, dy, _) = Vecinas[fila * 8 + k];
				var c = CeldaMas(dx, dy);
				if (SumergidoEn != null ? mundo.Pasable(44, X(c), Y(c)) && SumergidoEn(c) == null   // 0x3c4 del sumergido = FUN_00470d50
					    : mundo.Pasable(Tipo, X(c), Y(c)) && ocupacion.Libre(c))
				{
					MoverAVecina(dx, dy);
					Banderas &= ~Estado.SinHueco;
					return true;
				}
			}

			Banderas |= Estado.SinHueco;
			return false;
		}

		// vslot 0x3c0 = FUN_0042cb54: sin 0x4100, meta = la vecina, rumbo hacia ella (0x3ac), entrar (0x3b8) y YendoAMeta | Girando
		void MoverAVecina(int dx, int dy)
		{
			if (((int)Banderas & 0x4100) != 0)
				return;
			dirX = dx;
			dirY = dy;
			Meta = CeldaMas(dx, dy);
			var bits = (dirX > 0 ? 8 : dirX < 0 ? 2 : 0) | (dirY > 0 ? 4 : dirY < 0 ? 1 : 0);
			RumboDeseado = 2 * Buscador.DireccionDeBits(bits);
			EsperaGiro = 0;
			Entrar();
			Banderas |= Estado.YendoAMeta | Estado.Girando;
		}

		/// <summary>Tick de la entrada a un edificio (+0x30 &amp; 0x400 = FUN_0042da50), si lo hay.</summary>
		public Action EntrarTick;

		/// <summary>FUN_0042e563 al llegar a la entrada: meta (+0x48) y destino (+0x5e) = la celda interior, paso por tick (+0x62/+0x63) = el
		/// signo de la diferencia toroidal (FUN_004311b7 / FUN_004311e9), rumbo deseado por la tabla 0x4bb5b0 y +0x32 |= 2 (Girando).</summary>
		public void ApuntarA(int celda)
		{
			Meta = Destino = celda;
			vx = Math.Sign(Delta(X(Celda), X(celda), mundo.Ancho));
			vy = Math.Sign(Delta(Y(Celda), Y(celda), mundo.Alto));
			var bits = (vx > 0 ? 8 : vx < 0 ? 2 : 0) | (vy > 0 ? 4 : vy < 0 ? 1 : 0);
			RumboDeseado = 2 * Buscador.DireccionDeBits(bits);
			Banderas |= Estado.Girando;
		}

		/// <summary>FUN_0042e4ca: suelta su celda (FUN_00455e85 a 0), +0x4e = distancia a la meta × 24 y la celda y la siguiente pasan a la
		/// meta.</summary>
		public void PasarALaMeta()
		{
			ocupacion.Quitar(Celda, this);
			EsperaGiro = (byte)(mundo.Distancia(X(Celda), Y(Celda), X(Meta), Y(Meta)) * 0x18);
			Celda = Siguiente = Meta;
		}

		/// <summary>FUN_0046fb8b con el paso +0x62/+0x63: los píxeles avanzan un paso y se envuelven (FUN_0047ae58); +0x4e − 1.</summary>
		public void PasoDeEntrada()
		{
			EsperaGiro--;
			Px = EnvolverPx(Px + vx, mundo.Ancho * 24);
			Py = EnvolverPx(Py + vy, mundo.Alto * 24);
		}

		// FUN_0042c040 (vslot 0x39c): suelta la espera de bloqueo, quita YendoAMeta y Bloqueado, meta y destino = la celda siguiente, y
		// borra la lista de puntos.
		public void Detener()
		{
			esperaBloqueo = 0;
			Banderas &= ~(Estado.YendoAMeta | Estado.Bloqueado);
			Meta = Destino = Siguiente;
			Puntos.Clear();
		}

		// UnitFollowPath (FUN_0042cf64); la del sumergido (0x3dc = FUN_00470f0a) da Esperando con +0x33 |= 8 cuando falla
		public Seguimiento Seguir()
		{
			var r = SeguirRuta();
			if (SumergidoEn == null || r != Seguimiento.Fallo)
				return r;
			Banderas |= Estado.EsperaFerry;
			return Seguimiento.Esperando;
		}

		Seguimiento SeguirRuta()
		{
			if ((Banderas & (Estado.Desplazandose | Estado.Girando | Estado.SinCombustible | Estado.Salida1 | Estado.Salida2 |
			                 Estado.Inmovil)) != 0)
				return Seguimiento.Ocupado;
			if ((Banderas & Estado.Bloqueado) != 0 || esperaBloqueo != 0)
			{
				if (!CeldaSiguiente())
					return Seguimiento.Esperando;
			}
			else if ((Banderas & Estado.YendoAMeta) != 0)
				return Seguimiento.Ocupado;

			do
			{
				if (Puntos.Count == 0)
				{
					if (Celda == Destino)
						return Seguimiento.Llego;
					if (!RePedir())
						return Seguimiento.Fallo;
				}

				Meta = Puntos[0];
				Puntos.RemoveAt(0);
			}
			while (Meta == Celda);

			CargarMeta();
			return Seguimiento.NuevaMeta;
		}

		// vslot 0x3a8 = FUN_0042c63b: Bresenham de +0x5c a la meta
		void CargarMeta()
		{
			var dx = Delta(X(Siguiente), X(Meta), mundo.Ancho);
			var dy = Delta(Y(Siguiente), Y(Meta), mundo.Alto);
			sx = dx < 1 ? -1 : 1;
			sy = dy < 1 ? -1 : 1;
			ax = Math.Abs(dx);
			ay = Math.Abs(dy);
			error = ay < ax ? ay * 2 - ax : ax * 2 - ay;
			dirX = dirY = 0;
			Banderas = (Banderas & ~(Estado)0x2c00000) | Estado.YendoAMeta;   // & 0xfd3fffff | 0x100000
		}

		/// <summary>+0x48 = la meta y vslot 0x3a8 (Bresenham desde +0x5c).</summary>
		public void ApuntarMeta(int meta)
		{
			Meta = meta;
			CargarMeta();
		}

		// vslot 0x3b0 = FUN_0042c715: un paso de Bresenham → dirección; luego 0x3ac = FUN_0042c6de: rumbo deseado
		void PasoBresenham()
		{
			if (ay < ax)
			{
				dirX = sx;
				if (error < 0)
				{
					dirY = 0;
					error += ay * 2;
				}
				else
				{
					error += (ay - ax) * 2;
					dirY = sy;
				}
			}
			else
			{
				dirY = sy;
				if (error < 0)
				{
					dirX = 0;
					error += ax * 2;
				}
				else
				{
					error += (ax - ay) * 2;
					dirX = sx;
				}
			}

			var bits = (dirX > 0 ? 8 : dirX < 0 ? 2 : 0) | (dirY > 0 ? 4 : dirY < 0 ? 1 : 0);
			RumboDeseado = 2 * Buscador.DireccionDeBits(bits);
			EsperaGiro = 0;
		}

		// vslot 0x384 = FUN_0041adb3: un paso de rumbo cada "giro" ticks
		void Girar()
		{
			if (EsperaGiro == 0)
			{
				var r = Rumbo;
				if (!Logica.Unidades.Rumbo.Paso(ref r, RumboDeseado))
				{
					Banderas &= ~Estado.Girando;
					return;
				}

				Rumbo = r;
				Banderas |= Estado.Girando;
				EsperaGiro = Datos.Unidades.Giro[Tipo];
			}
			else
				EsperaGiro--;
		}

		// vslot 0x3b8 = FUN_0042c7ee: reservar la celda siguiente y arrancar el desplazamiento
		void Entrar()
		{
			var siguiente = Vecina();
			if (SumergidoEn != null)   // 0x3b8 del sumergido = FUN_00470b8f: solo lo detiene un sumergido con su misma meta (al propio, lo empuja)
			{
				if (SumergidoEn(siguiente) is { } s && (byte)s.Meta == (byte)Meta && (byte)(s.Meta >> 8) == (byte)(Meta >> 8))
				{
					if (s.Otro.Dueno == Dueno)
						s.Otro.Empujar(Rumbo >> 1);
					vx = vy = 0;
					Banderas = (Banderas & ~Estado.Desplazandose) | Estado.Bloqueado;
					return;
				}

				vx = dirX * Velocidad;
				vy = dirY * Velocidad;
				restoX = dirX * 24;
				restoY = dirY * 24;
				Siguiente = siguiente;
				Banderas = (Banderas & ~(Estado.Bloqueado | Estado.SinHueco)) | Estado.Desplazandose;
				return;
			}

			if (ocupacion.Ocupada(siguiente, this))
			{
				// empuja a la unidad que no es enemiga o, si quien entra es el bulldozer (vslot 0x5c = 1 solo en el tipo 0), a cualquiera
				if (ocupacion.En(siguiente) is IOcupante m && m != this && m.EsUnidad && (!EnGuerra(m) || Tipo == 0))
					m.Empujar(Rumbo >> 1);
				vx = vy = 0;
				Banderas = (Banderas & ~Estado.Desplazandose) | Estado.Bloqueado;
				return;
			}

			Siguiente = siguiente;
			ocupacion.Reservar(Siguiente);
			vx = dirX * Velocidad;
			vy = dirY * Velocidad;
			restoX = dirX * 24;
			restoY = dirY * 24;
			Banderas = (Banderas & ~Estado.Bloqueado) | Estado.Desplazandose;
		}

		// vslot 0x3bc = FUN_0042c8ff: avanzar en píxeles; a |resto| = 18 cambia de celda y, mientras no centra, suena su motor; al centrar, combustible y llegada a la meta
		void Desplazar()
		{
			if (SumergidoEn != null)   // 0x3bc del sumergido = FUN_00470c72: un paso cada dos ticks (+0x30 ^= 0x10000000) y sin la rejilla
			{
				Banderas ^= (Estado)0x10000000;
				if (((int)Banderas & 0x10000000) != 0)
					return;
			}

			restoY = (sbyte)(restoY - vy);
			restoX = (sbyte)(restoX - vx);
			Px = EnvolverPx(Px + vx, mundo.Ancho * 24);   // FUN_0046fb8b → FUN_0047ae58
			Py = EnvolverPx(Py + vy, mundo.Alto * 24);
			if (restoX != 0 || restoY != 0)
			{
				if (Math.Abs(restoX) == 18 || Math.Abs(restoY) == 18)
				{
					if (SumergidoEn == null)
						ocupacion.Quitar(Celda, this);
					Celda = Siguiente;
					if (SumergidoEn == null)
						ocupacion.Poner(Celda, this);
					mundo.Ver?.Invoke(X(Celda), Y(Celda), Tipo, Dueno, false);   // 0x190(0) (FUN_0042c8ff; el sumergido, FUN_00470c72)
					Banderas |= Estado.CambioDeCelda;
				}

				mundo.SonidoEn?.Invoke(Datos.Unidades.SonidoMov[Tipo], Celda, 0x14);   // 0x4b921a: el sonido de su motor (el del sumergido, DAT_004ba08a)
				return;
			}

			Banderas &= ~Estado.Desplazandose;
			var c = Combustible - 24 / Velocidad;
			if (c < 1)
			{
				Combustible = 0;
				Banderas |= Estado.SinCombustible;
			}
			else
				Combustible = c;
			if (Celda == Meta)
				Banderas &= ~Estado.YendoAMeta;
		}

		// FUN_0042ce67 (vslot 0x3d8): la celda siguiente sigue ocupada → espera 50 ticks y re-pide ruta
		// estorba: una reserva, un enemigo o una unidad que se mueve, está bloqueada o atiende otra cosa (0xc04700); una amiga quieta
		// no estorba (se le empuja al entrar)
		bool Estorba(int celda)
		{
			if (!ocupacion.Ocupada(celda, this))
				return false;
			return ocupacion.En(celda) is not IOcupante m || !m.EsUnidad || EnGuerra(m) || (m.BanderasObjeto & 0xc04700) != 0;
		}

		bool CeldaSiguiente()
		{
			if (esperaBloqueo == 0)
			{
				var siguiente = Vecina();
				if (Estorba(siguiente))
				{
					Puntos.Clear();
					Banderas &= ~(Estado.YendoAMeta | Estado.Bloqueado | Estado.SinHueco);
					if (siguiente != Destino && ReRuta())
						return true;
					Banderas |= Estado.Ocioso;
					esperaBloqueo = Movimiento.EsperaBloqueado;
				}

				return false;
			}

			if (--esperaBloqueo == 0)
			{
				Banderas &= ~(Estado.YendoAMeta | Estado.Bloqueado | Estado.SinHueco);
				return ReRuta();
			}

			Banderas |= Estado.Ocioso;
			return false;
		}

		/// <summary>El paso 0x438 sobre sí misma de las que reparten combustible (vslot 0x54: Gas Truck 2 y tanquero 19); null en las demás.</summary>
		public Action PasoReparte;

		// vslot 0x3e8 = FUN_0042df4e: si reparte combustible (0x54), antes el paso 0x438 sobre sí misma; con combustible quita SinCombustible;
		// sin él queda inmóvil (palabras |= 0x100, +0x30 |= 0x100)
		void SinCombustibleTick()
		{
			PasoReparte?.Invoke();
			var (_, quitaEspera, inmoviliza) = Repostaje.AlTerminarRepostaje(PasoReparte != null, Combustible);
			if (quitaEspera)
				Banderas &= ~Estado.SinCombustible;
			if (inmoviliza)
			{
				Palabras.Poner(0x100);
				Banderas |= Estado.Inmovil;
			}
		}

		/// <summary>Lo que la clase hace al final del tick de tierra (vslots 0x31c tiro y 0x328 barrido), antes de limpiar las banderas del
		/// tick; no corre en la rama de salida 0x200/0x400.</summary>
		public Action AlFinalDelTick;

		/// <summary>Edificio del que sale (rama 0x200; null = ya no existe).</summary>
		public Edificio SaliendoDe;
		/// <summary>El enlace 7 de la unidad (vslot 0x1f4(7)): el edificio del que sale; null si ya no está. Sin él, <see cref="SaliendoDe"/>.</summary>
		public Func<Edificio> EdificioDeSalida;
		/// <summary>FUN_0042db96 sin el edificio del enlace 7: la muerte de la unidad (vslot 0x244(1)).</summary>
		public Action MorirSinEdificio;

		/// <summary>Transporte del que sale (rama 0x200, desde la descarga FUN_00466ebe): sus palabras reciben la puerta 0x40.</summary>
		public Movil SaliendoDeTransporte;

		/// <summary>FUN_0042dc77 desde un transporte: como <see cref="SalirHacia(Edificio, int, int)"/>, con la puerta en sus palabras.</summary>
		public void SalirHacia(Movil transporte, int destino, int rumbo)
		{
			SalirHacia((Edificio)null, destino, rumbo);
			SaliendoDeTransporte = transporte;
		}

		/// <summary>El paso por tick de la entrada (+0x62/+0x63), lo fija quien la arma (el abordaje del ferry, FUN_0042d8eb).</summary>
		public void FijarPasoDeEntrada(int dx, int dy) => (vx, vy) = (dx, dy);

		/// <summary>FUN_00455e85(celda, 0): la rejilla de ocupación de su celda queda vacía.</summary>
		public void VaciarCelda() => ocupacion.Vaciar(Celda);

		/// <summary>Al terminar de salir (FUN_0042db96 con +0x4e = 0, tras quitar 0x200).</summary>
		public Action AlTerminarSalida;

		/// <summary>FUN_0042dc77, la parte del movimiento: sale hacia <paramref name="destino"/> (la celda de entrada del edificio) con +0x31 |= 2,
		/// rumbo +0x4c/+0x4d, meta +0x48/+0x5e, +0x4e = distancia × 24, dirección +0x62/+0x63 = signo del delta envuelto, y la celda +0x34/+0x5c
		/// pasa a ser el destino.</summary>
		public void SalirHacia(Edificio edificio, int destino, int rumbo)
		{
			SaliendoDe = edificio;
			Banderas |= Estado.Salida1;
			RumboDeseado = Rumbo = rumbo;
			Meta = Destino = destino;
			EsperaGiro = (byte)(mundo.Distancia(X(Celda), Y(Celda), X(destino), Y(destino)) * 24);
			vx = Math.Sign(Delta(X(Celda), X(destino), mundo.Ancho));
			vy = Math.Sign(Delta(Y(Celda), Y(destino), mundo.Alto));
			Celda = Siguiente = destino;
		}

		// FUN_0042db96 (rama 0x200 del tick de tierra): con +0x4e > 12 mantiene la puerta del edificio (palabras |= 0x40) y, con +0x4e > 23,
		// ocupa la celda si está libre o empuja al que esté (vslot 0x18c con rumbo / 2), esperando en 24; cada tick +0x4e − 1 y avanza un
		// píxel por eje (FUN_0046fb8b, envuelto con FUN_0047ae58); en 0 quita 0x200 y termina.
		void SalidaTick()
		{
			if (EsperaGiro == 0)
			{
				Banderas &= ~Estado.Salida1;
				SaliendoDe = null;
				SaliendoDeTransporte = null;
				AlTerminarSalida?.Invoke();
				return;
			}

			if (EsperaGiro > 0xc)
			{
				if (SaliendoDeTransporte != null)
					SaliendoDeTransporte.Palabras.Poner(0x40);
				else
				{
					var de = EdificioDeSalida?.Invoke() ?? SaliendoDe;
					if (de == null)   // vslot 0x1f4(7) sin edificio: la unidad muere (0x244(1)) y termina
					{
						MorirSinEdificio?.Invoke();
						return;
					}

					SaliendoDe = de;
					var w = new EstadoObjeto { Actual = SaliendoDe.Palabra20, Anterior = SaliendoDe.Palabra22 };
					w.Poner(0x40);
					(SaliendoDe.Palabra20, SaliendoDe.Palabra22) = (w.Actual, w.Anterior);
				}
				if (EsperaGiro > 0x17 && ocupacion.Ocupada(Celda, this))
				{
					if (ocupacion.En(Celda) is IOcupante otro)
						otro.Empujar(Rumbo >> 1);
					if (EsperaGiro == 0x18)
						return;
				}
				else if (EsperaGiro > 0x17 && ocupacion.Libre(Celda))
					ocupacion.Poner(Celda, this);
			}

			EsperaGiro--;
			Px = EnvolverPx(Px + vx, mundo.Ancho * 24);
			Py = EnvolverPx(Py + vy, mundo.Alto * 24);
		}

		internal static int EnvolverPx(int v, int tam) => (short)v > tam ? (short)v - tam : (short)v < 0 ? (short)v + tam : (short)v;

		// tick de tierra (FUN_0042ca59). La rama 0x400 (entrar a un edificio, FUN_0042da50) y 0x2000000 (bulldozer) no las usa el camión.
		public void Tick()
		{
			if ((Banderas & (Estado.Desplazandose | Estado.Girando | Estado.YendoAMeta)) == 0)
			{
				if ((Banderas & Estado.Salida1) != 0)
				{
					SalidaTick();
					return;
				}

				if ((Banderas & Estado.Salida2) != 0)
				{
					EntrarTick?.Invoke();   // FUN_0042da50 (la da la unidad; el camión no entra a edificios)
					return;
				}
				if ((Banderas & Estado.SinCombustible) != 0)
					SinCombustibleTick();
				else if ((Banderas & Estado.Ocioso) != 0)
					ResponderEmpuje();
			}
			else
			{
				if ((Banderas & Estado.Girando) == 0)
				{
					while (true)
					{
						if ((Banderas & Estado.Desplazandose) != 0)
						{
							Desplazar();
							goto Final;
						}

						if ((Banderas & Estado.SinCombustible) != 0)
						{
							SinCombustibleTick();
							goto Final;
						}

						if ((Banderas & Estado.Inmovil) != 0)
							goto Final;
						if ((Banderas & Estado.Bloqueado) != 0)
						{
							Entrar();
							goto Final;
						}

						PasoBresenham();
						Girar();
						Entrar();
						if ((Banderas & Estado.Desplazandose) == 0)
							goto Final;
						if ((Banderas & Estado.Girando) != 0)
							break;
					}
				}

				Girar();
			}

		Final:
			AlFinalDelTick?.Invoke();   // 0x31c y 0x328 de la clase
			Banderas &= ~(Estado.CambioDeCelda | (Estado)0x3000000);
			if (!Palabras.Tiene(0x100))
				Banderas &= ~Estado.Inmovil;
		}

		/// <summary>vslot 0x3a4 = FUN_0042c44d (lo llama el edificio que se asienta sobre su celda): la primera celda de la espiral 1…0x3c0
		/// alrededor de +0x5c transitable para su tipo y vacía; sin ninguna, nada. Con ella: suelta la ruta, +0x32 &amp;= 0x2c, vacía +0x34 y
		/// +0x5c en la rejilla, pasa a la nueva (+0x5c = +0x34, píxeles al centro), la ocupa y explora (0x190(1)).</summary>
		public void Reubicar()
		{
			for (var s = 1; s <= 0x3c0; s++)
			{
				var (dx, dy) = Logica.Terreno.Espiral.Celdas[s];
				var (x, y) = mundo.Envolver(X(Siguiente) + dx, Y(Siguiente) + dy);
				if (!mundo.Pasable(Tipo, x, y) || !ocupacion.Libre(x | y << 8))
					continue;
				Puntos.Clear();
				Banderas = (Estado)((int)Banderas & ~0xff0000 | (int)Banderas & 0x2c0000);
				ocupacion.Vaciar(Celda);
				ocupacion.Vaciar(Siguiente);
				Celda = Siguiente = x | y << 8;
				Px = x * 24 + 12;
				Py = y * 24 + 12;
				ocupacion.Poner(Celda, this);
				mundo.Ver?.Invoke(x, y, Tipo, Dueno, true);   // 0x190(1)
				return;
			}
		}
	}
}
