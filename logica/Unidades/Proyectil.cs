using System;
using System.Collections.Generic;

namespace OpenArsenal.Logica.Unidades
{
	// PROYECTIL (clase Missile del exe, vtable 0x4abf90): vuelo en píxeles de un disparo según su fila de la tabla de armas 0x4bc3c2.
	// · Crear (FUN_0044490c, vslot 0x20): blanco dispersado ±d al azar, distancia Chebyshev topada en alcance·24, rumbo de 16, Bresenham
	//   en píxeles, amplitud del arco = distancia · arco / 100, capa de dibujo y sprites por rumbo.
	// · Disparar (FUN_004447fd): proyectil de un arma hacia un punto; d = distancia · (+6) / (alcance · 24), arco = +5.
	// · Fragmento (FUN_00444884): proyectil lanzado sobre su propio origen (d = +6, arco = +5 + azar(+5)), sprite al azar entre +0xb
	//   variantes.
	// · Paso (FUN_00444fe7, vslot 0x24): anima el cuadro, acelera, avanza Vel píxeles por Bresenham, recalcula la altura del arco
	//   (Seno(restante · 180 / total, amplitud)) y emite la estela de humo.
	// · AlMorir (FUN_00444f8a, vslot 0x14): con la bandera 0x10, la sombra del proyectil en vuelo; la vslot 0x14 es el alta en la vista
	//   de cada cuadro (la porta Presentacion.Vista.VistaProyectil.Alta), no la caída.
	// · Toroide: con el tamaño del mundo en píxeles, las coordenadas se envuelven como FUN_0047ae16/0047ae37 (x &gt; ancho → − ancho,
	//   x &lt; 0 → + ancho) y los deltas como FUN_0043130f/0043133b (más de medio mundo → por el otro lado); sin tamaño, plano.
	// · Azar: Crear usa el generador del exe (FUN_00471b0f); la estela de Paso, el que se le pase (en el exe, rand() vía FUN_00471bd9).
	public sealed class Proyectil
	{
		public const int SinEfecto = 0x93;

		// fila de la tabla de armas 0x4bc3c2 (0x1e bytes) con lo que lee el proyectil
		public sealed class Arma
		{
			public int Sprite;          // +0x00
			public int Cuadros;         // +0x02 cuadros de la animación
			public int VelMax;          // +0x03 píxeles por tick
			public int Acel;            // +0x04 ticks entre cada +1 de velocidad (0 = sale a VelMax)
			public int Arco;            // +0x05 % de la distancia
			public int Vuelo;           // +0x06 (short) dispersión al alcance máximo
			public int Alcance;         // +0x0a celdas
			public int Variantes;       // +0x0b
			public int EfectoLanzar = SinEfecto; // +0x0f
			public int Estela = SinEfecto;       // +0x12
			public int Sprite2;         // +0x14 (short)
			public int EstelaDx, EstelaDy, EstelaDz; // +0x16, +0x17, +0x18
			public int Banderas;        // +0x1a (word)

			/// <summary>Desde el registro de 0x1e bytes de la tabla 0x4bc3c2.</summary>
			public static Arma DeRegistro(byte[] r) => new()
			{
				Sprite = r[0] | r[1] << 8, Cuadros = r[2], VelMax = r[3], Acel = r[4], Arco = r[5], Vuelo = (short)(r[6] | r[7] << 8),
				Alcance = r[10], Variantes = r[11], EfectoLanzar = r[0xf], Estela = r[0x12], Sprite2 = (short)(r[0x14] | r[0x15] << 8),
				EstelaDx = (sbyte)r[0x16], EstelaDy = (sbyte)r[0x17], EstelaDz = (sbyte)r[0x18], Banderas = r[0x1a] | r[0x1b] << 8,
			};
		}

		public readonly struct Efecto
		{
			public readonly int Tipo, X, Y, Capa;
			public Efecto(int tipo, int x, int y, int capa) { Tipo = tipo; X = x; Y = y; Capa = capa; }
		}

		public enum Especial { Ninguno, Onda, Napalm }

		public readonly Arma A;
		public int X, Y;                    // +0x10, +0x12 (Y incluye la altura del arco)
		public int Sprite, Sprite2;         // +0x14, +0x2e
		public int Rumbo, Vel, EsperaAcel, Cuadro; // +0x1e, +0x1f, +0x20, +0x21
		public int Escalon;                 // +0x23 (sbyte): escalón de sprite de la bandera 0x40
		public int EstelaX, EstelaY, EstelaZ; // +0x24, +0x25, +0x26 (sbyte)
		public int Restante, Total;         // +0x28, +0x2a
		public int Err, Alt, Amplitud, Altura; // +0x30, +0x32, +0x34, +0x36
		public int Ax, Ay, Sx, Sy;          // +0x38, +0x3a, +0x3c, +0x3d
		public int Capa;                    // +9
		public int Dato;                    // +0x2c

		readonly int ancho, alto;   // mundo en píxeles (0 = sin envoltura)

