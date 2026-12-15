using OpenArsenal.Presentacion.SeleccionDelJugador;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.EditorDelMapa
{
	/// <summary>Las acciones del panel del editor (<see cref="PanelesLaterales.Editor"/>) que solo tocan estado de la interfaz: la pausa de la
	/// partida del editor, el bit 0x40 de las opciones, el rango del campamento local y el comienzo de colocar un edificio.</summary>
	public sealed class AccionesEditor
	{
		readonly GruposDeControl grupos;

		public AccionesEditor(GruposDeControl grupos) => this.grupos = grupos;

		/// <summary>DAT_004d6685: la partida del editor está en pausa.</summary>
		public bool Pausa;

		/// <summary>DAT_004d6678 &amp; 0x40.</summary>
		public bool Bit40;

		/// <summary>DAT_004d6686: hay un mapa generado sin aplicar (lo aplica <see cref="AplicarGenerado"/>, FUN_0047519f).</summary>
		public bool GeneradoPendiente;

		/// <summary>Las funciones del exe que esta clase llama y no porta (el generador de mapas, los archivos, el HUD) por su dirección y con
		/// sus argumentos; devuelve lo que devuelve la función.</summary>
		public System.Func<uint, int[], int> Fuera = (_, _) => 0;

		/// <summary>FUN_0047519f: aplica el mapa generado (~FUN_00434ffc, ~FUN_004320d1(1, 1), ~FUN_0043d5f3) y lo da por aplicado.</summary>
		public void AplicarGenerado()
		{
			Fuera(0x00434ffc, System.Array.Empty<int>());
			Fuera(0x004320d1, new[] { 1, 1 });
			Fuera(0x0043d5f3, System.Array.Empty<int>());
			GeneradoPendiente = false;
		}

		/// <summary>DAT_004c835c: el campamento local.</summary>
		public System.Func<int> Local = () => 0;

		/// <summary>(&amp;DAT_004c8501)[jugador · 0x54]: el byte +0x49 del registro del campamento.</summary>
		public System.Action<int, byte> EscribirByte49 = (_, _) => { };

		/// <summary>DAT_004ca11d: el clima del escenario (0–2).</summary>
		public byte Clima;

		/// <summary>~FUN_0046f587: recarga los bancos de sprites del clima; ~FUN_0043f2fb: recentra el minimapa y recarga el terreno y la paleta
		/// (archivos y dibujo: Godot).</summary>
		public System.Action CargarBancos = () => { }, CargarTerreno = () => { };

		/// <summary>FUN_004769e5: el clima del escenario cambia y se recargan los bancos de sprites y el terreno.</summary>
		public void PonerClima(byte clima)
		{
			Clima = clima;
			CargarBancos();
			CargarTerreno();
		}

		/// <summary>DAT_004d6678 &amp; 0x10 (partida observada) y &amp; 0x20 (editor con los rangos): los apaga <see cref="NuevoEscenario"/>.</summary>
		public bool Observador, Rangos;

		/// <summary>DAT_004ca11c: los campamentos del escenario (lo fija el cargador).</summary>
		public byte Campamentos;

		/// <summary>FUN_00475d9f (escenario nuevo en el editor): marca (FUN_0047d80b) los paneles 0xcb, 0xcc, 0xcd, 0xe9, 0xea y 0x23, sin
		/// campamentos, el modo editor (DAT_004d6678: se apagan 0x10 y 0x20, se enciende 8), carga el escenario (~FUN_00433008) y arma el HUD
		/// (~FUN_00477879).</summary>
		public void NuevoEscenario(System.Action<ushort> marcar, System.Action cargarEscenario, System.Action armarHud)
		{
			foreach (var id in new ushort[] { 0xcb, 0xcc, 0xcd, 0xe9, 0xea, 0x23 })
				marcar(id);
			Campamentos = 0;
			Observador = false;
			Rangos = false;
			grupos.Editor = true;
			cargarEscenario();
			armarHud();
		}

		static readonly int[] SinArgumentos = System.Array.Empty<int>();

		/// <summary>FUN_00475177: aplica el mapa generado del editor (~FUN_00434ffc, ~FUN_004320d1(0, 1 − bit 0x40), ~FUN_0043d5f3) y lo da
		/// por aplicado.</summary>
		void AplicarMapaDelEditor()
		{
			Fuera(0x00434ffc, SinArgumentos);
			Fuera(0x004320d1, new[] { 0, Bit40 ? 0 : 1 });
			Fuera(0x0043d5f3, SinArgumentos);
			GeneradoPendiente = false;
		}

		/// <summary>FUN_004769bc (botón del editor «Generate»): aplica el mapa (FUN_00475177), corre los pasos del generador (FUN_0047699b:
		/// ~FUN_0043e4ac, ~FUN_0043e295, ~FUN_0043e5aa, ~FUN_00472a3f y, con el bit 0x40, ~FUN_0043d8bb), apaga el bit 0x40 y quita el panel 0xec
		/// (FUN_0047d776).</summary>
		public void GenerarMapa()
		{
			AplicarMapaDelEditor();
			Fuera(0x0043e4ac, SinArgumentos);
			Fuera(0x0043e295, SinArgumentos);
			Fuera(0x0043e5aa, SinArgumentos);
			Fuera(0x00472a3f, SinArgumentos);
			if (Bit40)
				Fuera(0x0043d8bb, SinArgumentos);
			Bit40 = false;
			Fuera(0x0047d776, new[] { 0xec });
		}

		/// <summary>FUN_004769f8: guarda la imagen del mapa con el nombre «mapsave» (~FUN_0043be6a).</summary>
		public System.Action<string> GuardarImagen = _ => { };

		public void GuardarImagenDelMapa() => GuardarImagen("mapsave");

		/// <summary>DAT_004d6688: hay una partida del editor.</summary>
		public bool PartidaActiva;

		/// <summary>DAT_004d6688: el nombre de la partida del editor (con él, <see cref="PartidaActiva"/>) y la ruta que arma <see cref="PuedeGuardar"/>
		/// (DAT_004d35de, sprintf «%s.%s»: el nombre y la extensión DAT_004c4f30 «map» en el editor o DAT_004c4f34 «gam» fuera de él).</summary>
		public string Nombre = "";
		public string Ruta = "";

		/// <summary>FUN_00475a6a: se puede guardar el escenario: hay partida y no es el editor con los rangos; arma la ruta con el sprintf «%s.%s» del exe (FUN_00487e6c, llamado desde FUN_00475a6a; Guardar.Ruta da la cadena).</summary>
		public bool PuedeGuardar()
		{
			if (!PartidaActiva || grupos.Editor && Rangos)
				return false;
			Ruta = Guardar.Ruta(Nombre, (grupos.Editor ? 8 : 0) | (Rangos ? 0x20 : 0));
			Fuera(0x00487e6c, SinArgumentos);
			return true;
		}

		/// <summary>~FUN_0047583d(texto, 0): el aviso; 920 = el de la tabla de mensajes (+0xe60), −1 = el texto fijo DAT_004d4b78.</summary>
		public System.Action<int> Aviso = _ => { };

		/// <summary>FUN_004768de (botón «Save» del editor): sin permiso (FUN_00475a6a) avisa y sale; si no, aplica el mapa generado
		/// (FUN_0047519f), pone el campamento 0 (~FUN_004750d1) y pide el resultado de ~FUN_004341d6: con 0xff guarda (~FUN_00432e95(…, 1),
		/// ~FUN_00402e67) y pide ~FUN_00434869; con 0xff otra vez deja los rangos (DAT_004d6678 |= 0x20), marca el panel 0x6b, arma el HUD
		/// (~FUN_00477879), centra el minimapa (~FUN_00443e95) y arma el panel de rangos (~FUN_00476724). En los demás casos elige ese campamento
		/// y avisa con el texto fijo.</summary>
		public void GuardarEscenario()
		{
			if (!PuedeGuardar())
			{
				Aviso(920);
				return;
			}

			AplicarGenerado();
			Fuera(0x004750d1, new[] { 0 });
			var r = Fuera(0x004341d6, SinArgumentos) & 0xff;
			if (r == 0xff)
			{
				Fuera(0x00432e95, new[] { 1 });
				Fuera(0x00402e67, SinArgumentos);
				r = Fuera(0x00434869, SinArgumentos) & 0xff;
				if (r == 0xff)
				{
					Rangos = true;
					Fuera(0x0047d80b, new[] { 0x6b });
					Fuera(0x00477879, SinArgumentos);
					Fuera(0x00443e95, SinArgumentos);
					Fuera(0x00476724, SinArgumentos);
					return;
				}
			}

			Fuera(0x004750d1, new[] { r });
			Aviso(-1);
		}

		/// <summary>DAT_004d6678 completo: 8 editor, 0x10 observador, 0x20 rangos, 0x40 (<see cref="Bit40"/>); los demás bits (<see cref="OtrasOpciones"/>) no los toca nada de aquí.</summary>
		public byte OtrasOpciones;

		public byte Opciones
		{
			get => (byte)(OtrasOpciones | (grupos.Editor ? 8 : 0) | (Observador ? 0x10 : 0) | (Rangos ? 0x20 : 0) | (Bit40 ? 0x40 : 0));
			set
			{
				OtrasOpciones = (byte)(value & 0x87);
				grupos.Editor = (value & 8) != 0;
				Observador = (value & 0x10) != 0;
				Rangos = (value & 0x20) != 0;
				Bit40 = (value & 0x40) != 0;
			}
		}

		/// <summary>DAT_004bc19c: el programa al que vuelve la pantalla del generador (FUN_00475d7b) y DAT_004b7a78: el programa en curso.</summary>
		public uint Siguiente, Pantalla;

		/// <summary>DAT_004ca292: las opciones al abrir la pantalla del generador (las guarda ~FUN_0043b1d9).</summary>
		public byte OpcionesGuardadas;

		/// <summary>FUN_00475dff («NEW»): programa el regreso al armado de la partida (FUN_00475d7b) y abre la pantalla del generador de mapas (~FUN_0043b1d9).</summary>
		public void AbrirGenerador()
		{
			Siguiente = 0x00475d7b;
			Fuera(0x0043b1d9, SinArgumentos);
		}

		/// <summary>FUN_0043b9f8: libera lo del generador (~FUN_0043ac11), quita el panel 0x10c, vuelve al programa programado y recupera las opciones de antes.</summary>
		public void SalirGenerador()
		{
			Fuera(0x0043ac11, SinArgumentos);
			Fuera(0x0047d80b, new[] { 0x10c });
			Pantalla = Siguiente;
			Opciones = OpcionesGuardadas;
		}

		/// <summary>FUN_0043ba1d (el botón «Game Editor» del generador): oculta el cursor (~FUN_0044696f), genera el mapa desde las alturas (~FUN_0043b924(1)), lo muestra
		/// (~FUN_00446959) y sale: con fundido de pantalla (~FUN_0046f6b4) lo programa (~FUN_0045abe2 con FUN_0043b9f8), si no sale ya.</summary>
		public void BotonGenerar()
		{
			Fuera(0x0044696f, SinArgumentos);
			Fuera(0x0043b924, new[] { 1 });
			Fuera(0x00446959, SinArgumentos);
			if ((Fuera(0x0046f6b4, SinArgumentos) & 0xff) != 0)
			{
				Fuera(0x0045abe2, new[] { 0x0043b9f8, 0x0047b934 });
				return;
			}

			SalirGenerador();
		}

		/// <summary>FUN_00474ffb: alterna la pausa.</summary>
		public void AlternarPausa() => Pausa = !Pausa;

		/// <summary>FUN_00476a8c: alterna el bit 0x40 de las opciones.</summary>
		public void AlternarBit40() => Bit40 = !Bit40;

		/// <summary>FUN_00475162: el byte +0x49 del campamento local.</summary>
		public void PonerByte49(byte v) => EscribirByte49(Local(), v);

		/// <summary>FUN_004751bc: con un mapa generado pendiente lo aplica (FUN_0047519f); termina de colocar lo anterior (FUN_00458cba) y
		/// empieza a colocar el edificio del tipo (FUN_00458c93).</summary>
		public void Empezar(byte tipo)
		{
			if (GeneradoPendiente)
				AplicarGenerado();

			grupos.TerminarColocar();
			grupos.EmpezarColocar(tipo);
		}

		/// <summary>FUN_004751e1 (el botón de un edificio, DAT_004d675c): con el botón capturado, empieza a colocar su tipo (+0x40).</summary>
		public void EmpezarDelBoton(Win capturado)
		{
			if (capturado is Button b)
				Empezar((byte)b.Texto);
		}
	}
}
