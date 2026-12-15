using System.Collections.Generic;

namespace OpenArsenal.Motor
{
	/// <summary>Un temporizador de la lista del reloj (DAT_004d4b48): centésimas que faltan.</summary>
	public sealed class Temporizador
	{
		public uint Centesimas;
	}

	/// <summary>El MARCAPASOS del exe (FUN_004715e3 y la lista de temporizadores DAT_004d4b48), sobre el reloj en milisegundos que le da
	/// quien maneja el juego (GetTickCount). Tres temporizadores propios: parpadeo (DAT_004d4b58, 10 cs), rápido (DAT_004d4b64, 4 cs) y
	/// el del JUEGO (DAT_004d4b68, que se recarga con las centésimas de la velocidad DAT_004c4d6c: al llegar a 0 levanta el pulso del tick
	/// de la partida DAT_004d4b6d).</summary>
	public sealed class Marcapasos
	{
		public uint Base;                                                          // DAT_004d4b70: el último GetTickCount contado
		public readonly List<Temporizador> Lista = new();                          // DAT_004d4b48
		public readonly Temporizador Parpadeo = new(), Rapido = new(), Juego = new();
		public uint CentesimasPorPulso = 4;                                        // DAT_004c4d6c (FUN_0044dad1; 4 = normal)
		public bool PulsoParpadeo, Alterna60, PulsoRapido, PulsoJuego;           // DAT_004d4b60, 4b5f, 4b6c, 4b6d
		public bool Fase5e, Fase5d;                                                // DAT_004d4b5e, 4b5d: alternan con cada parpadeo
		/// <summary>Las centésimas del último <see cref="Paso"/> (lo que baja cada temporizador de la lista; 0 si no pasó ninguna).</summary>
		public uint Centesimas;
		public byte Cuenta5c;                                                      // DAT_004d4b5c: 3, 2, 1, 0, 3…

		/// <summary>FUN_0047174e: pone el temporizador en <paramref name="cs"/> y lo agrega a la lista si no estaba; verdadero si lo agregó.</summary>
		public bool Agregar(Temporizador t, uint cs)
		{
			t.Centesimas = cs;
			if (Lista.Contains(t))
				return false;
			Lista.Add(t);
			return true;
		}

		/// <summary>FUN_0047177c: lo saca de la lista; verdadero si estaba.</summary>
		public bool Quitar(Temporizador t) => Lista.Remove(t);

		/// <summary>FUN_00471727 (al salir del juego): vacía la lista.</summary>
		public void Vaciar() => Lista.Clear();

		/// <summary>FUN_004716f6 (al arrancar el programa): la base en el reloj de ahora (FUN_0047192d) y los tres temporizadores propios.</summary>
		public void Arrancar(uint ahora)
		{
			Base = ahora;
			Agregar(Parpadeo, 10);
			Agregar(Rapido, 4);
			Agregar(Juego, CentesimasPorPulso);
		}

		/// <summary>FUN_004718e2: centésimas desde la base (aritmética de 32 bits del exe; un reloj que retrocede vuelve la base a 0); si
		/// pasó al menos una, la base pasa a ahora (el resto de milisegundos se pierde).</summary>
		public uint Transcurrido(uint ahora)
		{
			if (ahora < Base)
				Base = 0;
			var cs = unchecked(ahora * 100 - Base * 100) / 1000;
			if (cs != 0)
				Base = ahora;
			return cs;
		}

		/// <summary>FUN_004715e3 sin la espera (con argumento 0): baja los pulsos; si no pasó ninguna centésima, falso; si no, resta lo
		/// transcurrido a cada temporizador de la lista (con piso 0) y dispara los propios que llegaron a 0, recargándolos.</summary>
		public bool Paso(uint ahora)
		{
			Alterna60 = PulsoParpadeo = PulsoRapido = PulsoJuego = false;
			var cs = Centesimas = Transcurrido(ahora);
			if (cs == 0)
				return false;
			foreach (var t in Lista)
				t.Centesimas = t.Centesimas > cs ? t.Centesimas - cs : 0;
			if (Parpadeo.Centesimas == 0)
			{
				Fase5e = !Fase5e;
				Parpadeo.Centesimas = 10;
				PulsoParpadeo = true;
				Cuenta5c = Cuenta5c == 0 ? (byte)3 : (byte)(Cuenta5c - 1);
				Fase5d = !Fase5d;
				Alterna60 = true;
			}

			if (Rapido.Centesimas == 0)
			{
				Rapido.Centesimas = 4;
				PulsoRapido = true;
			}

			if (Juego.Centesimas == 0)
			{
				PulsoJuego = true;
				Juego.Centesimas = CentesimasPorPulso;
			}

			return true;
		}
	}

	/// <summary>El ciclo de la partida: el marcapasos, la pausa (DAT_004c9148), la velocidad y el arranque.</summary>
	public sealed partial class Partida
	{
		public readonly Marcapasos Reloj = new();
		public bool Pausada;                                                       // DAT_004c9148

		/// <summary>FUN_0044dad1 (la orden de velocidad, también en la partida local): la velocidad (Logica.Reloj.Velocidad: 0 → 8 cs, 1 → 6,
		/// 3 → 3, 4 → 2, otro → 4); el temporizador del juego la toma al recargarse.</summary>
		public void FijarVelocidad(int nivel) => Reloj.CentesimasPorPulso = (uint)Logica.Reloj.Velocidad.CentesimasPorPulso(nivel);

		/// <summary>FUN_0044dc82: alterna la pausa. El texto «PAUSE ON/OFF» y la paleta gris (~FUN_0045ac72) son presentación.</summary>
		public void AlternarPausa() => Pausada = !Pausada;

		/// <summary>Al empezar a jugar la partida (~FUN_0044f712, la partida local, y ~FUN_0044f3be, la de red: lo demás que hacen es la cola de órdenes de red): FUN_0041ef6f
		/// (<see cref="ArrancarReloj"/>: los temporizadores del arranque, cuatro sorteos del rand() del CRT). Cargar el archivo no lo hace.</summary>
		public void ArrancarPartida()
		{
			ArrancarReloj();
			Diplo.Salientes.Clear();   // FUN_0044d107: vacía las colas de comandos de la sesión
			VeteranosPendientes.Clear();
			GuiasPendientes.Clear();
		}

		/// <summary>Una vuelta del programa en partida (FUN_0040988a / FUN_004098c2 → FUN_004715e3, y con el pulso del juego DAT_004d4b6d
		/// la parte de la partida de FUN_0041f223): sin pausa, el tick entero; en pausa, solo el ciclo de los avisos (FUN_004436e4). El
		/// dibujo de esa vuelta (~FUN_0041c247 y los que le siguen) es presentación. Devuelve si corrió un tick de la partida.</summary>
		public bool Bucle(uint ahoraMs)
		{
			if (!Reloj.Paso(ahoraMs) || !Reloj.PulsoJuego)
				return false;
			if (Pausada)
			{
				TickAvisos();
				return false;
			}

			Tick();
			return true;
		}
	}
}
