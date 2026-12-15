using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// LOS DISPAROS Y SUS PROYECTILES: cada clase de unidad dispara su arma, el proyectil vuela y su impacto, onda y napalm daña lo que alcanza.
	public sealed partial class Partida
	{
		// ── COMBATE ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────

		/// <summary>Un proyectil en vuelo (lista DAT_004ca4a0) con su arma y quien lo disparó (+0x40).</summary>
		public sealed class Disparo
		{
			public Logica.Unidades.Proyectil P;
			public int Arma;
			public Unidad Atacante;
			public Avion AtacanteAvion;                                   // el atacante cuando es un avión en vuelo (FUN_0041a081)
			public IAtacante Quien => (IAtacante)Atacante ?? AtacanteAvion;   // +0x40 del proyectil: el atacante, unidad o avión
			public Unidades.Edificio Regado;                              // +0x40 cuando es un edificio (el agua del bombero, arma 0x2d)
			public int Espera;                                            // +0x2c
			public byte[] Raiz;                                           // los 8 B de la raíz del archivo (nulo en los creados en la partida)
			public byte B1d, B22;                                         // +0x1d y +0x22
			public uint IdAtacante;                                       // +0x40 cuando el objeto no es una unidad que el Motor tenga
		}

		public readonly List<Disparo> Proyectiles = new();

		public readonly Logica.RandCrt Crt = new(1);                      // rand() del CRT (DAT_004c6764), el de las estelas

		/// <summary>Lo que el combate del Motor aún no modela (blanco sin vida propia, arma de impacto especial, muerte): cuántas veces llegó.</summary>
		public int FronteraCombate { get => fronteraCombate; set { if (value > fronteraCombate) Infra.Contadores.Sube(nameof(FronteraCombate)); fronteraCombate = value; } }

		int fronteraCombate;

		/// <summary>vslot 0x33c = FUN_0041a123 desde el tiro de la torreta (0x330 = FUN_00471088): con la recarga en 0 y arma, la boca de la
		/// tabla (+0x2a) girada por la torreta (FUN_00404f36) da el origen del proyectil hacia el blanco; entra a la lista (segundo, como
		/// FUN_004438e5 con el cursor en el primero) y la recarga pasa a la del arma (+0xc).</summary>
		/// <summary>0x330 del Fire Boat (y del Fire Engine) = FUN_004732ea: con la recarga en 0 verifica (0x120, gasto en el libro y aviso si
		/// falta) y cobra (0x128) el u16 +8 del arma 0x2d × 10 de finanzas; si el blanco del enlace 0 no arde (+0x32 &amp; 0x180) y halla un
		/// incendio (0x498), nada más; si no, lanza el agua (arma 0x2d, FUN_004447fd con el BLANCO como atacante) y la recarga = u16 +0xc.</summary>
		internal void DispararBombero(Unidad u, object blanco)
		{
			if ((short)u.Recarga != 0)
				return;
			var reg = Datos.Armas.Registro[0x2d];
			var n = (reg[8] | reg[9] << 8) * 10;
			var pf = (IPartidaFabrica)this;
			if (!pf.Verificar(u.Dueno, Logica.Economia.Recurso.Finanzas, n))
				return;
			pf.Cobrar(u.Dueno, Logica.Economia.Recurso.Finanzas, n);
			blanco = u.Trabajos.Enlace<object>(0);
			var arde = blanco is Quieto { EsUnidad: false } q && EdificiosPorId.TryGetValue(q.Id, out var ed) ? (ed.Banderas >> 16 & 0x180) != 0
				: blanco is Unidades.Edificio e && (e.Banderas >> 16 & 0x180) != 0;
			if (!arde && u.BuscarIncendioDeUnidad())
				return;
			if (blanco == null)
				return;
			var (bx, by) = Px(blanco);
			var p = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(0x2d), u.Movil.Px, u.Movil.Py, bx, by, Azar, EfectoProyectil,
				Mundo.Ancho * 24, Mundo.Alto * 24);
			Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = p, Arma = 0x2d, Atacante = UnidadDe(blanco),
				Regado = ObjetoDeRejilla(blanco) as Unidades.Edificio });
			SonidoArma(0x2d, u.Movil.Celda);
			u.Recarga = reg[0xc] | reg[0xd] << 8;
		}

		internal void DispararTorreta(Unidad u, object blanco) =>
			Disparo33c(u, blanco, u.ArmaActual, 0, 0);   // 0xb0 de su clase (FUN_004711a8 en los tanques 8–10)

		/// <summary>0x330 de la DCA = FUN_00473531: con la recarga en 0 y blanco en el enlace 0 EN VUELO (0x38), el punto adelantado
		/// (FUN_004069fe) y, si cae a ≤ alcance·24 px (FUN_004313d7), la 0x33c hacia él; si no (o no vuela), suelta el blanco.</summary>
		internal void DispararDca(Unidad u, object blanco)
		{
			if ((short)u.Recarga != 0 || blanco == null)
				return;
			var arma = (int)Datos.Unidades.Arma[u.Tipo];
			if (EsUnidad(blanco) && Tipo(blanco) >= 45)
			{
				var (x, y) = Punteria(blanco, arma, u.Movil.Rumbo, u.Movil.Px, u.Movil.Py);
				if (DistanciaPx(u.Movil.Px, u.Movil.Py, x, y) <= Datos.Armas.Alcance[arma] * 0x18)
				{
					Disparo33c(u, blanco, arma, 0, 0, (x, y));
					return;
				}
			}

			u.Trabajos.Desenlazar(0);
		}

		/// <summary>0x330 de la Flak 40 = FUN_00416bc8: con la recarga en 0 y blanco en el enlace 0 (sin mirar si vuela: la DCA sí, 0x38), la
		/// puntería adelantada (FUN_004069fe con el rumbo del CASCO +0x4d); a más del alcance del arma (FUN_004313d7) suelta el enlace 0; si no,
		/// la 0x33c con su arma (0xb0) hacia ese punto, la boca de la tabla girada por el casco y la recarga a la del arma.</summary>
		internal void DispararFlak(Unidad u)
		{
			if ((short)u.Recarga != 0 || u.Trabajos.Enlace<object>(0) is not { } blanco)
				return;
			var arma = (int)Datos.Unidades.Arma[u.Tipo];
			var (x, y) = Punteria(blanco, arma, u.Movil.Rumbo, u.Movil.Px, u.Movil.Py);
			if (Datos.Armas.Alcance[arma] * 0x18 < DistanciaPx(u.Movil.Px, u.Movil.Py, x, y))
			{
				u.Trabajos.Desenlazar(0);
				return;
			}

			if (arma == 0)
				return;
			var boca = Datos.Unidades.Boca[u.Tipo];
			Proyectil33c(u, arma, u.Movil.Px, u.Movil.Py, (x, y), u.Movil.Rumbo, boca[0], boca[1], boca[2]);
			var r = Datos.Armas.Registro[arma];
			u.Recarga = (short)(r[0xc] | r[0xd] << 8);
		}

		/// <summary>FUN_004069fe(blanco, arma, rumbo propio, origen): el blanco adelantado en SU rumbo (+0x4d) por |v|·distancia /
		/// (velocidad del proyectil − v), con v = su velocidad (+0x6f), negativa si el rumbo origen → blanco (FUN_0041a9f8, toroidal; sin
		/// desplazamiento, el propio) difiere del suyo en más de 6.</summary>
		(int X, int Y) Punteria(object blanco, int arma, int rumboPropio, int ax, int ay)
		{
			var (bx, by) = Px(blanco);
			int rumboB = blanco is Quieto q ? q.Rumbo : blanco is Unidad ub ? ub.Movil.Rumbo : blanco is Unidades.Avion av ? av.Rumbo : 0;
			int vel = blanco is Quieto q2 ? q2.Velocidad : blanco is Unidades.Avion av2 ? av2.Velocidad : 0;
			var dist = DistanciaPx(ax, ay, bx, by);
			var hacia = Logica.Unidades.Rumbo.DesdeDelta(DeltaPx(ax, bx, Mundo.Ancho * 24), DeltaPx(ay, by, Mundo.Alto * 24));
			if (hacia > 0xf)
				hacia = rumboPropio;
			var giro = System.Math.Abs(Logica.Unidades.Rumbo.Diferencia(rumboB, hacia));
			var v = giro > 6 ? -vel : vel;
			var divisor = Datos.Armas.Registro[arma][3] - v;
			// NOTA DEL REMAKE: con el blanco a la velocidad del proyectil el exe divide entre 0 (idiv en 0x406a91) y el juego se cae; aquí, sin adelanto
			var adelanto = divisor == 0 ? 0 : System.Math.Abs(v) * (dist & 0xffff) / divisor;
			var (dx, dy) = Logica.Unidades.CombateAereo.Avance(rumboB, adelanto, 1);
			return ((short)(bx + dx), (short)(by + dy));
		}

		/// <summary>0x330 del destructor = FUN_00467f9e: con la recarga en 0 y blanco en el enlace 0, la 0x33c con su arma (0xb0 = tabla) desde
		/// la unidad + su cañón (tabla 0x4c459c por rumbo del casco).</summary>
		internal void DispararDestructor(Unidad u, object blanco)
		{
			if ((short)u.Recarga != 0 || blanco == null)
				return;
			var c = Datos.Barcos.CanonDestructor[u.Movil.Rumbo];
			Disparo33c(u, blanco, Datos.Unidades.Arma[u.Tipo], c.X, c.Y);
		}

		/// <summary>0x33c = FUN_0041a123(arma, origen, blanco, torreta, boca, &amp;recarga): con la recarga en 0 y arma, el proyectil sale del
		/// origen (la unidad + <paramref name="dx"/>, <paramref name="dy"/>) más la boca de la tabla (+0x2a) girada por la torreta hacia el
		/// blanco; entra segundo a la lista y la recarga pasa a la del arma (+0xc).</summary>
		void Disparo33c(Unidad u, object blanco, int arma, int dx, int dy, (int X, int Y)? hacia = null)
		{
			if ((short)u.Recarga != 0 || arma == 0)
				return;
			var boca = Datos.Unidades.Boca[u.Tipo];
			Proyectil33c(u, arma, u.Movil.Px + dx, u.Movil.Py + dy, hacia ?? Px(blanco), u.Torreta, boca[0], boca[1], boca[2]);
			var r = Datos.Armas.Registro[arma];
			u.Recarga = (short)(r[0xc] | r[0xd] << 8);
		}

		/// <summary>La 0x33c del disparo frontal del super tank (0x314): con la recarga +0x74 en 0, desde la unidad + la boca dada girada por el
		/// rumbo del casco; la recarga +0x74 pasa a la del arma.</summary>
		internal void DisparoFrontal33c(Unidad u, object blanco, int arma, sbyte[] boca, int rumbo)
		{
			if ((short)u.RecargaMisil != 0 || arma == 0)
				return;
			Proyectil33c(u, arma, u.Movil.Px, u.Movil.Py, Px(blanco), rumbo, boca[0], boca[1], boca[2]);
			var r = Datos.Armas.Registro[arma];
			u.RecargaMisil = (short)(r[0xc] | r[0xd] << 8);
		}

		/// <summary>La ráfaga 0x340 = FUN_0041a1bc (Logica.Rafaga): con blanco en el enlace 0, la cuenta +0x54 arranca en la recarga del arma
		/// 0x17 y, en los ticks que tocan, sale un proyectil desde la boca desplazada k·desplazamiento en y y girada por el rumbo dado (el sonido
		/// 0x4bc3d0 es presentación).</summary>
		internal void DispararRafaga(Unidad u, Logica.Unidades.Rafaga r, int rumbo)
		{
			if (u.Trabajos.Enlace<object>(0) is not { } blanco)
				return;
			var reg = Datos.Armas.Registro[Logica.Unidades.Rafaga.Arma];
			var cuenta = u.Recarga;
			var t = r.Tiro((short)(reg[0xc] | reg[0xd] << 8), ref cuenta);
			u.Recarga = (short)cuenta;
			if (t.Tiro >= 0)
				Proyectil33c(u, Logica.Unidades.Rafaga.Arma, u.Movil.Px, u.Movil.Py, Px(blanco), rumbo, t.X, t.Y, t.Z);
		}

		// el proyectil de la 0x33c (FUN_0041a123): origen + boca (x, y) girada por el rumbo (FUN_00404f36) + z, hacia el destino; entra segundo
		void Proyectil33c(Unidad u, int arma, int ox, int oy, (int X, int Y) hacia, int rumbo, int bocaX, int bocaY, int bocaZ)
		{
			var (bx, by) = Logica.Unidades.Trig.RotarBoca(rumbo, (sbyte)bocaX, (sbyte)bocaY);
			// la distancia del disparo es Chebyshev envuelta en píxeles (FUN_00431367, Proyectil.Dx/Dy)
			var p = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(arma), ox + bx, oy + bocaZ + by, hacia.X, hacia.Y,
				Azar, EfectoProyectil, Mundo.Ancho * 24, Mundo.Alto * 24);
			Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = p, Arma = arma, Atacante = u });
			SonidoArma(arma, u.Movil.Celda);
		}

		/// <summary>0x330 del crucero = FUN_00468633: con blanco en el enlace 0, sin mejorar (+0x30 &amp; 0x8000; mejorado = 0x340, sin
		/// portar: frontera) y la recarga en 0, dos proyectiles del arma 0xe hacia el blanco desde la boca de la tabla girada por la torreta
		/// más cada cañón (tablas 0x4c45e0 / 0x4c4600 por rumbo del casco), sin envolver; cada uno entra como los demás (FUN_004438e5) y
		/// la recarga pasa a la del arma 0xe.</summary>
		internal void DispararCrucero(Unidad u, object blanco)
		{
			if (blanco == null)
				return;
			if (u.Tipo == 24)   // FUN_00468b0a: con la recarga en 0, dos del arma 0xf desde sus cañones (tablas 0x4c4644 / 0x4c4664) − 6
			{
				if ((short)u.Recarga != 0)
					return;
				DispararDesde(u, blanco, TorretaPopa, Datos.Barcos.Canon1Acorazado[u.Movil.Rumbo]);
				DispararDesde(u, blanco, TorretaPopa, Datos.Barcos.Canon2Acorazado[u.Movil.Rumbo]);
				SonidoArma(TorretaPopa, u.Movil.Celda);   // un solo sonido tras los dos cañones
				var ra = Datos.Armas.Registro[TorretaPopa];
				u.Recarga = (short)(ra[0xc] | ra[0xd] << 8);
				return;
			}

			if (((int)u.Movil.Banderas & 0x8000) != 0)   // mejorado: dos ráfagas 0x340 del arma 0x18, la segunda 2 ticks después
			{
				var (c1, c2) = (Datos.Barcos.Canon1Crucero[u.Movil.Rumbo], Datos.Barcos.Canon2Crucero[u.Movil.Rumbo]);
				var destino = Px(blanco);
				var rec = (short)u.Recarga;
				var disparo = Rafaga340(u, 0x18, u.Movil.Px + c1.X, u.Movil.Py + c1.Y, destino, u.Torreta, Datos.Barcos.BocaMejorado, 4, 2, 5, ref rec);
				u.Recarga = rec;
				if (!disparo)
				{
					var copia = (short)(u.Recarga + 2);
					Rafaga340(u, 0x18, u.Movil.Px + c2.X, u.Movil.Py + c2.Y, destino, u.Torreta, Datos.Barcos.BocaMejorado, 4, 2, 5, ref copia);
				}

				return;
			}

			if ((short)u.Recarga != 0)
				return;
			const int arma = 0xe;
			var boca = Datos.Unidades.Boca[u.Tipo];
			var (bx, by) = Logica.Unidades.Trig.RotarBoca(u.Torreta, boca[0], boca[1]);
			var (tx, ty) = Px(blanco);
			foreach (var c in new[] { Datos.Barcos.Canon1Crucero[u.Movil.Rumbo], Datos.Barcos.Canon2Crucero[u.Movil.Rumbo] })
			{
				var p = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(arma), u.Movil.Px + c.X + bx, u.Movil.Py + c.Y + boca[2] + by,
					tx, ty, Azar, EfectoProyectil, Mundo.Ancho * 24, Mundo.Alto * 24);
				Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = p, Arma = arma, Atacante = u });
			}

			SonidoArma(arma, u.Movil.Celda);   // un solo sonido tras los dos cañones
			var r = Datos.Armas.Registro[arma];
			u.Recarga = (short)(r[0xc] | r[0xd] << 8);
		}

		/// <summary>0x340 = FUN_0041a1bc(arma, x, y, destino, rumbo, boca, paso, veces, intervalo, &amp;recarga): RÁFAGA. Con la recarga en 0 la
		/// pone en la del arma (+0xc); transcurrido = arma − recarga (ushort); el tiro n = transcurrido / intervalo sale si n &lt; veces y cae
		/// justo en el intervalo: la boca (x, y + n·paso) girada por el rumbo (FUN_00404f36) + z, un proyectil con atacante desde (x, y) sin
		/// envolver hacia el destino y el sonido del arma en su celda. Devuelve si disparó. Con <paramref name="avion"/>, el atacante es ese avión en vuelo.</summary>
		internal bool Rafaga340(Unidad u, int arma, int x, int y, (int X, int Y) destino, int rumbo, sbyte[] boca, int paso, int veces, int intervalo, ref short recarga,
			Avion avion = null)
		{
			var r = Datos.Armas.Registro[arma];
			var total = (short)(r[0xc] | r[0xd] << 8);
			if (recarga == 0)
				recarga = total;
			var transcurrido = (int)(ushort)(total - recarga);
			var n = transcurrido / intervalo;
			if ((ushort)n >= (byte)veces || transcurrido != (ushort)n * intervalo)
				return false;
			var (bx, by) = Logica.Unidades.Trig.RotarBoca(rumbo, boca[0], (sbyte)(boca[1] + n * paso));
			var p = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(arma), (short)((sbyte)bx + x), (short)(boca[2] + y + (sbyte)by),
				destino.X, destino.Y, Azar, EfectoProyectil, Mundo.Ancho * 24, Mundo.Alto * 24);
			Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = p, Arma = arma, Atacante = u, AtacanteAvion = avion });
			SonidoArma(arma, u?.Movil.Celda ?? avion.Celda);
			return true;
		}

		/// <summary>0x4ac = FUN_00468809 (crucero) / FUN_0046804b (destructor): con la recarga del misil +0x74 en 0 y blanco en el enlace 1, la
		/// boca del misil (DAT_004c45dc: x, y, z) girada por el lanzador +0x72 (FUN_00404f36) + el lanzador de la tabla por rumbo del casco
		/// (crucero DAT_004c4620, destructor DAT_004c45bc) da el origen, envuelto; el destino es la puntería adelantada (FUN_004069fe con el
		/// arma 5 y el rumbo del lanzador); un proyectil del arma 5 con atacante; +0x74 = el byte +0xc del arma 5 (DAT_004bc464). El ping es
		/// presentación.</summary>
		internal void DispararMisilBarco(Unidad u, object _)
		{
			if ((byte)u.RecargaMisil != 0 || u.Trabajos.Enlace<object>(1) is not { } blanco)
				return;
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			var boca = Datos.Barcos.BocaMisil;
			var (bx, by) = Logica.Unidades.Trig.RotarBoca(u.Lanzador, boca[0], boca[1]);
			var l = (u.Tipo == 22 ? Datos.Barcos.BocaCarga : Datos.Barcos.LanzadorCrucero)[u.Movil.Rumbo];
			var ox = Efectos.Efecto.Envolver((short)(l.X + u.Movil.Px + (sbyte)bx), w);
			var oy = Efectos.Efecto.Envolver((short)(l.Y + u.Movil.Py + boca[2] + (sbyte)by), h);
			var (tx, ty) = Punteria(blanco, 5, u.Lanzador, ox, oy);
			var p = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(5), ox, oy, tx, ty, Azar, EfectoProyectil, w, h);
			Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = p, Arma = 5, Atacante = u });
			SonidoArma(5, u.Movil.Celda);
			u.RecargaMisil = Datos.Armas.Registro[5][0xc];
		}

		/// <summary>La CARGA DE PROFUNDIDAD del destructor (FUN_00467ec7, a &lt; 2 celdas del objeto del enlace 2): un proyectil del arma 0x26 con
		/// atacante desde la unidad + la boca de la tabla DAT_004c45bc por rumbo (sin envolver) hasta el punto 12 px DETRÁS de ella (0x28c =
		/// FUN_0041a81e: posición − el avance de 12 px en su rumbo, envuelto); +0x78 = el byte +0xc del arma 0x26 (DAT_004bc842). El ping es
		/// presentación.</summary>
		void SoltarCarga(Unidad u)
		{
			const int arma = 0x26;
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			var boca = Datos.Barcos.BocaCarga[u.Movil.Rumbo];
			var (ax, ay) = Logica.Unidades.CombateAereo.Avance(u.Movil.Rumbo, 0xc, 1);
			var tx = Efectos.Efecto.Envolver((short)(u.Movil.Px - ax), w);
			var ty = Efectos.Efecto.Envolver((short)(u.Movil.Py - ay), h);
			var p = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(arma), (short)(boca.X + u.Movil.Px), (short)(boca.Y + u.Movil.Py), tx, ty,
				Azar, EfectoProyectil, w, h);
			Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = p, Arma = arma, Atacante = u });
			SonidoArma(arma, u.Movil.Celda);
			u.RecargaCarga = Datos.Armas.Registro[arma][0xc];
		}

		/// <summary>0x4b4 del destructor = FUN_004681f2: en la lista de los sumergidos (DAT_004d4af8), el enemigo más cercano a menos de 5
		/// celdas va al enlace 0x18.</summary>
		void Sonar(Unidad u)
		{
			object mejor = null;
			var d = 5;
			foreach (var o in Sumergidos)
			{
				var c = CeldaDe(o);
				var x = (byte)Mundo.Distancia(u.Movil.Celda & 0xff, u.Movil.Celda >> 8, c & 0xff, c >> 8);
				if (o is IOcupante oc && EnGuerra(u.Dueno, oc.Dueno) && x < d)
					(d, mejor) = (x, o);
			}

			if (mejor != null)
				u.Trabajos.Enlazar(0x18, mejor);
		}

		const int TorretaPopa = Logica.Unidades.TorretaPopa.ArmaPopa;   // el arma 0xf de los cañones y la popa del acorazado

		/// <summary>Un proyectil del <paramref name="arma"/> desde la unidad + <paramref name="desde"/> − 6 (sin envolver) hacia el blanco, como
		/// lo crea el acorazado (FUN_00468b0a, FUN_00468bef).</summary>
		void DispararDesde(Unidad u, object blanco, int arma, (int X, int Y) desde)
		{
			var (tx, ty) = Px(blanco);
			var p = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(arma), u.Movil.Px + desde.X - 6, u.Movil.Py + desde.Y - 6, tx, ty,
				Azar, EfectoProyectil, Mundo.Ancho * 24, Mundo.Alto * 24);
			Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = p, Arma = arma, Atacante = u });
		}

		/// <summary>0x158 = FUN_00455384: en la lista de vuelo, el avión más cercano (distancia de celdas, menor que 0x3f) sin +0x33 &amp; 0x40 y en
		/// guerra; espera = distancia·4 (byte, mínimo 10); el blanco solo si la distancia ≤ <paramref name="alcance"/>. Sin ninguno la
		/// "distancia" queda en 0x3f y el blanco sería la propia unidad, que no llega a darse con los alcances de la tabla (&lt; 63).</summary>
		(object, int) BuscarEnVuelo(Unidad u, int alcance)
		{
			object mejor = u;
			var d = 0x3f;
			foreach (var o in Vuelo)
			{
				if (o is not IOcupante oc || (oc.BanderasObjeto & 0x40000000) != 0 || !EnGuerra(u.Dueno, oc.Dueno))
					continue;
				var c = CeldaDe(o);
				var x = (byte)Mundo.Distancia(c & 0xff, c >> 8, u.Movil.Celda & 0xff, u.Movil.Celda >> 8);
				if (x < d)
					(d, mejor) = (x, o);
			}

			var espera = (byte)(d << 2);
			return (d <= alcance ? mejor : null, espera < 10 ? 10 : espera);
		}

		/// <summary>0x330 = FUN_00419f96, el arma FIJA: con la recarga en 0, blanco en el enlace 0 y arma (0xb0 = tabla), la boca de la tabla
		/// girada por el rumbo del CASCO (+0x4d) da el origen del proyectil hacia el blanco; entra segundo a la lista y la recarga pasa a la
		/// del arma (+0xc).</summary>
		internal void DispararFija(Unidad u, object blanco)
		{
			var arma = (int)Datos.Unidades.Arma[u.Tipo];
			if ((short)u.Recarga != 0 || blanco == null || arma == 0)
				return;
			var boca = Datos.Unidades.Boca[u.Tipo];
			var (bx, by) = Logica.Unidades.Trig.RotarBoca(u.Movil.Rumbo, boca[0], boca[1]);
			var (tx, ty) = Px(blanco);
			var p = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(arma), u.Movil.Px + bx, u.Movil.Py + boca[2] + by, tx, ty, Azar,
				EfectoProyectil, Mundo.Ancho * 24, Mundo.Alto * 24);
			Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = p, Arma = arma, Atacante = u });
			SonidoArma(arma, u.Movil.Celda);
			var r = Datos.Armas.Registro[arma];
			u.Recarga = (short)(r[0xc] | r[0xd] << 8);
		}

		/// <summary>0x328 de la artillería (FUN_00470f82), con la cuenta ya vencida: candidatos (0x14c), elección (0x154 = FUN_00455153) y
		/// 0x324 = FUN_0041a462(lista, arma, 0xf) = Logica.ArmaTorreta.BuscarEnFrente con el alcance del arma; el elegido va al ENLACE 0xf.</summary>
		internal void BarrerArtilleria(Unidad u)
		{
			var c = Candidatos(u);
			if (c.Count == 0)
				return;
			Elegir(u, c);
			var arma = (int)Datos.Unidades.Arma[u.Tipo];
			var e = Logica.Unidades.ArmaTorreta.BuscarEnFrente(c, Datos.Armas.Alcance[arma], u.Movil.Rumbo, o => DistanciaPx(u, o),
				o => !EsUnidad(o) || Tipo(o) < 44, o => RumboA(u, o), o => EsUnidad(o) && Unidad.Armada(Tipo(o)));
			if (e != null)
				u.Trabajos.Enlazar(0xf, e);
		}

		// FUN_004456ff: sobre una copia de la lista; con la espera en 0, paso (vslot 0x24) y, al llegar, impacto (vslot 0x28) y baja
		void TickProyectiles()
		{
			foreach (var d in Proyectiles.ToArray())
			{
				if (d.Espera != 0)
				{
					d.Espera--;
					continue;
				}

				var especial = d.P.Paso(Crt, EfectoProyectil);
				if (especial == Logica.Unidades.Proyectil.Especial.Onda)
					TickOnda(d);
				else if (especial == Logica.Unidades.Proyectil.Especial.Napalm)
					TickNapalm(d);
				if (!d.P.Llego)
					continue;
				Impacto(d);
				Proyectiles.Remove(d);
			}
		}

		// vslot 0x28 = FUN_0044546c, el caso general (LAB_00445548): daño de área (vslot 0x34) con el bono ofensivo del atacante (0x34c); al
		// final, el sonido del impacto del arma (+0x10) en la celda del punto (FUN_0047adf4) y la explosión. Antes del área, 0x13/0x14/0x1c lanzan otro proyectil y 0x1b/0x1c hacen humo (Relevo); 0x2d–0x31
		// son de servicio: sin área, llaman al atacante (0x170 / 0x2d0).
		/// <summary>Qué hace el impacto (vslot 0x28 = FUN_0044546c) según el arma.</summary>
		public enum ClaseImpacto { Nada, Aviso, General, Servicio }

		public static ClaseImpacto Clase(int arma) => arma switch
		{
			>= 0x32 and <= 0x34 => ClaseImpacto.Nada,              // fragmentos: solo efecto según la banda del terreno (presentación)
			0x27 or 0x28 or 0x80 => ClaseImpacto.Nada,             // sin efecto propio (FUN_0044546c vuelve antes)
			>= 0x2a and <= 0x2c => ClaseImpacto.Aviso,             // aviso 0x310 / 0x311 / 0x30f y el atacante +0x32 |= 8; sin área
			>= 0x2d and <= 0x31 => ClaseImpacto.Servicio,           // vslots 0x170 (0x2d) / 0x2d0 (0x2e–0x31) del atacante
			_ => ClaseImpacto.General,                               // 0x13, 0x14 y 0x1c lanzan antes otro proyectil y 0x1b/0x1c hacen humo (Relevo)
		};

		/// <summary>FUN_0044546c, el proyectil que lanza el impacto antes del daño de área: 0x14 → 0x27 y 0x1c → 0x28 hacia (x + 0x90, y), sin
		/// atacante; 0x13 gira el rumbo del que llega (+0x1e: 0–2 y 14 → +1 · 6–10 → −1 · 3–5 y 11–13 igual · el resto → 0) y lanza 0x29 con el
		/// atacante hacia (x, y) + la boca (0x30, 0) girada por ese rumbo (FUN_00404f36). Humo = efectos de FUN_004464e7 (3 en 0x1b y 0x1c).</summary>
		public static (int Arma, int Tx, int Ty, bool ConAtacante, int Rumbo, int Humo) Relevo(int arma, int x, int y, int rumbo)
		{
			switch (arma)
			{
				case 0x14:
					return (0x27, (short)(x + 0x90), (short)y, false, rumbo, 0);
				case 0x1c:
					return (0x28, (short)(x + 0x90), (short)y, false, rumbo, 3);
				case 0x1b:
					return (0, 0, 0, false, rumbo, 3);
				case 0x13:
					rumbo = rumbo switch
					{
						0 or 1 or 2 or 14 => rumbo + 1,
						3 or 4 or 5 or 11 or 12 or 13 => rumbo,
						>= 6 and <= 10 => rumbo - 1,
						_ => 0,
					};
					var (bx, by) = Logica.Unidades.Trig.RotarBoca(rumbo, 0x30, 0);
					return (0x29, (short)((sbyte)bx + x), (short)((sbyte)by + y), true, rumbo, 0);
				default:
					return (0, 0, 0, false, rumbo, 0);
			}
		}

		void Impacto(Disparo d)
		{
			var a = d.Arma;
			switch (Clase(a))
			{
				case ClaseImpacto.Nada:
					if (a is >= 0x32 and <= 0x34)   // fragmento: a − 0x2f veces, capa 1, sin efecto fuera de las bandas 4–6
					{
						SonidoImpacto(d);
						var (cx, cy) = Mundo.Envolver((byte)((short)d.P.X / 0x18), (byte)((short)d.P.Y / 0x18));   // FUN_0047adf4
						var banda = Logica.Terreno.TerrenoMutable.Banda(Mundo.Celda(cx, cy) & 0xff);   // FUN_004320b1
						if (banda is >= 4 and <= 6)
							Explosion(d, a - 0x2f, 1);
					}

					return;
				case ClaseImpacto.Aviso:
					{
						var (ax, ay) = Mundo.Envolver((byte)((short)d.P.X / 0x18), (byte)((short)d.P.Y / 0x18));   // FUN_0047adf4
						Avisar(a == 0x2a ? 0x310 : a == 0x2b ? 0x311 : 0x30f, d.Atacante?.Dueno ?? d.AtacanteAvion?.Dueno ?? 0, 3, ax | ay << 8, 0);   // FUN_00442f75; dueño = +0x1d del proyectil (FUN_0044490c: el +0x1c del atacante)
					}
					if (d.Quien != null)
						d.Quien.Banderas30 |= 0x80000;
					SonidoImpacto(d);
					Explosion(d, 1, d.P.Capa);
					return;
				case ClaseImpacto.Servicio:   // 0x2d: 0x170 = FUN_00401f71, vacía en todas las unidades, y FUN_0040bd52 en los edificios (riega);
				                              // 0x2e–0x31: 0x2d0 con el u16 +8 del arma
					if (d.Atacante != null && a != 0x2d)
					{
						var rs = Datos.Armas.Registro[a];
						d.Atacante.Repostar((ushort)(rs[8] | rs[9] << 8));
					}
					else if (a == 0x2d && d.Regado != null)
					{
						var rs = Datos.Armas.Registro[a];
						RegarEdificio(d.Regado, (ushort)(rs[8] | rs[9] << 8));
					}

					SonidoImpacto(d);
					Explosion(d, 1, d.P.Capa);
					return;
			}

			var rel = Relevo(a, d.P.X, d.P.Y, d.P.Rumbo);
			d.P.Rumbo = rel.Rumbo;
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			if (rel.Arma != 0)
			{
				var p = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(rel.Arma), d.P.X, d.P.Y, rel.Tx, rel.Ty, Azar, EfectoProyectil, w, h);
				Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo
				{
					P = p, Arma = rel.Arma, Atacante = rel.ConAtacante ? d.Atacante : null, AtacanteAvion = rel.ConAtacante ? d.AtacanteAvion : null,
				});
			}

			for (var q = 0; q < rel.Humo; q++)   // FUN_004464e7(3, x, y, 0)
			{
				var tipo = (byte)(0x78 + Crt.Siguiente(3));
				var dx = Crt.Siguiente(30) - 15;
				var dy = Crt.Siguiente(30) - 15;
				Efectos.Efecto.CrearDiferido(EfectosGlobales, tipo, 1, (short)(d.P.X + dx), (short)(d.P.Y + dy), 4, 0x40, (ushort)(5 * q), 0, w, h);
			}

			var r = Datos.Armas.Registro[a];
			var danio = (short)(r[8] | r[9] << 8);
			if (d.Quien != null && r[0xb] != 0)
				danio = (short)(danio + d.Quien.Xp.BonoOfensivo(danio));
			var m = new Logica.Unidades.DanioArea.Mundo<object>
			{
				AnchoCeldas = Mundo.Ancho, AltoCeldas = Mundo.Alto, AnchoPx = Mundo.Ancho * 24, AltoPx = Mundo.Alto * 24,
				EnCelda = (x, y) => Ocupacion.En(x | y << 8), EsUnidad = EsUnidad, Posicion = Px,
				ListaA = Vuelo, ListaB = Sumergidos,   // DAT_004c7e80 y DAT_004d4af8
			};
			Logica.Unidades.DanioArea.Aplicar(d.P.X, d.P.Y, a, r[0xb], danio, r[0x1a], m, (o, dmg) => Golpear(o, dmg, d.Quien),
				o => (o is Quieto { EsUnidad: false } q && EdificiosPorId.TryGetValue(q.Id, out var ed) ? ed : o as Unidades.Edificio)?.IncendiarPorArma(d.Quien));
			SonidoImpacto(d);
			Explosion(d, 1, d.P.Capa);
		}

		// efecto que pide el proyectil al lanzarse (FUN_0044490c) o en su estela (FUN_00444fe7): FUN_00446558(tipo, 1, x, y, capa, 0x40, 0)
		void EfectoProyectil(Logica.Unidades.Proyectil.Efecto e) =>
			Efectos.Efecto.Crear(EfectosGlobales, (byte)e.Tipo, 1, (short)e.X, (short)e.Y, (byte)e.Capa, 0x40, 0, Mundo.Ancho * 24, Mundo.Alto * 24);

		// final de FUN_0044546c (LAB_004456a4): la explosión del arma (+0x11 del registro; 0x93 = ninguna) en el punto del impacto, global,
		// banderas 0x40; el ping del minimapa (~FUN_0047b19e) es presentación
		/// <summary>FUN_004329fc: baja / rasura la celda; en roca (FUN_00432986) el polvo 0x6f y 3 escombros del arma 0x32.</summary>
		void BajarTerreno(int x, int y)
		{
			terreno ??= new Logica.Terreno.TerrenoMutable(new MapaMundo(Mundo));
			if (terreno.Bajar(x, y) != "roca")
				return;
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			var (cx, cy) = Mundo.Envolver(x, y);
			short px = (short)(cx * 24 + 12), py = (short)(cy * 24 + 12);
			if (!ModoEditor)
				SonarEn(0xb, (byte)cx | (byte)cy << 8);   // FUN_00432986: el sonido 0xb en la celda
			Efectos.Efecto.Crear(EfectosGlobales, 0x6f, 1, px, py, 3, 0x40, 0, w, h);
			// racimo FUN_00444b99: cada fragmento = FUN_00444884 (Logica.Unidades.Proyectil.Fragmento)
			foreach (var f in Logica.Unidades.Proyectil.Fragmentos(Datos.Armas.Proyectil(0x32), 3, px, py, 0, Azar, EfectoProyectil, w, h, Crt))
				Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = f, Arma = 0x32, Espera = f.Dato });
		}

		/// <summary>Tick de la ONDA (vslot 0x2c = FUN_00444ce3, Logica.Onda.Anillo): con recorrido r = total − restante ≠ 0, cada punto del
		/// anillo (envuelto en el mundo, FUN_0047ae16/37) lleva el efecto del byte +0x11 del arma (capa 4); el objeto de su celda recibe el golpe
		/// del byte +8 del arma (0x178, con el atacante) y, en la Toxic-Wave (0x28), la contaminación (0x17c); en celda de semilla (0x4ca1a0)
		/// la Toxic mata la planta (FUN_00472aa3: la lista de plantas no está en el Motor, sin efecto) y las demás bajan el terreno. Luego
		/// +0x2c = 2 (la espera de la lista).</summary>
		void TickOnda(Disparo d)
		{
			var r = Datos.Armas.Registro[d.Arma];
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			foreach (var (ax, ay) in Logica.Unidades.Onda.Puntos(d.P.Total, d.P.Restante, d.P.X, d.P.Y, Azar))   // punto a punto, como el exe
			{
				var x = Movil.EnvolverPx(ax, w);
				var y = Movil.EnvolverPx(ay, h);
				Efectos.Efecto.Crear(EfectosGlobales, r[0x11], 1, (short)x, (short)y, 4, 0x40, 0, w, h);
				int cx = (short)x / 0x18, cy = (short)y / 0x18;
				if (Ocupacion.En(cx | cy << 8) is IOcupante o)
				{
					Golpear(o, r[8], d.Quien);
					if (d.Arma == Logica.Unidades.Onda.TipoToxica)
						Contaminar(o);
				}

				if (Logica.Terreno.TerrenoMutable.Semilla.Contains(Mundo.Celda(cx, cy) & 0xff))
				{
					if (d.Arma == Logica.Unidades.Onda.TipoToxica)
						MatarPlanta(cx, cy);   // FUN_00472aa3
					else
						BajarTerreno(cx, cy);
				}
			}

			if ((ushort)d.P.Total != (ushort)d.P.Restante)
				d.Espera = 2;   // +0x2c: la lista de proyectiles lo salta dos ticks
		}

		/// <summary>Un proyectil del <paramref name="arma"/> de (x0, y0) a (x1, y1) con su atacante (FUN_004447fd), que entra a la lista como
		/// los demás; para las pruebas que lanzan un arma que ninguna unidad de tierra dispara.</summary>
		public void Lanzar(Unidad atacante, int arma, int x0, int y0, int x1, int y1)
		{
			var p = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(arma), x0, y0, x1, y1, Azar, EfectoProyectil, Mundo.Ancho * 24, Mundo.Alto * 24);
			Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = p, Arma = arma, Atacante = atacante });
		}

		/// <summary>Tick del NAPALM (vslot 0x30 = FUN_00444e51): su punto ± 4 px (azar de juego, x y luego y; envuelto, FUN_0047ae16/37);
		/// explosión 0x85 + rand(2) (CRT) en capa 4; el objeto de su celda (FUN_0047adf4) recibe el golpe del u16 +8 del arma (0x178, con el
		/// atacante); en celda de semilla (0x4ca1a0) baja el terreno (FUN_004329fc); con la banda (FUN_004320b1) 4, tras el rasurado, un fuego
		/// diferido 0x75 + rand(2) de 4 + rand(5) veces (sorteado antes), capa 1, espera 6. Luego +0x2c = 2.</summary>
		void TickNapalm(Disparo d)
		{
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			var x = (short)Movil.EnvolverPx((short)(Azar.Siguiente(8) + d.P.X - 4), w);
			var y = (short)Movil.EnvolverPx((short)(Azar.Siguiente(8) + d.P.Y - 4), h);
			Efectos.Efecto.Crear(EfectosGlobales, (byte)(0x85 + Crt.Siguiente(2)), 1, x, y, 4, 0x40, 0, w, h);
			int cx = (byte)(x / 0x18), cy = (byte)(y / 0x18);
			if (Ocupacion.En(cx | cy << 8) is IOcupante o)
			{
				var r = Datos.Armas.Registro[d.Arma];
				Golpear(o, (short)(r[8] | r[9] << 8), (Unidades.IAtacante)d.Atacante ?? d.AtacanteAvion);
			}

			if (Logica.Terreno.TerrenoMutable.Semilla.Contains(Mundo.Celda(cx, cy) & 0xff))
				BajarTerreno(cx, cy);
			if (Logica.Terreno.TerrenoMutable.Banda(Mundo.Celda(cx, cy) & 0xff) == 4)
			{
				var veces = 4 + Crt.Siguiente(5);
				var tipo = (byte)(0x75 + Crt.Siguiente(2));
				Efectos.Efecto.CrearDiferido(EfectosGlobales, tipo, veces, x, y, 1, 0x40, 6, 0, w, h);
			}

			d.Espera = 2;   // +0x2c
		}
	}
}