		Proyectil(Arma a, int ancho, int alto)
		{
			A = a;
			this.ancho = ancho;
			this.alto = alto;
		}

		static int Envolver(int v, int t) => t == 0 ? v : (short)v > t ? (short)v - t : (short)v < 0 ? (short)v + t : (short)v;
		static int Delta(int a, int b, int t)
		{
			var d = (short)b - (short)a;
			return t == 0 ? d : d > t / 2 ? d - t : d < -(t / 2) ? d + t : d;
		}

		int Dx(int a, int b) => Delta(a, b, ancho);
		int Dy(int a, int b) => Delta(a, b, alto);

		public bool Llego => Restante == 0;

		/// <summary>El estado en vuelo, para guardarlo (el arma va aparte).</summary>
		public int[] Exportar() => new[] { X, Y, Sprite, Sprite2, Rumbo, Vel, EsperaAcel, Cuadro, Escalon, EstelaX, EstelaY, EstelaZ, Restante, Total,
			Err, Alt, Amplitud, Altura, Ax, Ay, Sx, Sy, Capa, Dato };

		/// <summary>Un proyectil en vuelo con el estado de <see cref="Exportar"/>.</summary>
		public static Proyectil Importar(Arma a, int[] v, int ancho, int alto) => new(a, ancho, alto)
		{
			X = v[0], Y = v[1], Sprite = v[2], Sprite2 = v[3], Rumbo = v[4], Vel = v[5], EsperaAcel = v[6], Cuadro = v[7], Escalon = v[8],
			EstelaX = v[9], EstelaY = v[10], EstelaZ = v[11], Restante = v[12], Total = v[13], Err = v[14], Alt = v[15], Amplitud = v[16],
			Altura = v[17], Ax = v[18], Ay = v[19], Sx = v[20], Sy = v[21], Capa = v[22], Dato = v[23],
		};

		// FUN_004447fd: d = Chebyshev(origen, blanco) · Vuelo / (Alcance · 24)
		public static Proyectil Disparar(Arma a, int ox, int oy, int tx, int ty, IAzar azar, Action<Efecto> efecto = null, int ancho = 0,
			int alto = 0)
		{
			var p = new Proyectil(a, ancho, alto) { Sprite = a.Sprite };
			var dist = Math.Max(Math.Abs(p.Dx(ox, tx)), Math.Abs(p.Dy(oy, ty))) & 0xffff;
			var d = (short)(dist * (short)a.Vuelo / (a.Alcance * 0x18));
			p.Crear(ox, oy, tx, ty, d, a.Arco, azar, efecto);
			return p;
		}

		// FUN_00444884: sin atacante; dato = la espera (+0x2c) antes de su primer paso. Variante de sprite y arco los sortea con rand() del CRT
		// (FUN_00471bd9: <paramref name="crt"/>, o <paramref name="azar"/> si no se da); la dispersión de Crear, con el generador del exe.
		public static Proyectil Fragmento(Arma a, int x, int y, int dato, IAzar azar, Action<Efecto> efecto = null, int ancho = 0,
			int alto = 0, IAzar crt = null)
		{
			crt ??= azar;
			var p = new Proyectil(a, ancho, alto) { Dato = dato };
			p.Sprite = (short)(Azar(crt, a.Variantes) * a.Cuadros + a.Sprite);
			var arco = Azar(crt, a.Arco) + a.Arco;
			p.Crear(x, y, x, y, (short)a.Vuelo, arco, azar, efecto);
			return p;
		}

		// RACIMO (FUN_00444b99): n fragmentos del mismo tipo en (x, y); el k-ésimo lleva dato + 2k.
		public static System.Collections.Generic.List<Proyectil> Fragmentos(Arma a, int n, int x, int y, int dato, IAzar azar,
			Action<Efecto> efecto = null, int ancho = 0, int alto = 0, IAzar crt = null)
		{
			var l = new System.Collections.Generic.List<Proyectil>();
			for (var k = 0; k < (byte)n; k++)
				l.Add(Fragmento(a, x, y, (short)(dato + k * 2), azar, efecto, ancho, alto, crt));
			return l;
		}


		static int Azar(IAzar azar, int n) => n < 2 ? 0 : azar.Siguiente(n);

