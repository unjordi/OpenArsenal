using System.Linq;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	// Duelo aéreo: blanco, puntería, desvío y disparo.
	public sealed partial class Avion
	{
		int ArmaAire => Datos.VueloModos.Registro[Tipo - 0x2d][0];   // 0x3a0 = FUN_00404e2b

		// 0x418 = FUN_00407350 (46–50, 53): el blanco del enlace 5 a ≤ 0xef px; si no y sin enfriamiento (+0x4f), el avión enemigo (0x410) o
		// el blanco en tierra (0x414); si hay y se detiene (0x1ac), la voz 0x4b (con un armado en vuelo a menos de 0x168 px) y 0x2f4. Devuelve si atacó.
		bool Adquirir()
		{
			var b = Trabajos.Enlace<object>(5);
			if (b == null || (ushort)p.DistanciaPxVuelo(Px, Py, p.PosDe(b).X, p.PosDe(b).Y) > 0xef)
			{
				if (B4f != 0)
					return false;
				b = AvionMasCercano() ?? BlancoEnTierra();
				if (b == null)
					return false;
			}

			if (!Detener())
				return false;
			if (Partida.ArmadoDe(b) && Partida.EnVueloDe(b) && (ushort)p.DistanciaPxVuelo(Px, Py, p.PosDe(b).X, p.PosDe(b).Y) < 0x168)
				Voz(0x4b, Datos.Voces.CombateAereo[Tipo]);   // 0x274 / 0x27c: un armado en vuelo a menos de 0x168 px
			Atacar(b);
			return true;
		}

		// 0x418 = FUN_00407419 (51, 52): con carga (+0x70) y sin enfriamiento, solo el blanco en tierra (0x414), si se detiene y 0x2f4 lo acepta
		bool AdquirirBombardero()
		{
			if (Carga == 0 || B4f != 0)
				return false;
			var b = BlancoEnTierra();
			return b != null && Detener() && Atacar(b);
		}

		// 0x410 = FUN_004072b0: en la lista de vuelo, sin +0x33 &amp; 0x40, en guerra (0xe0) y enfrentable (0x408), el de menor distancia de
		// puntería (con signo) por debajo de 600; sin él, +0x4f = 0x19. El punto +0x68 queda en la puntería del elegido.
		object AvionMasCercano()
		{
			object mejor = null;
			var tope = (short)600;
			var punto = (Punto68, Punto6a);
			foreach (var o in p.Vuelo.ToArray())
			{
				if ((Partida.BanderasDe(o) & 0x40000000) != 0 || !p.EnGuerra(Dueno, Partida.DuenoDe(o)) || !Enfrentar(o, out var d) || d >= tope)
					continue;
				punto = (Punto68, Punto6a);
				tope = d;
				mejor = o;
			}

			if (mejor == null)
				B4f = 0x19;   // NOTA DEL REMAKE: sin elegido, el exe escribe en +0x68 una variable local sin inicializar; aquí (y en el arnés,
			else              // que salta ese guardado) queda lo que dejó la última puntería (FUN_004069fe) sobre un candidato
				(Punto68, Punto6a) = punto;
			return mejor;
		}

		// 0x408 = FUN_00406ae8: la puntería adelantada (FUN_004069fe) al blanco deja su punto en +0x68; distancia (Chebyshev) a ese punto &lt;
		// 0x259 y (giro &gt; 2, o el blanco más lento, o su +0x32 &amp; 2)
		bool Enfrentar(object t, out short d)
		{
			var giro = Punteria(t);
			d = (short)p.DistanciaPxVuelo(Px, Py, Punto68, Punto6a);
			return d < 0x259 && (giro > 2 || (byte)Partida.VelocidadDe(t) < Velocidad || (Partida.BanderasDe(t) & 0x20000) != 0);
		}

		// FUN_004069fe(blanco, arma, rumbo, posición, &amp;punto): punto = el blanco; giro = |rumbo hacia él (o el propio si da 0xff) − su
		// rumbo| en −8…8; con giro &gt; 6 su velocidad cuenta negativa; adelanto = |v|·distancia / (velocidad del proyectil (arma +3) − v); el
		// punto avanza eso en el rumbo del blanco (FUN_00405b26, envuelto). Devuelve el giro.
		int Punteria(object t)
		{
			var (tx, ty) = p.PosDe(t);
			int rt = Partida.RumboDe(t), v = (byte)Partida.VelocidadDe(t);
			var dist = p.DistanciaPxVuelo(Px, Py, tx, ty) & 0xffff;
			var h = p.RumboPx(Px, Py, tx, ty);
			if (h > 0xf)
				h = Rumbo;
			var s = (short)(h - rt);
			if (s >= 9)
				s -= 0x10;
			else if (s < -8)
				s += 0x10;
			var giro = System.Math.Abs((int)s);
			if (giro > 6)
				v = -v;
			var div = Datos.Armas.Registro[ArmaAire][3] - v;
			if (div == 0)
			{
				p.FronteraCombate++;   // el exe divide entre 0
				div = 1;
			}

			var (dx, dy) = CombateAereo.Avance(rt, System.Math.Abs(v) * dist / div, 1);
			Punto68 = Efectos.Efecto.Envolver((short)(tx + dx), AnchoPx);
			Punto6a = Efectos.Efecto.Envolver((short)(ty + dy), AltoPx);
			return (byte)giro;
		}

		// 0x414 = FUN_004071d8: el punto 2·0x54 px delante (FUN_00405b26, envuelto), en celdas (y con la altura +0x73 con signo); la espiral
		// 0x4c9978 hasta DAT_004c9878 (80) sobre la ocupación (FUN_00455e57): el primero en guerra y armado (0x8c), si no el primero en guerra
		// con 0x20; sin ninguno, +0x4f = 5
		object BlancoEnTierra()
		{
			var (dx, dy) = CombateAereo.Avance(Rumbo, 2, 0x54);
			var x = Efectos.Efecto.Envolver((short)(Px + dx), AnchoPx);
			var y = Efectos.Efecto.Envolver((short)(Py + dy), AltoPx);
			int cx = (short)(x / 24), cy = ((sbyte)Altura73 + y) / 24;
			object reserva = null;
			for (var i = 0; i <= 80; i++)
			{
				var (ox, oy) = Logica.Terreno.Espiral.Celdas[i];
				var o = p.OcupanteEn((short)(cx + ox), (short)(cy + oy));
				if (o == null || !p.EnGuerra(Dueno, Partida.DuenoDe(o)))
					continue;
				if (Partida.ArmadoDe(o))
					return o;
				if (reserva == null && Partida.Clase20De(o))
					reserva = o;
			}

			if (reserva == null)
				B4f = 5;
			return reserva;
		}

		// 0x2f4 = FUN_004074b3: si 0x310 lo acepta, enlace 3 = el blanco y empuja 0x17 (en vuelo, 0x38) o 0x18
		bool Atacar(object b)
		{
			if (b == null || !PuedeAtacar(b))
				return false;
			Trabajos.Enlazar(3, b);
			Trabajos.Empujar(Partida.EnVueloDe(b) ? 0x17 : 0x18);
			return true;
		}

		// 0x310 = FUN_00407b90 (53: FUN_00407e50, que suma la base solo con un blanco en vuelo): no a un sumergido (0x3c); distancia al
		// blanco + la del blanco a su base (0x3f4) ≤ lo que da el combustible (0x404 = FUN_0040617d)
		bool PuedeAtacar(object b)
		{
			if (Partida.SumergidoDe(b))
				return false;
			var (bx, by) = p.PosDe(b);
			var d = p.DistanciaPxVuelo(Px, Py, bx, by) & 0xffff;
			if ((Tipo != 53 || Partida.EnVueloDe(b)) && Base() is { } baseB)
				d += p.DistanciaPxVuelo(bx, by, p.PosDe(baseB).X, p.PosDe(baseB).Y) & 0xffff;
			var alcance = VelocidadTabla * (Combustible - 0x32);
			return alcance - d != 0 && d <= alcance;
		}

		// 0x420 = FUN_00406bab (combate aéreo, trabajo 0x17): con servicio (0x41c) o sin +0x32 &amp; 0x20, nada; sin blanco en el enlace 3 o
		// sin guerra con él, se detiene (0x1ac); con la variable 0x1d ≠ 0 la descuenta. Si no: +0x32 |= 0x10 (vuela hacia el punto +0x68),
		// velocidad de la tabla; si no lo puede enfrentar (0x408) se detiene; si sí, dispara (0x3fc) y por la distancia al blanco: ≥ 0xa9
		// espera 6; en (0x13, 0xa9) con desvío (FUN_00406aa8) &lt; 5 sigue y a ≤ 0x47, si es más rápido que el blanco, baja 1; si no,
		// +0x32 &amp;= ~0x10 y espera giro de la tabla · 8.
		void Duelo()
		{
			if (IrAServicio() || (B32 & 0x20) == 0)
				return;
			var b = Trabajos.Enlace<object>(3);
			if (b == null || !p.EnGuerra(Dueno, Partida.DuenoDe(b)))
			{
				Detener();
				return;
			}

			var e = Trabajos.TryLeer(0x1d, out var x) ? x : 0;
			if ((short)e != 0)
			{
				Trabajos.Fijar(0x1d, e - 1);
				return;
			}

			Banderas |= 0x100000;
			Velocidad = (byte)VelocidadTabla;
			if (!Enfrentar(b, out var dp))
			{
				Detener();
				return;
			}

			DispararDuelo(b, dp);
			var (bx, by) = p.PosDe(b);
			var d = (short)p.DistanciaPxVuelo(Px, Py, bx, by);
			if (d >= 0xa9)
			{
				Trabajos.Fijar(0x1d, 6);
				return;
			}

			if (d > 0x13 && Desvio(bx, by) < 5)
			{
				if (d <= 0x47 && Velocidad > (byte)Partida.VelocidadDe(b))
					Velocidad--;
				return;
			}

			Banderas &= ~0x100000u;
			Trabajos.Fijar(0x1d, GiroTabla << 3);
		}

		// FUN_00406aa8(rumbo, a, b): |rumbo hacia b − rumbo| en −8…8; si el rumbo hacia b es 0xff, el 0xff
		int Desvio(int bx, int by)
		{
			var h = p.RumboPx(Px, Py, bx, by);
			if (h > 0xf)
				return h;
			var s = (short)(h - Rumbo);
			if (s >= 9)
				s -= 0x10;
			else if (s < -8)
				s += 0x10;
			return System.Math.Abs((int)s);
		}

		// 0x3fc = FUN_00406b4a(blanco, distancia al punto): con arma aire-aire (0x3a0), a ≤ su alcance · 24 px y mirando EXACTAMENTE al punto
		// +0x68, 0x338 hacia él. El Jet 54 = FUN_00408175: con carga (+0x70), el blanco sin +0x33 &amp; 0x78, d ≤ alcance del arma 0x1a · 24 y
		// mirando al punto, la ráfaga 0x340 de cohetes (arma 0x1a, boca 0x4b7a55, paso 0x14, 2 tiros cada 2 ticks, recarga +0x54); si sale,
		// carga − 1; con esas condiciones no recurre a la común aunque no salga
		void DispararDuelo(object b, short d)
		{
			if (Tipo == 54 && Carga != 0 && (Partida.BanderasDe(b) & 0x78000000) == 0 && d <= Datos.Armas.Alcance[0x1a] * 0x18
				&& Rumbo == p.RumboPx(Px, Py, Punto68, Punto6a))
			{
				var rec = (short)Espera54;
				var salio = p.Rafaga340(null, 0x1a, Px, Py, (Punto68, Punto6a), Rumbo, Datos.VueloModos.BocaJet, 0x14, 2, 2, ref rec, this);
				Espera54 = (ushort)rec;
				if (salio)
					Carga--;
				return;
			}

			var arma = ArmaAire;
			if (arma == 0 || d > Datos.Armas.Registro[arma][10] * 0x18 || Rumbo != p.RumboPx(Px, Py, Punto68, Punto6a))
				return;
			p.DispararAvion(this, arma, Punto68, Punto6a);
		}

		int ArmaTierra => Datos.VueloModos.Registro[Tipo - 0x2d][1];   // 0x3a4 = FUN_00404e43
		bool Bombardero => Tipo is 50 or 51 or 52;                // 0x74 (medido: verdadero en 50–52)

		// 0x3a8: la bomba (byte +2 de la tabla de vuelo, FUN_00404e5b); mejorados (+0x30 &amp; 0x8000) 47/50 = 0x19 (FUN_00407d02) y 48 = 0x13
		// (FUN_00407db9); el 52 con +0x32 &amp; 8 = 0x14 (FUN_00407f55)
		int Bomba => Tipo switch
		{
			47 or 50 when (Banderas & 0x8000) != 0 => 0x19,
			48 when (Banderas & 0x8000) != 0 => 0x13,
			52 when (Banderas & 0x80000) != 0 => 0x14,
			_ => Datos.VueloModos.Registro[Tipo - 0x2d][2],
		};

		static int Recarga(int arma) => Datos.Armas.Registro[arma][0xc] | Datos.Armas.Registro[arma][0xd] << 8;

		// 0x404 = FUN_0040617d: 0 &lt; velocidad de la tabla · (combustible − 0x32) − d
		bool Alcanza(int d)
		{
			var alcance = VelocidadTabla * (Combustible - 0x32);
			return alcance - d != 0 && d <= alcance;
		}
	}
}
