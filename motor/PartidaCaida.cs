using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// LA CAÍDA DE UN AVIÓN DERRIBADO: modos de vuelo, estrellarse y el despacho cayendo.
	public sealed partial class Partida
	{
		/// <summary>Muerte de un avión en vuelo (0x244 = FUN_00407b4d, Logica.Derribo): no muere en el acto. +0x32 &amp;= ~0x2040; si su 0x1ac
		/// (FUN_00407931) lo deja: +0x6f = la velocidad de su tabla, +0x32 &amp;= 0xfa6e, sin modo de vuelo (+0x30 &amp; 0x78000000) +0x30 |= 0x220000,
		/// TskAbort (FUN_00455d68), todos sueltan sus enlaces a él salvo los de rol 7 y 0x12 (FUN_00455f2c) y pasa al modo 3, CAYENDO (0x3e8 =
		/// FUN_00405f06: +0x32 &amp;= 0x865c, +0x30 |= 0x40000000 de la tabla 0x4b782c, +0x4e = 6, +0x54 = 6). La caída la hace su tick de vuelo
		/// (<see cref="CorrerCayendo"/> para un avión del archivo); la voz es presentación.</summary>
		void Derribar(Unidad c)
		{
			var b = (int)c.Movil.Banderas & ~(0x2040 << 16);
			if ((b >> 16 & 0x6040) == 0)
			{
				b &= ~(0x0591 << 16);   // +0x32 &= 0xfa6e
				if (deCuerpo.TryGetValue(c, out var q))
					q.Velocidad = Datos.Unidades.Velocidad[c.Tipo];
				if ((b & 0x78000000) == 0)
					b |= 0x220000;
				c.Movil.Banderas = (Movil.Estado)b;
				c.Trabajos.Reiniciar((b & 0x800) != 0);
				foreach (var t in TrabajosDeTodos())
					t.SoltarASalvo(RolesQueSeQuedan, q, c);
				SoltarEnArchivo(c.Id, RolesQueSeQuedan);   // los objetos del archivo sin cuerpo también están en las listas del exe
				SalirDeListasDeGrupo(c.Id);
				OlvidarAvistado(c.Id);   // FUN_00455f2c → 0x208 del campamento = FUN_0042306d
				b = (int)c.Movil.Banderas & ~(0x79a3 << 16) | (int)Datos.Vuelo.Bandera[3];   // +0x32 &= 0x865c, modo 3
				(c.Movil.EsperaGiro, c.Recarga) = (6, 6);
				EntrarModo(c, 3, b);
			}

			c.Movil.Banderas = (Movil.Estado)b;
		}

		// ── VUELO: el avión que CAE (modo 3) ─────────────────────────────────────────────────────────────────────────────────────────

		static short S(byte[] v, int off) => (short)(v[off - 0x5c] | v[off - 0x5c + 1] << 8);

		static void S(byte[] v, int off, short x) => (v[off - 0x5c], v[off - 0x5c + 1]) = ((byte)x, (byte)(x >> 8));

		/// <summary>0x3e8 = FUN_00405f06(modo): +0x71 = modo, +0x30 |= la bandera del modo (ya en <paramref name="b"/>), +0x4e = 6, etapa +0x6c = 0,
		/// +0x54 = 6; en el modo 3 la altura de partida +0x72 = +0x73; el ancla +0x64/+0x66 = posición − la posición de la etapa 0 girada por
		/// el rumbo (FUN_0040519a), envuelta. Con las banderas 0x8000000 suena el 0x2a y con 0x10000000 el de su vslot 0x3b0, en su celda.</summary>
		void EntrarModo(Unidad c, int modo, int b)
		{
			var v = c.Vuelo;
			if (v == null)
				return;
			v[0x71 - 0x5c] = (byte)modo;
			v[0x6c - 0x5c] = 0;
			if ((b & 0x8000000) != 0)
				SonarEn(0x2a, c.Movil.Celda);
			else if ((b & 0x10000000) != 0)
				SonarEn(Datos.Vslots.UnidadMarcaMinimapa[c.Tipo], c.Movil.Celda);
			else if ((b & 0x40000000) != 0)
				v[0x72 - 0x5c] = v[0x73 - 0x5c];
			var (x, y) = Datos.Vuelo.Posicion[modo][0];
			var r = Logica.Unidades.Trig.RotarPorRumbo(c.Movil.Rumbo, (short)x, (short)y);
			S(v, 0x64, Efectos.Efecto.Envolver((short)(c.Movil.Px - r.X), Mundo.Ancho * 24));
			S(v, 0x66, Efectos.Efecto.Envolver((short)(c.Movil.Py - r.Y), Mundo.Alto * 24));
		}

		/// <summary>Bucle de objetos (FUN_0041c084) sobre la lista de VUELO: corren solo los aviones que CAEN (+0x30 &amp; 0x40000000, modo 3);
		/// los demás aviones no corren en el Motor (FRONTERA: su vuelo normal, despegue y aterrizaje).</summary>
		void TickVuelo()
		{
			foreach (var o in Vuelo.ToArray())   // FUN_0041c084, la lista de vuelo en su orden: los aviones que corren en el Motor y los que caen
				if (o is Avion av)
					av.Tick();
				else if (o is Quieto q && (q.BanderasObjeto & 0x40000000) != 0 && CuerpoDe(q) is { Vuelo: not null } c)
				{
					if (CorrerCayendo(q, c) is { } cae)   // el avión del archivo derribado corre como Avion: caída, búsqueda y ataque
						cae.Tick();
					else
						TickCayendo(q, c);
				}
		}

		/// <summary>Un avión que cae: 0xf0 (FUN_004547cf), su tick de vuelo 0x380 = FUN_004061ae y, con +0x30 &amp; 0x84 en 0, su despacho 0x1a8 =
		/// FUN_004079fc. Del 0x380: bajan +0x4e, +0x54 y +0x4f; con +0x30 &amp; 0x78000000 corre el modo (0x3e4 = FUN_00405d94); el combustible +0x52
		/// baja si pasa de 0x31; la celda = px / 24, su 0x190(0) (Ver) y el sonido de su motor; si ya no está en ningún modo (lo
		/// devolvió al vuelo 0x3e0), lo que sigue (base y combustible del vuelo normal, 0x3f4/0x244/0x3f0) es FRONTERA. Tras estrellarse, el
		/// resto del tick solo toca al avión, que la cola saca del juego en este mismo tick (NOTA DEL REMAKE: no se modela).</summary>
		void TickCayendo(Quieto q, Unidad c)
		{
			var m = c.Movil;
			m.Banderas = (Movil.Estado)q.BanderasObjeto;
			m.Palabras.PasarRecuento();
			if (m.EsperaGiro != 0)
				m.EsperaGiro = (byte)(m.EsperaGiro - 1);
			if ((short)c.Recarga != 0)
				c.Recarga = (short)(c.Recarga - 1);
			if (c.CuentaBarrido != 0)
				c.CuentaBarrido = (byte)(c.CuentaBarrido - 1);
			var b = (int)m.Banderas;
			if ((b & 0x110000) != 0 || (b & 0x78000000) == 0)
			{
				FronteraCombate++;   // 0x3d8 / 0x3ec / 0x3dc: vuelo normal, sin portar
				return;
			}

			if (ModoDeVuelo(q, c))
				return;
			if ((ushort)m.Combustible > 0x31)
				m.Combustible--;
			m.Celda = (byte)((short)m.Px / 0x18) | (byte)((short)m.Py / 0x18) << 8;   // FUN_0047adf4
			(q.Px, q.Py, q.Celda) = (m.Px, m.Py, m.Celda);
			Ver(m.Celda & 0xff, m.Celda >> 8, q.Tipo, q.Dueno, false);   // 0x190(0)
			SonarEn(Datos.Unidades.SonidoMov[c.Tipo], m.Celda, 0x14);   // el sonido de su motor (0x4b921a)
			if (((int)m.Banderas >> 24 & 0x78) == 0)
				FronteraCombate++;
			q.BanderasObjeto = (int)m.Banderas;
			if ((q.BanderasObjeto & 0x84) == 0)
				DespachoCayendo(c);
		}

		/// <summary>0x3e4 = FUN_00405d94 (modo +0x71, etapa +0x6c, tablas 0x4b77a8 + modo·0x88): con +0x33 &amp; 0x40 (modo 3), sin vida y +0x6e par,
		/// humo 0x71 en (px − 6 + rand(12), py − 6 + rand(12)) en la capa 6 − rand(2) (rand() del CRT, FUN_00471bd9); sprite = base del tipo + la
		/// suma de la etapa; d = posición de la etapa + avance · (5 − +0x4e); altura +0x73 = +0x72 − (d girado por el rumbo 0).y; posición =
		/// ancla +0x64/+0x66 + d girado por su rumbo, envuelta. Altura &lt; 0 → se estrella (0x39c). Si no, con +0x4e en 0: +0x4e = 6 y la
		/// etapa sube hasta la última; en la última, +0x32 |= 0x20 y vuelve al vuelo (0x3e0 = FUN_00405d3e con azar(2) ≠ 0 del exe). Devuelve si
		/// se estrelló.</summary>
		bool ModoDeVuelo(Quieto q, Unidad c)
		{
			var m = c.Movil;
			var v = c.Vuelo;
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			int modo = v[0x71 - 0x5c], etapa = v[0x6c - 0x5c];
			if (((int)m.Banderas >> 24 & 0x40) != 0 && (short)c.Vida == 0 && v[0x6e - 0x5c] % 2 == 0)
			{
				var hx = Crt.Siguiente(12);
				var hy = Crt.Siguiente(12);
				var capa = 6 - Crt.Siguiente(2);
				Efectos.Efecto.Crear(EfectosGlobales, 0x71, 1, (short)(hx + m.Px - 6), (short)(hy + m.Py - 6), (byte)capa, 0x40, 0, w, h);
			}

			c.Sprite = (ushort)(Datos.Unidades.Sprite[c.Tipo] + Datos.Vuelo.SumaSprite[modo][etapa]);
			var k = (short)(5 - m.EsperaGiro);
			var (px, py) = Datos.Vuelo.Posicion[modo][etapa];
			var (ax, ay) = Datos.Vuelo.Avance[modo][etapa];
			short dx = (short)(px + ax * k), dy = (short)(py + ay * k);
			var alto = Logica.Unidades.Trig.RotarPorRumbo(0, dx, dy);
			v[0x73 - 0x5c] = (byte)(v[0x72 - 0x5c] - (byte)alto.Y);
			var r = Logica.Unidades.Trig.RotarPorRumbo(m.Rumbo, dx, dy);
			m.Px = Efectos.Efecto.Envolver((short)(S(v, 0x64) + r.X), w);
			m.Py = Efectos.Efecto.Envolver((short)(S(v, 0x66) + r.Y), h);
			(q.Px, q.Py) = (m.Px, m.Py);
			if ((sbyte)v[0x73 - 0x5c] < 0)
			{
				Estrellarse(q, c);
				return true;
			}

			if (m.EsperaGiro == 0)
			{
				m.EsperaGiro = 6;
				if (etapa < Datos.Vuelo.UltimaEtapa[modo])
					v[0x6c - 0x5c]++;
				else
				{
					var b = (int)m.Banderas | 0x200000;
					var extra = Azar.Siguiente(2) != 0;
					m.EsperaGiro = Datos.Unidades.Giro[c.Tipo];   // 0x3e0 = FUN_00405d3e (Logica.CombateAereo.RestaurarVuelo)
					q.Velocidad = Datos.Unidades.Velocidad[c.Tipo];
					m.Banderas = (Movil.Estado)(int)Logica.Unidades.CombateAereo.RestaurarVuelo(0, 0, (uint)b, extra).Banderas;
				}
			}

			return false;
		}

		/// <summary>Se ESTRELLA (0x39c = FUN_00407ad1): +0x32 &amp;= 0x9fbf; FUN_00418b98(1): 0x1ac (FUN_00407931: sin +0x32 &amp; 0x6040, +0x32 &amp;=
		/// 0xfa6e, +0x6f = la velocidad de su tipo, sin modo +0x30 |= 0x220000, TskAbort) y 0x248 (+0x30 |= 4 y a la cola de bajas); aviso,
		/// puntuación y ping son presentación; sin partes (0x22c). Luego la EXPLOSIÓN: un proyectil sin atacante del arma de su tabla
		/// (DAT_004b7684) de su punto al de un píxel arriba; 0x264 = FUN_00418cbb (efecto diferido 0x78 y los fragmentos 2 × 0x32 y 3 × 0x34);
		/// y el CRÁTER en su celda +0x34 (la del tick anterior; FUN_0043291c).</summary>
		void Estrellarse(Quieto q, Unidad c)
		{
			var m = c.Movil;
			int w = Mundo.Ancho * 24, h = Mundo.Alto * 24;
			var b = (int)m.Banderas & ~(0x6040 << 16);
			if ((b >> 16 & 0x6040) == 0)
			{
				b &= ~(0x0591 << 16);
				q.Velocidad = Datos.Unidades.Velocidad[c.Tipo];
				if ((b & 0x78000000) == 0)
					b |= 0x220000;
				c.Trabajos.Reiniciar((b & 0x800) != 0);
			}

			q.BanderasObjeto = b | 4;
			m.Banderas = (Movil.Estado)q.BanderasObjeto;
			if (!Cola.Contains(q))
				Cola.Add(q);
			AvisoDeMuerte(c, m.Celda);   // FUN_00418b98(1): el aviso de la muerte de su tipo
			PuntuarBaja(c.Tipo, c.Dueno, m.Px, m.Py);   // FUN_00418b98 → FUN_00462d1d(2, tipo)
			var arma = Datos.Vuelo.Explosion[c.Tipo - 45];
			var p = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(arma), m.Px, m.Py, m.Px, m.Py - 1, Azar, EfectoProyectil, w, h);
			Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = p, Arma = arma });
			Efectos.Efecto.CrearDiferido(EfectosGlobales, 0x78, 1, (short)m.Px, (short)m.Py, 3, 0x40, 5, 0, w, h);
			foreach (var (n, a, dato) in new[] { (2, 0x32, 2), (3, 0x34, 5) })
				foreach (var f in Logica.Unidades.Proyectil.Fragmentos(Datos.Armas.Proyectil(a), n, m.Px, m.Py, dato, Azar, EfectoProyectil, w, h, Crt))
					Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = f, Arma = a, Espera = f.Dato });
			SonarEn(0xb, m.Celda);   // 0x264 = FUN_00418cbb
			Craterizar(m.Celda & 0xff, m.Celda >> 8);
		}

		/// <summary>Despacho 0x1a8 = FUN_004079fc del avión que cae: sin trabajo, el ocio 0x398 = FUN_0040797a (con +0x32 &amp; 0x40, nada). Volver a
		/// servicio (0x41c = FUN_00407462) no ocurre en un modo (+0x33 &amp; 0x78). Su 0x418: el 45 no adquiere (FUN_004020eb); el 51 y el 52
		/// (FUN_00407419) solo con carga +0x70 y +0x4f en 0, y los demás (FUN_00407350) con el enlace 5 a ≤ 0xef px o +0x4f en 0: esa búsqueda
		/// y el ataque son FRONTERA. Luego la var 8 (250 la primera vez) baja 1; en 0, con base en el enlace 4, ir a posarse (0x3f0) es FRONTERA.</summary>
		void DespachoCayendo(Unidad c)
		{
			if (c.Trabajos.Actual != OpenArsenal.Motor.Unidades.Trabajos.NoJob)
			{
				FronteraCombate++;
				return;
			}

			var b = (int)c.Movil.Banderas;
			if ((b >> 16 & 0x40) != 0)
				return;
			if ((b >> 24 & 0x78) == 0)
			{
				FronteraCombate++;
				return;
			}

			var adquiere = c.Tipo switch
			{
				45 => false,
				51 or 52 => c.Vuelo[0x70 - 0x5c] != 0 && c.CuentaBarrido == 0,
				_ => c.Trabajos.Enlace<object>(5) is { } e5 && (ushort)DistanciaPx(c, e5) <= 0xef || c.CuentaBarrido == 0,
			};
			if (adquiere)
			{
				FronteraCombate++;
				return;
			}

			var espera = c.Trabajos.TryLeer(8, out var x) ? x : 0xfa;
			if ((short)espera == 0)
			{
				if (c.Trabajos.Enlace<object>(4) != null)
					FronteraCombate++;
			}
			else
				c.Trabajos.Fijar(8, (ushort)(espera - 1));
		}

		Unidades.Edificio.EfectosGolpe efectosGolpeEdificio => efectosGolpeEdificioCache ??= new Unidades.Edificio.EfectosGolpe
		{
			Mundo = Mundo,
			Fuego = SonarFuego,
			Guerra = (v, a) => EnGuerra(v.Dueno, a.Dueno),
			Puntuacion = (b, a) => Puntuar(a.Dueno, 6, b.Tipo, Palabra(b.Objeto?.Px ?? 0, b.Objeto?.Py ?? 0), b.Dueno),   // FUN_004628d2(atacante, 6, tipo, +0x10, dueño)
			PuntuacionFuego = (b, q) => Puntuar(DuenoDe(q), 6, b.Tipo, Palabra(b.Objeto?.Px ?? 0, b.Objeto?.Py ?? 0), b.Dueno),
			Morir = Destruir,
			Avistar = Avistar,
			Aviso = b => AvisarCerca(0xf4, b.Dueno, 0x28, b.X | b.Y << 8),   // FUN_00442f90(0xf4, dueño, 0x28, celda): "bajo ataque"
		};

		Unidades.Edificio.EfectosGolpe efectosGolpeEdificioCache;
	}
}