		// FUN_0044490c
		void Crear(int ox, int oy, int tx, int ty, int d, int arco, IAzar azar, Action<Efecto> efecto)
		{
			X = Envolver(ox, ancho);
			Y = Envolver(oy, alto);
			var n = d * 2 + 1;
			tx = Envolver(Azar(azar, n) + (tx - d), ancho);
			ty = Envolver(Azar(azar, n) + (ty - d), alto);
			var dist = Math.Max(Math.Abs(Dx(X, tx)), Math.Abs(Dy(Y, ty)));
			if (A.Alcance * 0x18 < dist)
				Restante = A.Alcance * 0x18;
			else if (dist == 0)
			{
				ty = Envolver(ty + 1, alto);
				Restante = 1;
			}
			else
				Restante = dist;
			Total = Restante;
			EsperaAcel = A.Acel;
			Vel = A.Acel == 0 ? A.VelMax : 0;
			Cuadro = 0;
			Rumbo = Unidades.Rumbo.DesdeDelta(Dx(X, tx), Dy(Y, ty));
			if (Rumbo > 15)
				Rumbo = 0;
			if (Sprite != 0 && (A.Banderas & 1) != 0)
				Sprite += A.Cuadros * Rumbo;
			int dx = Dx(X, tx), dy = Dy(Y, ty);
			Ax = Math.Abs(dx);
			Sx = dx < 1 ? -1 : 1;
			Ay = Math.Abs(dy);
			Sy = dy < 1 ? -1 : 1;
			Err = Ay < Ax ? Ay * 2 - Ax : Ax * 2 - Ay;
			Altura = 0;
			Amplitud = Total * arco / 100;
			Alt = (A.Banderas & 0x200) != 0 ? Ay : 2;
			Capa = (A.Banderas & 2) != 0 ? 6 : (A.Banderas & 8) != 0 ? 1 : 4;
			Escalon = (A.Banderas & 0x40) != 0 ? -2 : 0;
			Sprite2 = A.Sprite2;
			if (Sprite2 != 0)
				Sprite2 += Rumbo * 4;
			if (A.EfectoLanzar != SinEfecto)
				efecto?.Invoke(new Efecto(A.EfectoLanzar, X, Y, Capa));
			if (Sprite2 != 0 || A.Estela != SinEfecto)
			{
				// el desplazamiento de la estela gira por el rumbo con la escala del objeto (FUN_00405028, escala 1)
				var (rx, ry, rz) = Trig.RotarConEscala(Rumbo, (sbyte)A.EstelaDx, (sbyte)A.EstelaDy, (sbyte)A.EstelaDz, 1f);
				EstelaX = rx;
				EstelaY = (sbyte)(ry + rz);
				EstelaZ = (sbyte)A.EstelaDx / 4;
			}
		}

		// FUN_00444fe7: un tick de vuelo. Devuelve el especial que sustituye al vuelo normal (bandera 0x100 → onda, vslot 0x2c;
		// bandera 0x80 → napalm, vslot 0x30) o Ninguno.
		public Especial Paso(IAzar azar, Action<Efecto> efecto = null)
		{
			if (++Cuadro >= A.Cuadros)
				Cuadro = 0;
			if (Vel < A.VelMax)
			{
				if (EsperaAcel == 0)
				{
					Vel++;
					EsperaAcel = A.Acel;
				}
				else
					EsperaAcel--;
			}

			var r = Restante;
			if (r < Vel)
				Vel = r;
			Restante = r - Vel;
			if ((A.Banderas & 0x100) != 0)
				return Especial.Onda;
			int mx = 0, my = 0;
			if (Ay < Ax)
			{
				mx = Sx * Vel;
				for (var k = 0; k < Vel; k++)
					if (Err < 0)
						Err += Ay * 2;
					else
					{
						Err += (Ay - Ax) * 2;
						my += Sy;
					}
			}
			else
			{
				my = Sy * Vel;
				for (var k = 0; k < Vel; k++)
					if (Err < 0)
						Err += Ax * 2;
					else
					{
						Err += (Ax - Ay) * 2;
						mx += Sx;
					}
			}

			if ((A.Banderas & 0x200) != 0)
				Alt -= my;
			X += mx;
			Y += Altura + my;
			var ang = (int)((ulong)(uint)Restante * 0xb4 / (ulong)Total);
			var h = Trig.Seno((short)ang, (short)Amplitud);
			Y -= (short)h;
			Altura = (short)h;
			X = Envolver(X, ancho);   // FUN_0047ae58
			Y = Envolver(Y, alto);
			if ((A.Banderas & 0x80) != 0)
				return Especial.Napalm;
			if ((A.Banderas & 0x40) != 0 && Escalon < 2 - ang / 0x24)
			{
				Sprite += 0x10;
				Escalon++;
				if (Sprite2 != 0)
					Sprite2 += 0x40;
			}

			if (A.Estela != SinEfecto)
			{
				var ex = Azar(azar, 8) - 4 + (sbyte)EstelaX + X;
				var ey = Azar(azar, 8) - 4 + (short)(EstelaZ * Escalon + EstelaY) + Y;
				efecto?.Invoke(new Efecto(A.Estela, ex, ey, Capa - 1));
			}

			return Especial.Ninguno;
		}

		// FUN_00444f8a: con la bandera 0x10, la sombra en vuelo (Cuadro + Sprite) bajo el proyectil (capa 3); ver VistaProyectil.Alta
		public Efecto? AlMorir()
		{
			if ((A.Banderas & 0x10) == 0)
				return null;
			var s = (Alt + Altura) / 3;
			return new Efecto(Cuadro + Sprite, X + s, Y + Alt + Altura + s, 3);
		}
	}
}
