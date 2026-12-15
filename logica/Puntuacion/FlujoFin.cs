namespace OpenArsenal.Logica.Puntuacion
{
	// FLUJO DE PANTALLAS del fin de partida (cada paso deja la ventana y un temporizador ~FUN_00462d5b(10, 0x32, siguiente)):
	// 1. FUN_00465757: reinicia el puesto en el libro (DAT_004c3b40 = −1) y el máximo; si ALGÚN jugador tiene eventos (lista
	//    DAT_004c8770) abre el CUADERNO (~FUN_0046352f, música 0xa7) → ~FUN_00465714 → ~FUN_004656fd → FUN_004655e1 (carrera/cita, ya
	//    portado) → …; si nadie tiene eventos salta directo al paso 2.
	// 2. FUN_0046542b (y sus entradas intermedias FUN_00465444 / FUN_0046545e / FUN_00465473 / FUN_00465484 / thunks FUN_0046545c y FUN_00465471; cuerpo común FUN_00465490):
	//    si se está saliendo (DAT_004c835a & 0x80) guarda veteranos (~FUN_0046523b); suma los puntos al perfil (DAT_004d40c4 +=
	//    FUN_0046260c) y lo graba (FUN_0045cfe8); elige el DESTINO y, si hay puesto en el libro (≥ 0), abre el LIBRO DE RÉCORDS
	//    (~FUN_00465b30, música 0x93) antes de ir; si no, va directo.
	// 3. Destino = Salir del juego (~FUN_0044107f, DAT_004c835a & 0x40) · Sala de red (~FUN_00441e30, DAT_004d3428 & 1) · Campaña
	//    (~FUN_004410fc, DAT_004ca120 & 1) · si no, menú principal (FUN_0040872d).
	// 4. Menú (FUN_0040872d y sus entradas FUN_00408732 / FUN_0040873c / FUN_00408742 / FUN_0040874c): si PERDÍ, el escenario tiene nombre (DAT_004d35de)
	//    y la fecha del perfil no lo impide (~FUN_0045cf95), pregunta "Restart this game?" (texto 998: sí = recargar ~FUN_00408713, no =
	//    menú); si no, reinicia (~FUN_004084ca) y abre el menú principal (~FUN_00441e78, música 0x80–0x82).
	// 5. Campaña (~FUN_004410fc): si PERDÍ pregunta la pregunta de reiniciar (texto 748); si gané guarda el avance
	//    (.agf/.asf en arsenal2.adf) y sigue al próximo escenario.
	public enum DestinoFin { SalirDelJuego, SalaDeRed, Campania, MenuPrincipal }

	public static class FlujoFin
	{
		public const int MusicaCuaderno = 0xa7, MusicaLibro = 0x93, TextoReiniciar = 998, TextoReiniciarCampania = 748;

		public static bool AbreCuaderno(bool algunJugadorConEventos) => algunJugadorConEventos;

		public static bool AbreLibro(int puesto) => puesto >= 0;

		public static DestinoFin Destino(bool salirDelJuego, bool partidaDeRed, bool campania) =>
			salirDelJuego ? DestinoFin.SalirDelJuego : partidaDeRed ? DestinoFin.SalaDeRed : campania ? DestinoFin.Campania : DestinoFin.MenuPrincipal;

		public static bool OfreceReiniciar(bool gane, bool fechaLoImpide, bool escenarioConNombre) => !gane && !fechaLoImpide && escenarioConNombre;

		// PASOS del flujo (lo que cada función agenda o llama, en orden). Códigos:
		//  1 cuaderno (~FUN_0046352f, música 0xa7) · 2 sigue a la salida (FUN_0046542b) · 3 guarda veteranos (FUN_0046523b) · 4 graba el perfil
		//  (FUN_0045cfe8) · 5 salir del juego (~FUN_0044107f) · 6 sala (~FUN_00441e30) · 7 campaña (FUN_004410fc) · 8 menú (FUN_0040872d) ·
		//  9 libro de récords (~FUN_00465b30, música 0x93) · 10 "Restart this game?" (texto 998: sí FUN_00408713, no ~FUN_00441e30) · 11 menú
		//  principal (~FUN_00441e78, música 0x80–0x82) · 12 / 13 la pregunta de reiniciar (texto 748: sí ~FUN_0044109e, no
		//  ~FUN_0044106f / ~FUN_0044107f) · 14 copia el .asf de la campaña a .agf en arsenal2.adf (~FUN_00402756) · 15 sigue a la sala · 16 sigue
		//  al siguiente escenario ("<siguiente>.asf" al perfil, ~FUN_0044109e) · 17 documento del siguiente (~FUN_00464f01, luego ~FUN_0044106f)
		//  · 18 borra el último escenario del perfil · 19 documento pendiente (~FUN_00464f01(DAT_004ca121)) · 20 marca la salida (0x4c835a |=
		//  0x80) · 21 arranca la partida (~FUN_0044f772) · 22 reinicia la vista (vslot 0x148) · 23 agenda ~FUN_0040858a · 24 "quit the game ?"
		//  (texto 747, sí ~FUN_0044dfba) · 25 créditos (~FUN_00441493) · 26 pulsa el botón por defecto 0x27 · 27 ~FUN_00441818 · 28 error
		//  fatal "INVALID GAME FILE %s" (~FUN_00471e47: termina el programa) · 29 pone la pantalla de partida en el momento (~FUN_0040858a) · 30 marca el
		//  conteo como saltado (DAT_004d4290 = 1) y pone el aviso «pulsa una tecla» (~FUN_00462d5b, 10) que sigue a FUN_004656fd · 31 transición 0xa7
		//  a la carrera (~FUN_0043f615 hacia FUN_004655e1) · 32 el manejador pasa a FUN_004656fd.

		// FUN_00465757: con algún campamento con puntos (registro +0x18 ≠ 0) abre el cuaderno; si no, sigue a la salida
		public static int[] Inicio(System.Collections.Generic.IEnumerable<int> puntos) =>
			new[] { AbreCuaderno(System.Linq.Enumerable.Any(puntos, p => p != 0)) ? 1 : 2 };

		// FUN_0046542b: veteranos (con 0x4c835a & 0x80), el tiempo al perfil y lo graba; destino; con puesto en el libro, el libro antes
		public static int[] Salida(bool saliendo80, bool salirDelJuego, bool red, bool campania, int puesto)
		{
			var l = new System.Collections.Generic.List<int>();
			if (saliendo80) l.Add(3);
			l.Add(4);
			l.Add(AbreLibro(puesto) ? 9 : Destino(salirDelJuego, red, campania) switch
			{
				DestinoFin.SalirDelJuego => 5, DestinoFin.SalaDeRed => 6, DestinoFin.Campania => 7, _ => 8,
			});
			return l.ToArray();
		}

		// FUN_0040872d
		public static int[] Menu(bool gane, bool fechaLoImpide, bool escenarioConNombre) =>
			new[] { OfreceReiniciar(gane, fechaLoImpide, escenarioConNombre) ? 10 : 11 };

		// FUN_004410fc: perdida, la pregunta (con 0x4c835a & 0x40 el "no" sale del juego); ganada, con el bit 1 de la campaña (DAT_004ca120)
		// y sin el .agf pero con el .asf en arsenal2.adf, lo copia; sin el bit 2: sin siguiente (DAT_004ca13f vacío) va a la sala sin grabar,
		// si no, el siguiente .asf al perfil y graba; con el bit 2: sala o documento del siguiente, borra el último escenario y graba
		public static int[] Campania(bool gane, bool salir40, int bits, bool sinSiguiente, bool hayAgf, bool hayAsf)
		{
			if (!gane)
				return new[] { salir40 ? 13 : 12 };
			var l = new System.Collections.Generic.List<int>();
			if ((bits & 1) != 0 && !hayAgf && hayAsf) l.Add(14);
			if ((bits & 2) == 0)
			{
				if (sinSiguiente) { l.Add(15); return l.ToArray(); }
				l.Add(16);
			}
			else
			{
				l.Add(sinSiguiente ? 15 : 17);
				l.Add(18);
			}
			l.Add(4);
			return l.ToArray();
		}

		// FUN_004410d8 (y la cola de FUN_0044109e): empezar el escenario de campaña ya cargado: con documento (DAT_004ca121) lo muestra animado
		// con el botón de empezar (FUN_00441059); si no, enciende los rangos (0x4c835a |= 0x80), graba el perfil, arranca (FUN_0044f772),
		// reinicia la vista y pone la pantalla de partida (FUN_0040858a)
		public static int[] EmpezarDeCampania(bool documentoPendiente) =>
			documentoPendiente ? new[] { 19 } : new[] { 20, 4, 21, 22, 23 };

		// FUN_00408718: carga el escenario (~FUN_00433008) y, si cargó, arranca
		public static int[] CargarYEmpezar(bool cargo) => cargo ? new[] { 21, 22, 23 } : new int[0];

		// FUN_004084a0: carga la partida elegida en el selector (DAT_004d33b8, ~FUN_00433008); si no cargó, error fatal; si cargó, arranca
		public static int[] CargarPartidaElegida(bool cargo) => cargo ? new[] { 21, 22, 23 } : new[] { 28 };

		// FUN_004086ec: reinicia la vista y agenda ~FUN_0040858a
		public static int[] Empezar() => new[] { 22, 23 };

		// FUN_00465714: el cuaderno terminó: ya saltado, sigue a FUN_004656fd; si no, lo salta y espera una tecla
		public static int[] CuadernoTerminado(bool saltado) => saltado ? new[] { 32 } : new[] { 30 };

		// FUN_004656fd: tras el cuaderno, transición 0xa7 a la carrera
		public static int[] TrasCuaderno() => new[] { 31 };

		// FUN_00408709: arranca la partida y pone la pantalla de partida sin agendarla (la usa la campaña nueva, PTR_FUN_004bc19c)
		public static int[] EmpezarYa() => new[] { 21, 29 };

		// FUN_00475822: la pregunta de salir (texto 747, sí ~FUN_0044dfba) · FUN_004414aa: agenda los créditos
		public static int[] PreguntarSalir() => new[] { 24 };
		public static int[] Creditos() => new[] { 25 };

		// FUN_004414b6: tecla de los diálogos del menú: Escape (0x102) pulsa el botón 0x27 si existe; Enter (0x103/0x104) con control,
		// ~FUN_00441818
		public static int[] Tecla(int estado, bool hayBoton, int banderas) =>
			estado == 0x102 ? (hayBoton ? new[] { 26 } : new int[0]) : estado > 0x102 && estado < 0x105 && (banderas & 0xc) != 0 ? new[] { 27 } : new int[0];
	}
}
