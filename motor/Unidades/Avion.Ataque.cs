using System.Linq;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	// Ataque a tierra: pasada, ráfaga, bombardeo, exploración y órdenes de ataque.
	public sealed partial class Avion
	{
		// 0x434 = FUN_0040708f (pasada, trabajo 0x18): con servicio (0x41c) o sin +0x32 &amp; 0x20, nada; sin blanco (enlace 3) se detiene. Si
		// no, +0x68 = la posición del blanco y: los que no son bombarderos (0x74) toman el rumbo de entrada (0x40c) al punto subido su altura
		// (+0x73, con signo, envuelto en y); si no vale (&gt; 0xf) o es el opuesto al suyo (tabla 0x4ba3ec = rumbo + 8), el opuesto + 2; el
		// destino (0x3c4) es el punto + (−156, −180) (0x4b7826) girado por ese rumbo y con ese rumbo; la cima pasa a 0x19; el 53 pone +0x32
		// |= 0x40. Los bombarderos sin carga (+0x70) se detienen (y no planean); con ella, el punto baja su altura, destino él mismo con rumbo
		// libre y la cima pasa a 2. Luego el plan de aproximación (0x3f8).
		void Pasada()
		{
			if (IrAServicio() || (B32 & 0x20) == 0)
				return;
			var b = Trabajos.Enlace<object>(3);
			if (b == null)
			{
				Detener();
				return;
			}

			var (bx, by) = p.PosDe(b);
			(Punto68, Punto6a) = ((short)bx, (short)by);
			if (!Bombardero)
			{
				var y = Efectos.Efecto.Envolver((short)(Punto6a - (sbyte)Altura73), AltoPx);
				var h = RumboDeEntrada(Punto68, y);
				var opuesto = (Rumbo + 8) & 0xf;
				if (h > 0xf || h == opuesto)
					h = (opuesto + 2) & 0xf;
				var (rx, ry) = Trig.RotarPorRumbo(h, Datos.VueloModos.PosX[0][18], Datos.VueloModos.PosY[0][18]);
				FijarPunto((short)(Punto68 + rx), (short)(Punto6a + ry), h);
				Trabajos.Reemplazar(0x19);
				if (Tipo == 53)
					Banderas |= 0x400000;
			}
			else
			{
				if (Carga == 0)
				{
					Detener();
					return;
				}

				Punto6a = Efectos.Efecto.Envolver((short)(Punto6a - (sbyte)Altura73), AltoPx);
				FijarPunto(Punto68, Punto6a, 0xff);
				Trabajos.Reemplazar(2);
			}

			Plan();
		}

		// 0x40c = FUN_00406fc7(punto): simula dos vueltas desde la posición (pasos de velocidad × giro de la tabla, FUN_00405b26): girando a la
		// derecha (+1) devuelve el primer rumbo que ya mira al punto; si no, a la izquierda (−1); tras 16 intentos, 0xff
		int RumboDeEntrada(short x, short y)
		{
			int d = VelocidadTabla, k = GiroTabla, c = Rumbo, l = Rumbo, n = 0;
			(short X, short Y) pc = (Px, Py), pl = pc;
			(short X, short Y) Paso(int r, (short X, short Y) q)
			{
				var (dx, dy) = CombateAereo.Avance(r, d, k);
				return (Efectos.Efecto.Envolver((short)(q.X + dx), AnchoPx), Efectos.Efecto.Envolver((short)(q.Y + dy), AltoPx));
			}

			while (true)
			{
				if (p.RumboPx(pc.X, pc.Y, x, y) == c)
					return c;
				pc = Paso(c, pc);
				c = (c + 1) & 0xf;
				if (p.RumboPx(pl.X, pl.Y, x, y) == l)
					return l;
				pl = Paso(l, pl);
				n++;
				l = (l - 1) & 0xf;
				if (n > 0xf)
					return 0xff;
			}
		}

		// 0x428 = FUN_00406dea (trabajo 0x19; el 53 = FUN_00407ec2, sin servicio ni combustible y con el modo 4): con servicio, nada; sin
		// blanco vuela al punto +0x68 (0x3cc); si el combustible no alcanza al blanco (0x404) se detiene; si el blanco se movió (0x400) +0x32
		// |= 0x20 y saca; si no, con +0x32 &amp; 0x20, el modo 0 (0x3e8) y la cima pasa a 8 (ráfaga). La puntuación y la voz del 53 son
		// presentación.
		void IrAAtacar()
		{
			if (Tipo != 53 && IrAServicio())
				return;
			var b = Trabajos.Enlace<object>(3);
			if (b == null)
			{
				VolarAlPunto(Punto68, Punto6a);
				return;
			}

			var (bx, by) = p.PosDe(b);
			if (Tipo != 53 && !Alcanza(p.DistanciaPxVuelo(Px, Py, bx, by) & 0xffff))
			{
				Detener();
				return;
			}

			if (SeMovio(b))
			{
				Banderas |= 0x200000;
				Trabajos.Sacar();
			}
			else if ((B32 & 0x20) != 0)
			{
				CambiarModo(Tipo == 53 ? 4 : 0);
				Trabajos.Reemplazar(8);
				if (Tipo == 53)
				{
					p.PuntuarObjeto(Dueno, Px, Py, 0xf);   // FUN_00407ec2 → FUN_00462d3d(0xf): el kamikaze se lanza (−50)
					Voz(10, Datos.Voces.Derribado[Tipo]);   // 0x278 / 0x27c
				}
			}
		}

		// 0x400 = FUN_00406db8: el blanco es una unidad (0x24) y está a más de 0x24 px del punto +0x68
		bool SeMovio(object b)
		{
			if (b is not IOcupante { EsUnidad: true })
				return false;
			var (bx, by) = p.PosDe(b);
			return (ushort)p.DistanciaPxVuelo(bx, by, Punto68, Punto6a) > 0x24;
		}

		// 0x3cc = FUN_00406767(punto): si se detiene, destino (0x3c4) el punto con rumbo libre y la cima pasa a 0x34
		public void Orden3cc(short x, short y) => VolarAlPunto(x, y);

		/// <summary>0x2f4 = FUN_004074b3 (la orden de atacar a un blanco).</summary>
		public bool OrdenAtacar(object b) => Atacar(b);

		/// <summary>0x2f8 = FUN_00419d23(blanco), la orden de atacar del jugador: si 0x310 lo acepta y se detiene (0x1ac), 0x2f4 y el acuse 0x280(1)
		/// (<see cref="Partida.AcuseDeOrden"/>); si 0x310 no lo acepta, 0x30c no hace nada en un avión.</summary>
		public void OrdenAtacarDelJugador(object b)
		{
			if (b == null || !PuedeAtacar(b) || !Detener())
				return;
			if (Atacar(b))
				p.AcuseDeOrden(Dueno, Banderas, Celda, Tipo, 1);
		}

		void VolarAlPunto(short x, short y)
		{
			if (!Detener())
				return;
			FijarPunto(x, y, 0xff);
			Trabajos.Reemplazar(0x34);
		}

		// 0x424 (trabajo 8): FUN_00406cde (45, 46, 49, 51–53): con la etapa (+0x6c) &lt; 7, la recarga +0x54 en 0 y la etapa &gt; 1: recarga 3 y un
		// proyectil del arma de tierra (0x3a4) al punto +0x68 desplazado ((etapa − 3)·2 − giro / 3)·10 px de lado (byte) girado por el rumbo
		// con la escala +0x18 (FUN_00405028; 1,0 con la perspectiva apagada, medido); con la etapa ≥ 7 saca el trabajo. 47 y 50 = FUN_00407d50:
		// mejorados (+0x30 &amp; 0x8000) con carga y etapa 3–5 lanzan la ráfaga 0x340 (FUN_0041a1bc = Partida.Rafaga340) del arma 0x19 desde su
		// posición hacia el punto +0x68 con su rumbo, la boca 0x4b7a50 (Datos.VueloModos.BocaRafaga), paso 0x14, 2 tiros cada 5 ticks y la
		// recarga +0x54; si sale, carga − 1 (en la etapa ≤ 2, nada); si no, la base. 54 = FUN_00408108: con la etapa &lt; 7, carga y etapa ≥ 3,
		// la misma ráfaga con la boca 0x4b7a55 (sin mirar si está mejorado); si no, la base. 48 = FUN_00407dc7: en la etapa 4 con la recarga en 0 y
		// carga, la bomba (0x3a8) al punto, carga − 1, recarga de la bomba; luego la base.
		void Rafaga()
		{
			if (Tipo == 54 && Etapa < 7 && Carga != 0 && Etapa >= 3)   // FUN_00408108: cohetes (arma 0x19, boca 0x4b7a55) en vez de la común
			{
				var rec = (short)Espera54;
				var salio = p.Rafaga340(null, 0x19, Px, Py, (Punto68, Punto6a), Rumbo, Datos.VueloModos.BocaJet, 0x14, 2, 5, ref rec, this);
				Espera54 = (ushort)rec;
				if (salio)
					Carga--;
				return;
			}

			if (Tipo is 47 or 50 && (Banderas & 0x8000) != 0 && Carga != 0 && Etapa <= 5)
			{
				if (Etapa > 2)
				{
					var rec = (short)Espera54;
					var salio = p.Rafaga340(null, 0x19, Px, Py, (Punto68, Punto6a), Rumbo, Datos.VueloModos.BocaRafaga, 0x14, 2, 5, ref rec, this);
					Espera54 = (ushort)rec;
					if (salio)
						Carga--;
				}

				return;
			}

			if (Tipo == 48 && Espera54 == 0 && Etapa == 4 && Carga != 0)
			{
				var bomba = Bomba;
				p.LanzarAvion(this, bomba, Punto68, Punto6a);
				p.SonidoArma(bomba, Celda);
				Carga--;
				Espera54 = (ushort)Recarga(bomba);
			}

			if (Etapa >= 7)
			{
				Trabajos.Sacar();
				return;
			}

			if ((short)Espera54 != 0 || Etapa <= 1)
				return;
			Espera54 = 3;
			var lado = (sbyte)(byte)(((Etapa - 3) * 2 - Giro / 3) * 10);
			var (rx, ry, _) = Trig.RotarConEscala(Rumbo, lado, 0, 0, 1f);
			p.LanzarAvion(this, ArmaTierra, (short)(Punto68 + rx), (short)(Punto6a + ry));
			p.SonidoArma(ArmaTierra, Celda);
		}

		// 0x42c = FUN_00406e94 (trabajo 0x1b; el 52 = FUN_00407f73): la bomba (0x3a8) por la 0x338 hacia (x, y + altura +0x73 con signo);
		// si sale, carga − 1 y en 0 vuelve a su base (enlace 4, 0x3f0) o se detiene; el 52 sin carga apaga +0x32 &amp; 8 (la puntuación es
		// presentación)
		void Bombardear()
		{
			if (p.DispararAvion(this, Bomba, Px, (short)((sbyte)Altura73 + Py)))
			{
				Carga--;
				if (Carga == 0)
				{
					if (Trabajos.Enlace<object>(4) is { } b)
						Volver(b);
					else
						Detener();
				}
			}

			if (Tipo == 52 && Carga == 0)
			{
				if ((Banderas & 0x80000) != 0)
					p.PuntuarObjeto(Dueno, Px, Py, 0xc);   // FUN_00407f73 → FUN_00462d3d(0xc): la bomba atómica (−1000)
				Banderas &= ~0x80000u;
			}
		}

		// 0x430 = FUN_00406ef8 (trabajo 2): a más de 0x14 px del punto +0x68, con servicio, nada. A ≤ recarga de la bomba de la tabla (byte +2)
		// · carga · velocidad / 2 y mirando exactamente al punto: destino (0x3c4) = el punto reflejado (punto + (punto − posición), deltas
		// toroidales) con rumbo libre, la cima pasa a 0x1b y el plan (0x3f8)
		void AproximarBombardeo()
		{
			var d = (short)p.DistanciaPxVuelo(Px, Py, Punto68, Punto6a);
			if (d > 0x14 && IrAServicio())
				return;
			var rec = Recarga(Datos.VueloModos.Registro[Tipo - 0x2d][2]);
			if (d > (short)((int)((uint)rec * Carga * Velocidad) / 2) || Rumbo != p.RumboPx(Px, Py, Punto68, Punto6a))
				return;
			var (dx, dy) = p.DeltaVuelo(Px, Py, Punto68, Punto6a);
			FijarPunto((short)(dx + Punto68), (short)(dy + Punto6a), 0xff);
			Trabajos.Reemplazar(0x1b);
			Plan();
		}

		// 0x2b4 = FUN_004067ed (trabajo 0x34, 46–53): en modo normal, con servicio o si adquiere (0x418), nada; con +0x32 &amp; 0x20: en el punto
		// +0x60 saca el trabajo, si no el plan (0x3f8)
		void IrAlPunto()
		{
			if ((B33 & 0x78) == 0 && (IrAServicio() || (Tipo is 51 or 52 ? AdquirirBombardero() : Adquirir())))
				return;
			if ((B32 & 0x20) == 0)
				return;
			if (Px == P60 && Py == P62)
				Trabajos.Sacar();
			else
				Plan();
		}

		// 0x2b4 del 45 = FUN_00406842 (trabajo 0x34, explorador): en modo normal y sin enfriamiento (+0x4f): el avión enemigo más cercano en
		// celdas (0x158 = FUN_00455384, alcance 0x14; deja la espera en +0x4f) y luego +0x4f = 0x18 / velocidad de la tabla; si es armado (0x8c)
		// el campamento lo avista (FUN_00422fa2) y, si además es antiaéreo (0x48) y hay base (enlace 4), vuelve a ella (0x3f0) y suena la voz 10; si no, lo mismo con el blanco en tierra (0x414); luego, con servicio (0x41c), nada. Con +0x32 &amp; 0x20: en el punto
		// +0x60, ángulo var 0x13 (si falta, (8 − rumbo)·360/16, en 0…359), el siguiente punto del círculo de radio 6 alrededor de su celda
		// (0x2b8 = FUN_00419d9b) como destino (0x3c0 = FUN_004066d3: centro de la celda, rumbo libre) y la cima pasa a 0x34; si no, el plan.
		void Explorar()
		{
			if ((B33 & 0x78) == 0 && B4f == 0)
			{
				var c = AvionEnCeldas(0x14);
				B4f = (byte)(0x18 / VelocidadTabla);
				if (Avistado(c) || Avistado(BlancoEnTierra()) || IrAServicio())
					return;
			}

			if ((B32 & 0x20) == 0)
				return;
			if (Px != P60 || Py != P62)
			{
				Plan();
				return;
			}

			if (!Trabajos.TryLeer(0x13, out _))
			{
				var a = (8 - Rumbo) * 0x168 / 0x10;
				Trabajos.Fijar(0x13, a < 0 ? a + 0x168 : a);
			}

			int? angulo = Trabajos.TryLeer(0x13, out var v) ? v : null;
			var (x, y) = TrabajosCombate.PuntoEnCirculo(ref angulo, 6, (Celda & 0xff, Celda >> 8), p.Azar);
			Trabajos.Fijar(0x13, angulo.Value);
			var (cx, cy) = p.Mundo.Envolver(x, y);
			FijarPunto((short)((byte)cx * 24 + 12), (short)((byte)cy * 24 + 12), 0xff);
			Trabajos.Reemplazar(0x34);
		}

		// el blanco hallado por el explorador: armado → avistado; antiaéreo (0x48: unidades 5, 22, 23, 40, 46–50, 53, 54) con base → vuelve
		bool Avistado(object c)
		{
			if (c == null || !Partida.ArmadoDe(c))
				return false;
			p.AvistarObjeto(Dueno, c);
			if (!(c is IOcupante { EsUnidad: true } && Partida.TipoDe(c) is 5 or 22 or 23 or 40 or (>= 46 and <= 50) or 53 or 54))
				return false;
			var b = Trabajos.Enlace<object>(4);
			if (b == null)
				return false;
			Volver(b);
			Voz(10, Datos.Voces.Accion[Tipo]);   // 0x26c / 0x27c
			return true;
		}

		// 0x158 = FUN_00455384(alcance, &amp;+0x4f): en la lista de vuelo, sin +0x33 &amp; 0x40 y en guerra (0xe0), el de menor distancia en
		// celdas (FUN_0043121b, byte) por debajo de 0x3f; +0x4f = distancia·4 (byte, mínimo 10); el blanco si la distancia ≤ alcance (sin
		// ninguno, 0x3f &gt; alcance). Con el editor (DAT_004d6678 &amp; 8) no busca.
		object AvionEnCeldas(int alcance)
		{
			object mejor = null;
			var d = 0x3f;
			foreach (var o in p.Vuelo)
			{
				if ((Partida.BanderasDe(o) & 0x40000000) != 0 || !p.EnGuerra(Dueno, Partida.DuenoDe(o)))
					continue;
				var c = p.CeldaDe(o);
				var x = (byte)p.Mundo.Distancia(c & 0xff, c >> 8, Celda & 0xff, Celda >> 8);
				if (x < d)
					(d, mejor) = (x, o);
			}

			var e = (byte)(d << 2);
			B4f = e < 10 ? (byte)10 : e;
			return d <= alcance ? mejor : null;
		}

		// 0x41c = FUN_00407462: necesita reparación (0x344 = FUN_004195cd), en modo normal, con base y si se detiene: vuelve
		bool IrAServicio()
		{
			if (!p.NecesitaRepararAvion(this) || (B33 & 0x78) != 0 || Trabajos.Enlace<object>(4) is not { } b || !Detener())
				return false;
			Volver(b);
			return true;
		}

		// 0x394 = FUN_0040663b: sin servicio y con +0x32 &amp; 0x20: en el punto +0x60/+0x62 saca el trabajo; si no, el plan de aproximación
		// (0x3f8)
		void Espera()
		{
			if (IrAServicio() || (B32 & 0x20) == 0)
				return;
			if (Px == P60 && Py == P62)
				Trabajos.Sacar();
			else
				Plan();
		}
	}
}
