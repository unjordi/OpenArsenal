using System.Collections.Generic;
using TablaEfectos = OpenArsenal.Motor.Datos.Efectos;

namespace OpenArsenal.Motor.Efectos
{
	/// <summary>Efecto del exe (clase de 0x28 bytes, vtable 0x4abfc8): animación de sprites de la tabla 0x4bca18 en una posición en px.
	/// Vive en una lista enlazada por +0x24: la global (DAT_004cadc0) o la de un objeto (+0x44, sus partes animadas).</summary>
	public sealed class Efecto
	{
		public const byte Vaiven = 1, Reversa = 2, Deriva = 4, Relativo = 8, Animando = 0x10, Siempre = 0x20, Desechable = 0x40, Diferido = 0x80;

		public byte[] Raiz = new byte[2];                 // FUN_004542bb (2 B sin uso)
		public byte B8, Capa;                             // +0x8, +0x9
		public ushort W0a, W0c;                           // +0xa, +0xc
		public short X, Y;                                // +0x10, +0x12: px (relativos al objeto con Relativo)
		public ushort Sprite;                             // +0x14
		public ushort Espera;                             // +0x1c: ticks hasta el siguiente cuadro
		public byte Tipo, Dueno, Banderas, Restantes;     // +0x1e, +0x1f, +0x20, +0x21
		public byte Ini, Fin;                             // +0x22, +0x23: cuadros desde la base

		int Base => TablaEfectos.Primero[Tipo];

		Efecto() { }

		/// <summary>Constructor FUN_00445fc1: base del objeto (FUN_0046f89e), cuadros 0..último, sprite base y espera del tipo.</summary>
		public Efecto(byte tipo, byte dueno, short x, short y, byte capa, byte banderas)
		{
			Tipo = tipo;
			Dueno = dueno;
			Capa = capa;
			Banderas = banderas;
			Fin = (byte)(TablaEfectos.Ultimo[tipo] - TablaEfectos.Primero[tipo]);  // FUN_00446059
			X = x;
			Y = y;
			Sprite = TablaEfectos.Primero[tipo];
			Espera = TablaEfectos.Ritmo[tipo];
		}

		/// <summary>Arma la animación (FUN_00446073): conserva Relativo, suma <paramref name="banderas"/>; recorre los cuadros
		/// <paramref name="veces"/> veces (el doble con Vaiven); con 0 veces solo se anima con Siempre. Pone el primer cuadro.</summary>
		public void Armar(int veces, int banderas)
		{
			var b = (byte)(Banderas & Relativo | banderas);
			var c = (byte)((byte)(Fin - Ini + 1) * veces);
			Banderas = b;
			if ((banderas & Vaiven) != 0)
				c = (byte)(c * 2);
			if (c != 0 || (banderas & Siempre) != 0)
			{
				if (c != 0)
					c--;
				Banderas = (byte)(b | Animando);
			}
			Restantes = c;
			Sprite = (ushort)(Base + ((Banderas & Reversa) == 0 ? Ini : Fin));
			Espera = TablaEfectos.Ritmo[Tipo];
		}

		/// <summary>Un tick de la animación (FUN_004461ea): al vencer la espera avanza un cuadro (hacia adelante o en reversa, con
		/// vaivén o en bucle) y, con Deriva, se desplaza por la tabla 0x4bcd90; sin cuadros restantes deja de animarse.</summary>
		public void Tick(int anchoPx, int altoPx)
		{
			if (Espera != 0)
			{
				Espera--;
				return;
			}
			var b = Banderas;
			Espera = TablaEfectos.Ritmo[Tipo];
			if ((b & Siempre) != 0)
				Restantes++;
			if (Restantes == 0)
			{
				Banderas = (byte)(b & ~Animando);
				return;
			}
			Restantes--;
			if ((b & Diferido) != 0)
			{
				Banderas = (byte)(b & ~Diferido);
				Sprite = (ushort)(Base + ((b & Reversa) == 0 ? Ini : Fin));
			}
			if ((Banderas & Reversa) == 0)
				Adelante();
			else
				Atras();
			if ((Banderas & Deriva) != 0)
				Derivar(anchoPx, altoPx);
		}

		void Adelante()  // FUN_00446154
		{
			if (Sprite < Fin + Base)
				Sprite++;
			else if ((Banderas & Vaiven) == 0)
				Sprite = (ushort)(Ini + Base);
			else
			{
				Sprite--;
				Banderas |= Reversa;
			}
		}

		void Atras()  // FUN_00446107
		{
			if (Ini + Base < Sprite)
				Sprite--;
			else if ((Banderas & Vaiven) == 0)
				Sprite = (ushort)(Fin + Base);
			else
			{
				Sprite++;
				Banderas = (byte)(Banderas & ~Reversa);
			}
		}

		void Derivar(int anchoPx, int altoPx)  // FUN_004461a1
		{
			var k = (short)(Sprite - Base);
			if (k > 0x1f)
				k = 0x1f;
			X = Envolver((short)(X + TablaEfectos.DerivaX[k + 1]), anchoPx);   // k = −1: un cuadro con vaivén, base − 1
			Y = Envolver((short)(Y + TablaEfectos.DerivaY[k + 1]), altoPx);
		}

