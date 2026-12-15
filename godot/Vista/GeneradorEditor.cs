using System.Linq;
using OpenArsenal.Motor;
using OpenArsenal.Motor.Generador;
using OpenArsenal.Presentacion.Vista;
using OpenArsenal.Presentacion.Widgets;
using Button = OpenArsenal.Presentacion.Widgets.Button;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>La vista previa del terreno (IDatosVistaTerreno) de la partida que el generador tiene entre manos: sigue a <see cref="GeneradorEditor.Actual"/> aunque cambie de
	/// partida entre un «Generar» y otro.</summary>
	sealed class TerrenoVivo : IDatosVistaTerreno
	{
		readonly GeneradorEditor g;
		DatosVistaTerrenoMundo dato;
		Partida de;
		public TerrenoVivo(GeneradorEditor g) => this.g = g;
		DatosVistaTerrenoMundo D => dato = de == g.Actual ? dato : new DatosVistaTerrenoMundo(de = g.Actual);

		/// <summary>Los campamentos son los HQ de la partida: tras buscarlos o hacerlos se vuelven a leer.</summary>
		public void Releer() => de = null;

		public int Ancho => D.Ancho;
		public int Alto => D.Alto;
		/// <summary>Mientras el relieve no se ha pasado a tiles la altura es la de su rejilla (DAT_004ca280) entre el divisor; después, la banda del tile.</summary>
		public int Altura(int columna, int fila) => g.Relieve is { } r && !g.EnTiles ? r.Altura(columna, fila) : D.Altura(columna, fila);
		public int Divisor => g.Relieve is { } r && !g.EnTiles ? r.Divisor : 1;
		public int CentroX => Ancho / 2;
		public int CentroY => Alto / 2;
		public int Campamentos => D.Campamentos;
		public (int X, int Y) PuntoDe(int campamento) => D.PuntoDe(campamento);
		public string NombreDe(int campamento) => D.NombreDe(campamento);
		public bool Gira => true;
		public int Region => g.Valor11d;
		public short Seno(int i) => D.Seno(i);
	}

	/// <summary>Los datos de la pantalla del generador de mapas (<see cref="PantallaGenerador"/>, FUN_0043b242) sobre una partida nueva: cada «Generar» empieza un escenario en blanco del
	/// tamaño elegido, lo pasa por los caminantes del relieve (<see cref="Relieve"/>), la canalización (<see cref="Canalizacion"/>) y la búsqueda de campamentos
	/// (<see cref="Partida.GenerarCampamentosDelGenerador"/>), todos sobre lo ya portado; al terminar entrega la partida (el editor la recarga).</summary>
	sealed class GeneradorEditor : IDatosGenerador
	{
		readonly Interfaz ui;
		readonly System.Action<Partida> alTerminar;
		readonly TerrenoVivo terreno;
		Relieve relieve;
		bool generado;
		public Relieve Relieve => relieve;
		/// <summary>El relieve ya se pasó a tiles (FUN_00434cd5): la vista previa lee las bandas del mapa.</summary>
		public bool EnTiles { get; private set; }

		/// <summary>La partida con la que se trabaja: la del editor hasta el primer «Generar», después la generada.</summary>
		public Partida Actual { get; private set; }

		/// <param name="alTerminar">Recibe la partida generada (FUN_0043b9f8: la pantalla se cierra y vuelve la anterior); con null no se generó nada.</param>
		public GeneradorEditor(Interfaz ui, Partida partida, System.Action<Partida> alTerminar, byte modo = 3)
		{
			(this.ui, Actual, this.alTerminar, Modo) = (ui, partida, alTerminar, modo);
			terreno = new TerrenoVivo(this);
			Valor11d = (byte)partida.Mundo.Clima;
			Valor4bbe70 = 2;
			AnchoMapa = partida.Mundo.Ancho;
			AltoMapa = partida.Mundo.Alto;
			opciones.Fijar4ca1e4(AnchoMapa);
			opciones.Fijar4ca1e8(AltoMapa);
			opciones.Fijar4ca1ee(0x3c);
			opciones.Fijar4bbed1(10);
			opciones.Fijar4bbed4(2);
			opciones.FijarVidaCaminante(4);
			opciones.Fijar4bbed3(8);
			opciones.Fijar4ca1e0(1234);
		}

		PantallaGenerador P => (PantallaGenerador)ui.BuscarId(0x10c);

		public byte Casilla290 { get; set; }
		public byte Casilla291 { get; set; }
		/// <summary>DAT_004ca36c: 3 = el editor (el botón 0x115 genera el mapa y vuelve a él); 4 = «Generated Game» (el contador 0x111, buscar campamentos y cerrar la partida).</summary>
		public byte Modo { get; }
		public byte Valor11d { get; set; }
		public byte Valor4bbe70 { get; set; }
		public int AnchoMapa { get; private set; }
		public int AltoMapa { get; private set; }
		public int D110 => E0;
		/// <summary>Las opciones del generador (DAT_004ca1e4…): sus setters son las funciones FUN_0043aa1d… que llaman los contadores de la pantalla.</summary>
		readonly OpenArsenal.Motor.Generador.OpcionesGenerador opciones = new();
		public int E4 => opciones.Opcion4ca1e4;
		public int E8 => opciones.Opcion4ca1e8;
		public ushort Ee => opciones.Opcion4ca1ee;
		public byte D1 => opciones.Opcion4bbed1;
		public byte D4 => opciones.Opcion4bbed4;
		public byte B68 => opciones.VidaCaminante;
		public byte D3 => opciones.Opcion4bbed3;
		public int E0 => opciones.Opcion4ca1e0;
		public IDatosVistaTerreno Terreno => terreno;

		/// <summary>FUN_0043ac63: las opciones al azar con el rand() del CRT; los contadores que ya están en pantalla toman el valor.</summary>
		public void OpcionesAlAzar()
		{
			var o = AzarDeOpciones.Generar(Actual.Crt, Casilla290 != 0, E4, E8);
			opciones.Fijar4ca1e4(o.Ancho4ca1e4); opciones.Fijar4ca1e8(o.Alto4ca1e8); opciones.Fijar4ca1ee(o.Densidad4ca1ee); opciones.Fijar4ca1e0(o.Semilla4ca1e0);
			opciones.Fijar4bbed1(o.Opcion4bbed1); opciones.FijarVidaCaminante(o.VidaCaminante); opciones.Fijar4bbed4(o.Opcion4bbed4); opciones.Fijar4bbed3(o.Opcion4bbed3);
			foreach (var (id, v) in new (ushort, int)[] { (0xc7, E4), (0xc8, E8), (0xe1, Ee), (0xe3, E0), (0x6e, D1), (0xe2, D4), (0xe4, B68), (0xe5, D3) })
				if (ui.BuscarId(id) is CountBox c)
					c.Valor = v;
		}

		RioWin rio;
		/// <summary>La vista del juego de la que parte el generador (la del editor que lo abrió); sin ella, la de una pantalla de 640 × 480 sobre el inicio del mundo.</summary>
		public System.Func<CamaraVista> Camara;

		CamaraVista CamaraPorOmision()
		{
			int mundoW = Actual.Mundo.Ancho * 24, mundoH = Actual.Mundo.Alto * 24, vista = 480 - 24;
			return new CamaraVista(mundoW, mundoH, (mundoW - 640) / 2, (mundoH - vista) / 2, 0, 640, 0, vista, 320, 320, vista - 1, vista);
		}

		/// <summary>FUN_0043cca5: el objeto River entra a la raíz de la pantalla y dibuja la lista de nodos de la partida con la que se trabaja.</summary>
		void AgregarRio()
		{
			if (rio != null)
				return;
			rio = new RioWin(ui, () => Actual.Rio.Nodos.Select(n => new Presentacion.Vista.NodoRio((byte)n.X, (byte)n.Y, (byte)n.Hacia, (byte)n.Desde)).ToList(),
				n =>
				{
					var (x, y, _) = Perspectiva.Proyectar(null, false, n.X * 24 + 12, n.Y * 24 + 12, Camara?.Invoke() ?? CamaraPorOmision());   // FUN_0047adbf → FUN_0047acb2
					return (x, y);
				});
			((Panel)ui.Raiz).Agregar(rio);
		}

		/// <summary>Una función del generador o de la pantalla (los pasos de FUN_0043b72b, FUN_0043ba7e y FUN_0043bb54).</summary>
		public void Paso(uint f, params object[] a)
		{
			switch (f)
			{
				case 0x0043b6e7:   // FUN_0043b6e7(semilla, ancho, alto, byte 0x11e, divisor): la partida nueva en blanco y el relieve con su divisor
					var (w, h) = ((int)a[1], (int)a[2]);
					Actual = new Partida(Actual.EscenarioEnBlanco(w, h, Valor11d, (uint)(int)a[0], (byte)(int)a[3]));
					(AnchoMapa, AltoMapa) = (w, h);
					relieve = new Relieve(Actual.Mundo, Actual.Crt) { Divisor = (int)a[4], Vida = B68 };
					generado = true;
					EnTiles = false;
					terreno.Releer();
					break;
				case 0x00488b7b: Actual.Crt.Semilla = (uint)(int)a[0]; break;   // srand(semilla)
				case 0x0043aba1: relieve.Reiniciar(); break;
				case 0x00434bd1: relieve.Sembrar((int)a[0], (int)a[1]); break;
				case 0x00434c48: relieve.Pasadas((int)a[0], (int)a[1]); break;
				case 0x0043b924: Actual.GenerarMapaCompleto((int)a[0] != 0, false, relieve); EnTiles = true; terreno.Releer(); AgregarRio(); break;
				case 0x004393f4: Actual.GenerarCampamentosDelGenerador(Valor4bbe70, 24, Enumerable.Repeat(0xffff, 8).ToArray()); terreno.Releer(); break;
				case 0x0043a722: Actual.OptimizarCampamentosDelGenerador(24); break;
				case 0x004347d6: Actual.ColocarCampamentos(); break;
				case 0x00434567: Actual.CampamentosAObjetos(); terreno.Releer(); break;
				case 0x004114b4: Actual.AsignarCiudades(Valor11d, 8); break;
				case 0x00487b90:   // strcpy a la descripción (DAT_004ca15d) o al autor (DAT_004ca17b) de la cabecera
					var destino = (int)a[0] == 0x4ca15d ? Actual.Descripcion : Actual.Autor;
					var b = System.Text.Encoding.Latin1.GetBytes((string)a[1]);
					System.Array.Copy(b, destino, System.Math.Min(b.Length, 29));   // strcpy: el texto y su 0; lo que sigue queda
					destino[System.Math.Min(b.Length, 29)] = 0;
					break;
				case 0x0045abe2: Salir(); break;   // fundido a FUN_0043b9f8: la pantalla se cierra
			}
		}

		/// <summary>FUN_0043b9f8: libera lo del generador, cierra la pantalla (0x10c) y vuelve a la anterior.</summary>
		public void Salir()
		{
			ui.MarcarId(0x10c);
			alTerminar?.Invoke(generado ? Actual : null);
		}

		/// <summary>El botón «Game Editor» (FUN_0043ba1d) cuando el anfitrión lo resuelve con <see cref="OpenArsenal.Presentacion.Editor.AccionesEditor.BotonGenerar"/>.</summary>
		public System.Action BotonGenerar;

		public System.Action<Button> Accion(uint f) => f switch
		{
			0x0043ab52 => _ => P.AlternarCasilla290(),
			0x0043b1bf => _ => P.AlternarCasilla291(),
			0x0043b72b => _ => P.GenerarTerreno(),
			0x0043bb4a => _ => P.GenerarYBuscar(),
			0x0043ba7e => _ => P.BuscarCampamentos(),
			0x0043bb54 => _ => P.CerrarPartida(),
			0x0043ba1d => _ => { if (BotonGenerar != null) BotonGenerar(); else { Paso(0x0043b924, 1); Salir(); } },   // modo 3: la canalización desde las alturas y vuelta al editor
			0x0043ba52 => _ => { Actual.RehacerCampamentos(Valor4bbe70); terreno.Releer(); },
			0x0043ac63 => _ => OpcionesAlAzar(),
			_ => null,
		};

		public System.Action<int> AlCambiar(uint f) => f switch
		{
			0x0043aa1d => opciones.Fijar4ca1e4,
			0x0043aa28 => opciones.Fijar4ca1e8,
			0x0043aa33 => opciones.Fijar4ca1ee,
			0x0043aa3d => opciones.Fijar4bbed1,
			0x0043aa47 => opciones.Fijar4bbed3,
			0x0043aa51 => opciones.FijarVidaCaminante,
			0x0043aa5b => opciones.Fijar4ca1e0,
			0x0043aa65 => opciones.Fijar4bbed4,
			0x0043aa6f => v => P.CambiarOpcion4((byte)v),
			0x0043ab31 => v => P.CambiarRegion((byte)v),
			_ => null,
		};
	}
}
