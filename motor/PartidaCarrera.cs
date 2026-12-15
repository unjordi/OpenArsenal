using System.Collections.Generic;

namespace OpenArsenal.Motor
{
	/// <summary>Puntuación de la partida: los eventos que puntúan, el marcador de cada campamento y el reloj de juego.</summary>
	public sealed partial class Partida
	{
		/// <summary>Un evento del registro de puntos de un campamento (DAT_004d4200 + j·0x10, 4 bytes): categoría, subtipo, nivel y víctima.</summary>
		public readonly record struct EventoPuntos(byte Cat, byte Sub, byte Nivel, byte Victima);

		/// <summary>Lo que el exe muestra al local por un evento: con posición, el texto flotante (~FUN_00462a22: puntos, base, nivel, vida 0x4b,
		/// la palabra +0x10 del objeto); sin ella, el mensaje del registro (texto FUN_00462808 con "%s %i" y el color de signo, ~FUN_00443064).</summary>
		public readonly record struct TextoPuntos(int Puntos, int Base, int Nivel, bool Flotante, int Posicion, int Texto);

		/// <summary>Registro +0x18 de DAT_004c8758 por campamento: los puntos de la partida.</summary>
		public readonly int[] Puntos = new int[8];
		/// <summary>DAT_004c9144: lo positivo del local que aún no pasa a sus puntos.</summary>
		public int PuntosPendientes;
		int vertido;   // DAT_004c9124
		/// <summary>DAT_004d4200 + j·0x10: los eventos de cada campamento, en orden (los lee el conteo de la pantalla de fin).</summary>
		public readonly List<EventoPuntos>[] EventosPuntos = { new(), new(), new(), new(), new(), new(), new(), new() };
		/// <summary>Textos de puntos del local emitidos en este tick (los dibuja la presentación).</summary>
		public readonly List<TextoPuntos> TextosPuntos = new();
		/// <summary>DAT_004d6678 &amp; 8: modo editor (no puntúa).</summary>
		public bool ModoEditor;
		/// <summary>Opción de partida 0x4c835b &amp; 1: el local puntúa siempre con el nivel 7.</summary>
		public bool OpcionNivelLocal;

		/// <summary>FUN_00462683 (Logica.Puntuacion.Tablas.Puntos): puntos base del evento; en 2/5 el valor es la base de XP del tipo de unidad
		/// (+0x11 del registro 0x4b91e2) y en 4/6 el factor de XP del edificio (0x4b7cdf).</summary>
		public static int PuntosBase(int cat, int sub) => Logica.Puntuacion.Tablas.Puntos(cat, cat switch
		{
			2 or 5 => Datos.Unidades.BaseXp[sub] & 0xff,
			4 or 6 => Datos.Edificios.FactorXp[sub],
			_ => sub,
		});

		/// <summary>FUN_00462779: nivel con que puntúa el campamento j. 7 al local con la opción 0x4c835b &amp; 1; matar una unidad (cat 5) de las
		/// marcadas (conjunto 0x4c8cb8) con nivel &gt; 3 y sin ser agresor (FUN_00413006: bit 4 de alguna [j][b]) usa su nivel; si no, 3.</summary>
		public int NivelPuntos(int j, int cat, int sub)
		{
			if (OpcionNivelLocal && j == JugadorLocalEfectivo)
				return 7;
			if (cat == 5 && Nivel[j] > 3 && Motor.Unidades.Fabrica.Marcada(sub) && !Agresor(j))
				return Nivel[j];
			return 3;
		}

		bool Agresor(int j)
		{
			for (var b = 0; b < 8; b++)
				if ((diplomacia[j * 8 + b] & 4) != 0)
					return true;
			return false;
		}