		/// <summary>Envoltura de un px (FUN_0047ae16 / FUN_0047ae37): mayor que el tamaño en px resta, negativo suma.</summary>
		public static short Envolver(short v, int tam) => (short)(v > tam ? v - tam : v < 0 ? v + tam : v);

		/// <summary>Crea, arma y mete AL FRENTE de la lista (FUN_00446558); sin Relativo envuelve la posición.</summary>
		public static Efecto Crear(List<Efecto> lista, byte tipo, int veces, short x, short y, byte capa, int banderas, byte dueno,
			int anchoPx, int altoPx)
		{
			if ((banderas & Relativo) == 0)
			{
				x = Envolver(x, anchoPx);
				y = Envolver(y, altoPx);
			}
			var e = new Efecto(tipo, dueno, x, y, capa, (byte)banderas);
			e.Armar(veces, (byte)banderas);
			lista.Insert(0, e);
			return e;
		}

		/// <summary>Como <see cref="Crear"/> pero empieza tras <paramref name="espera"/> ticks sin sprite (FUN_004465bc: Diferido).</summary>
		public static Efecto CrearDiferido(List<Efecto> lista, byte tipo, int veces, short x, short y, byte capa, int banderas, ushort espera,
			byte dueno, int anchoPx, int altoPx)
		{
			var e = Crear(lista, tipo, veces, x, y, capa, (byte)(banderas | Diferido), dueno, anchoPx, altoPx);
			e.Sprite = 0;
			e.Espera = espera;
			return e;
		}

		/// <summary>FUN_00446654(tipo, x, y, dueño, 0, lista): quita el primer efecto de la lista con ese tipo, dueño y posición (la posición
		/// envuelta con FUN_0047ae58).</summary>
		// medido igual al exe (docs/diferenciales.tsv): FUN_004465f1
		public static void Quitar(List<Efecto> lista, byte tipo, short x, short y, byte dueno, int anchoPx, int altoPx)
		{
			x = Envolver(x, anchoPx);
			y = Envolver(y, altoPx);
			var i = lista.FindIndex(e => e.Tipo == tipo && e.Dueno == dueno && e.X == x && e.Y == y);
			if (i >= 0)
				lista.RemoveAt(i);
		}

		/// <summary>Tick de una lista (FUN_00446280): anima los que se animan y quita los Desechables que ya terminaron (cada uno con FUN_004466b0: lo desenlaza y lo destruye).</summary>
		public static void TickLista(List<Efecto> lista, int anchoPx, int altoPx)
		{
			for (var i = 0; i < lista.Count;)
			{
				var e = lista[i];
				if ((e.Banderas & Animando) != 0)
					e.Tick(anchoPx, altoPx);
				if ((e.Banderas & (Animando | Desechable)) == Desechable)
					lista.RemoveAt(i);
				else
					i++;
			}
		}

		/// <summary>Lee un efecto del archivo (vslot 0x10 = FUN_00446369, 22 B).</summary>
		public static Efecto Leer(byte[] b) => new()
		{
			Raiz = new[] { b[0], b[1] },
			B8 = b[2],
			Capa = b[3],
			W0a = (ushort)(b[4] | b[5] << 8),
			W0c = (ushort)(b[6] | b[7] << 8),
			X = (short)(b[8] | b[9] << 8),
			Y = (short)(b[10] | b[11] << 8),
			Sprite = (ushort)(b[12] | b[13] << 8),
			Espera = (ushort)(b[14] | b[15] << 8),
			Tipo = b[16],
			Dueno = b[17],
			Banderas = b[18],
			Restantes = b[19],
			Ini = b[20],
			Fin = b[21],
		};

		/// <summary>Escribe los 22 B (vslot 0xc = FUN_00446308), inverso de <see cref="Leer"/>.</summary>
		public byte[] Escribir() => new[]
		{
			Raiz[0], Raiz[1], B8, Capa, (byte)W0a, (byte)(W0a >> 8), (byte)W0c, (byte)(W0c >> 8), (byte)X, (byte)(X >> 8), (byte)Y,
			(byte)(Y >> 8), (byte)Sprite, (byte)(Sprite >> 8), (byte)Espera, (byte)(Espera >> 8), Tipo, Dueno, Banderas, Restantes, Ini, Fin,
		};

		/// <summary>El cargador de la partida (FUN_004463c5) descarta los efectos pasajeros y conserva el resto en el orden del archivo.</summary>
		public static bool Persistente(byte tipo, byte banderas)
		{
			var t = tipo;
			var siempre = (banderas & Siempre) != 0;
			return !(t <= 1 || t == 5 || t == 6 || (t > 6 && t < 0x23) || (t > 0x22 && siempre) || (t > 0x30 && t < 0x40) ||
				(t > 0x40 && t < 0x6e) || t == 0x80 || (t > 0x83 && t < 0x87 && siempre) || (t > 0x86 && t < 0x93));
		}
	}
}