		/// <summary>FUN_004628d2(j, cat, sub, posición, víctima): fuera del editor, con j &lt; 8 distinto de la víctima, escala los puntos base
		/// por el nivel (FUN_004627d4 = Logica.Puntuacion.Tablas.Escalar); si dan algo, anota el evento en el registro de j y los suma: al local,
		/// lo negativo a sus puntos y lo positivo al pendiente, con su texto; a los demás, directo. posicion = la palabra +0x10 del objeto que
		/// puntúa (null = sin texto flotante).</summary>
		public void Puntuar(int j, int cat, int sub, int? posicion, int victima)
		{
			if (ModoEditor || j < 0 || j >= 8 || j == victima)
				return;
			var nivel = NivelPuntos(j, cat, sub);
			var b = PuntosBase(cat, sub);
			var p = Logica.Puntuacion.Tablas.Escalar(nivel, b);
			if (p == 0)
				return;
			EventosPuntos[j].Add(new EventoPuntos((byte)cat, (byte)sub, (byte)nivel, (byte)victima));
			if (j != JugadorLocalEfectivo)
			{
				Puntos[j] += p;
				return;
			}
			if (p < 1)
				Puntos[j] += p;
			else
				PuntosPendientes += p;
			TextosPuntos.Add(posicion is { } pos
				? new TextoPuntos(p, b, nivel, true, pos, 0)
				: new TextoPuntos(p, b, nivel, false, 0, Logica.Puntuacion.Tablas.Texto(cat, sub)));
		}

		/// <summary>FUN_00462d1d / FUN_00462d3d: el objeto puntúa para su dueño, sin víctima (0xff).</summary>
		public void PuntuarObjeto(int dueno, int px, int py, int cat, int sub = 0) => Puntuar(dueno, cat, sub, Palabra(px, py), 0xff);

		/// <summary>~FUN_00418b98 (la baja de una unidad) → FUN_00462d1d(2, tipo): su dueño pierde la base de XP del tipo.</summary>
		void PuntuarBaja(int tipo, int dueno, int px, int py) => PuntuarObjeto(dueno, px, py, 2, tipo);

		static int Palabra(int px, int py) => (ushort)px | (ushort)py << 16;

		/// <summary>Vertido del pendiente del local, una vez por tick: de cada dos ticks, uno pasa 1 punto a sus puntos (salvo con la partida
		/// acabando, 0x4c835a &amp; 0x20). NOTA DEL REMAKE: lo hace la función de reloj excluida por la regla de licencia; el orden dentro del
		/// tick (antes de los objetos) es del Motor.</summary>
		public void VerterPendiente()
		{
			if (PuntosPendientes == 0)
				return;
			if (vertido != 0)
			{
				vertido--;
				return;
			}
			vertido = 1;
			if (!Fin)
			{
				PuntosPendientes--;
				Puntos[JugadorLocalEfectivo]++;
			}
		}

		/// <summary>FUN_0046260c: segundos de juego del reloj (h·3600 + m·60 + s). NOTA DEL REMAKE: el reloj lo avanza la función excluida por
		/// la regla de licencia (cuenta DAT_004c9130 de 25 ticks por segundo); aquí sale de los ticks, como el minuto de la diplomacia.</summary>
		public int SegundosDeJuego => Ticks / 25;

		/// <summary>Temporizadores del arranque (FUN_0041ef6f): fin de la partida con 0x4c835a &amp; 0x40 (DAT_004c9120) y los tres de la música y
		/// los avisos (DAT_004c9138, DAT_004c913c, DAT_004c9140).</summary>
		public int TemporizadorFin, Temporizador300, Temporizador30, Temporizador180;

		/// <summary>FUN_0041ef6f al arrancar una partida: reloj, vertido y pendiente en 0, y cuatro sorteos del rand() del CRT (~FUN_00471bd9):
		/// 0x57e4 + rand % 0x57e4, 300 + rand % 300, 0x1e + rand % 0x1e y 0xb4 + rand % 0xb4.</summary>
		public void ArrancarReloj()
		{
			vertido = 0;
			PuntosPendientes = 0;
			TemporizadorFin = Crt.Siguiente(0x57e4) + 0x57e4;
			Temporizador300 = Crt.Siguiente(300) + 300;
			Temporizador30 = Crt.Siguiente(0x1e) + 0x1e;
			Temporizador180 = Crt.Siguiente(0xb4) + 0xb4;
		}
	}
}
