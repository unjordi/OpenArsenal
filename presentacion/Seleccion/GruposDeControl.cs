using System.Linq;
using System.Collections.Generic;
using OpenArsenal.Presentacion.Vista;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.SeleccionDelJugador
{
	/// <summary>Lo que la selección lee y escribe de una unidad: su tipo (vslot 0xa8), su grupo de control (+0x50, 0xff = ninguno) y la marca
	/// de seleccionada (+0x30 &amp; 1: Marcada = true la pone, false la quita).</summary>
	public interface ISeleccionable
	{
		int Tipo { get; }
		byte Grupo { get; set; }
		/// <summary>+0x30 &amp; 1: FUN_00455765 la pone, FUN_0045576a la quita.</summary>
		bool Marcada { get; set; }
		/// <summary>+0x2c: su id.</summary>
		int Id => 0;
		/// <summary>+0x1c: el dueño.</summary>
		byte Dueno => 0;
		/// <summary>Vslot 0x24: ¿es unidad? (falso en edificios).</summary>
		bool EsUnidad => true;
		/// <summary>+0x31 &amp; 0x20: guía de su grupo (la pone ~FUN_00426d68; el comando de red 10 la sincroniza).</summary>
		bool Guia => false;
		/// <summary>Es un edificio (sus tipos comparten numeración con los de unidad).</summary>
		bool EsEdificio => !EsUnidad;
		/// <summary>Vslot 0x40: estructura fija (FUN_00401f6e en los edificios y las defensas 39–43; FUN_004020eb, falso, en las demás unidades).</summary>
		bool Estructura => !EsUnidad || Tipo is >= 39 and <= 43;
		/// <summary>+0x32 &amp; 8: está disparando.</summary>
		bool Disparando => false;
		/// <summary>Vslot 0x2c: ¿en tierra? (verdadero en tierra y edificios; falso en naves y aviones en vuelo).</summary>
		bool EnTierra => true;
		/// <summary>Vslot 0x16c(1): el edificio necesita reparación.</summary>
		bool NecesitaReparar => false;
		/// <summary>Vslot 0x344: ¿necesita servicio? (reparar o repostar).</summary>
		bool NecesitaServicio => false;
		/// <summary>Vslot 0xd0: su nombre.</summary>
		string NombreUnidad => "";
		/// <summary>+0x1e: su rango (0 = sin rango; el texto es el 0x69 + rango).</summary>
		byte Rango => 0;
		/// <summary>Vslot 0x50: puede patrullar.</summary>
		bool PuedePatrullar => false;
		/// <summary>Vslot 0x1b4: el trabajo en curso (0 = ninguno).</summary>
		int TrabajoActual => 0;
		/// <summary>Vslot 0x1d8: la variable n si la tiene (FUN_0040f829 y FUN_004575ba toman 0xff si no).</summary>
		int? VariableSi(int n) => null;
		/// <summary>+0x30: sus banderas (0x40000 patrullando, 0x4000 y 2 del menú de producción, 0x40000000…).</summary>
		uint Banderas30 => 0;
		/// <summary>+0x32: sus banderas cortas (4: patrulla en curso).</summary>
		byte Banderas32 => 0;
		/// <summary>Vslot 0x1d4: la variable n del objeto (0 si no la tiene).</summary>
		int Variable(int n) => 0;
		/// <summary>Vslot 0x8c: tiene vida (sus renglones de impactos y armas).</summary>
		bool TieneVida => false;
		/// <summary>Vslot 0x40: se puede destruir desde su menú.</summary>
		bool Destruible => false;
		/// <summary>Los renglones del recuadro que escribe la unidad (vslots 0x358 blindaje, 0x360 experiencia, 0x364 impactos, 0x368/0x36c/0x370
		/// armas): el texto, o nada si ese renglón no va.</summary>
		string Linea(int vslot) => null;
		/// <summary>Vslot 0x304 (~FUN_00418593 en las unidades): muestra el cuadro del alcance de su arma.</summary>
		void MostrarAlcance() { }
		/// <summary>FUN_00456b92: alterna +0x30 &amp; 0x80000000 (conservarla, en el editor).</summary>
		void AlternarConservar() { }
		/// <summary>Edificio: +0x48, el tipo encargado (0xff = ninguno).</summary>
		byte Encargo => 0xff;
		/// <summary>Edificio: +0x49, la cantidad elegida (1–9).</summary>
		byte Cantidad => 0;
		/// <summary>Edificio, vslot 0x7c: produce unidades.</summary>
		bool Produce => false;
		/// <summary>Edificio, vslot 0x80: lleva el panel de cantidades.</summary>
		bool ConCantidad => false;
		/// <summary>Edificio, vslot 0x84: lleva punto de reunión.</summary>
		bool ConReunion => false;
		/// <summary>Edificio, vslot 0x1a4: ya tiene punto de reunión.</summary>
		bool ConPuntoReunion => false;
		/// <summary>Edificio, vslot 0x138: puede producir ese tipo.</summary>
		bool PuedeProducir(int tipo) => false;
		/// <summary>Edificio, vslot 0x19c: encarga ese tipo.</summary>
		void Encargar(int tipo) { }
		/// <summary>Transporte: los que lleva adentro (~FUN_00419028 y ~FUN_00419040: los de la lista de adentro con enlace 7 a él).</summary>
		IReadOnlyList<ISeleccionable> Pasajeros => System.Array.Empty<ISeleccionable>();
		/// <summary>+0x34, +0x35: su celda.</summary>
		(int X, int Y) Celda => (0, 0);
		/// <summary>Vslot 0x198: rearma el recuadro con lo suyo (en los edificios del jugador local, el menú de producción FUN_004579cd).</summary>
		void Recuadro() { }
		/// <summary>Vslot 0x5c: es el constructor (solo el bulldozer, tipo 0 de unidad; medido en las 53 unidades y 15 edificios).</summary>
		bool Constructor => false;
	}

	/// <summary>Lo que el cursor del mapa (FUN_004739d8) consulta del mundo.</summary>
	public interface IMapaCursor
	{
		/// <summary>FUN_00430ce6 sobre la rejilla DAT_004ca1c0: la palabra de la celda (envuelta).</summary>
		int Palabra(int x, int y);
		/// <summary>FUN_00455e57: el ocupante de la celda (nulo sin él o con una reserva).</summary>
		ISeleccionable Ocupante(int x, int y);
		/// <summary>FUN_0045443e(0x4c8d18, tile): el tile es de agua profunda (el paso del sumergido).</summary>
		bool AguaProfunda(int tile);
		/// <summary>FUN_00470f1e: el sumergido de la celda (nulo sin él).</summary>
		ISeleccionable Sumergido(int x, int y);
		/// <summary>Vslot 0xc4 del objeto: su punto (el punto de reunión de una fábrica).</summary>
		int PuntoReunion(ISeleccionable o);
		/// <summary>FUN_00431fce: las dos celdas están en la misma zona (capa DAT_004ca1c4 &amp; 0xff).</summary>
		bool MismaZona(int a, int b);
		/// <summary>Vslot 0x194 del objeto (el cursor sobre él; Logica.Interfaz.Cursores por clase): ajusta el cursor y las elegidas con
		/// las posibles (los tipos de la selección).</summary>
		void SobreObjeto(ISeleccionable o, ref byte cursor, ulong posibles, ref ulong elegidas);
	}

	/// <summary>Las acciones del clic sobre la vista del mapa (FUN_004748de).</summary>
	public interface IClicVista
	{
		/// <summary>~FUN_00474856 / ~FUN_0047489a: las brochas del editor (botón 8 o 0x10).</summary>
		void Brocha(bool primera);
		/// <summary>FUN_004742e1: soltar el recuadro de arrastre.</summary>
		void Soltar();
		/// <summary>FUN_004742f8: alternar con mayúsculas (la palabra de botones).</summary>
		void Alternar(int botones);
		/// <summary>FUN_00473c47: empezar el recuadro de arrastre.</summary>
		void EmpezarRecuadro();
		/// <summary>FUN_00473c8a: arrastrar el recuadro.</summary>
		void ArrastrarRecuadro();
		/// <summary>~FUN_004744cc: las órdenes a la selección sobre la celda.</summary>
		void Ordenes();
		/// <summary>~FUN_00474425: poner el punto de reunión.</summary>
		void PonerReunion();
		/// <summary>FUN_00473764: deseleccionar.</summary>
		void Deseleccionar();
		/// <summary>FUN_004469d1: el cursor.</summary>
		void Cursor(byte c);
		/// <summary>FUN_0047aeaf: centrar la vista en la celda del minimapa.</summary>
		void Centrar(int x, int y);
		/// <summary>~FUN_00446d45: mover el puntero del ratón.</summary>
		void MoverRaton(int x, int y);
		/// <summary>FUN_00456b6a: cerrar el menú del recuadro.</summary>
		void CerrarMenu();
	}

	/// <summary>Los diez grupos de control del jugador (teclas 0–9; 0x4c91e8 + k·0x24: lista de unidades y conjunto de sus tipos en +0x10, que
	/// arma el constructor) y la selección (lista DAT_004d6650, conjunto de tipos DAT_004d6660, unidad enfocada DAT_004d6674, grupo activo
	/// DAT_004bab74). Los conjuntos son de 64 tipos (dos palabras, FUN_00454369(…, 2)). La guía de cada grupo (+0x31 &amp; 0x20) la reelige
	/// <see cref="RevisarGuias"/>.</summary>
	public sealed partial class GruposDeControl : IGruposControl
	{
		public const int Grupos = 10;
		public const byte Ninguno = 0xff;

		public readonly List<ISeleccionable>[] Miembros = new List<ISeleccionable>[Grupos];
		public readonly ulong[] Tipos = new ulong[Grupos];
		public readonly List<ISeleccionable> Seleccion = new();
		public ulong TiposSeleccion;
		public ISeleccionable Enfocada;
		public byte Activo = Ninguno;

		/// <summary>Conjuntos de tipos de los dominios, en el orden de los iconos 150/152/154 del panel: mar 0x4c8c08 (tipos 0x13–0x1c y 0x2c), tierra 0x4c8b90 (0–0x12), aire 0x4c8c98.</summary>
		public readonly ulong[] Dominios = new ulong[3];

		/// <summary>DAT_004d6678 &amp; 2 (lo apaga la deselección).</summary>
		public bool Opcion2;

		/// <summary>DAT_004d6678 &amp; 8: modo editor (se selecciona lo de cualquier dueño).</summary>
		public bool Editor;

		/// <summary>DAT_004d6678 &amp; 1: colocando un edificio (la vista no toma el clic, FUN_004748de).</summary>
		public bool Colocando;

		/// <summary>El tipo del edificio en mano mientras se coloca; −1 = ninguno. El exe guarda en DAT_004d357c su prototipo (el de la tabla
		/// 0x4b7d04 + tipo·0x40).</summary>
		public int EnMano = -1;

		/// <summary>FUN_004469d1: el cursor del ratón; FUN_00443f96 / FUN_00443f9e (ocultar y mostrar el minimapa, <see cref="Vista.Minimapa"/>);
		/// ~FUN_0040f774 (la orden de obra por red, 0.4); FUN_00456b6a (cerrar el menú del recuadro).</summary>
		public System.Action<byte> PonerCursor = _ => { };
		public System.Action OcultarMinimapa = () => { }, MostrarMinimapa = () => { }, CerrarMenu = () => { };
		/// <summary>FUN_0040f774(tipo, x, y, id de la enfocada): la orden de obra por red (su receptor es FUN_0040f7ad); 0xff = solo abortar.</summary>
		public System.Action<int, int, int> OrdenDeObraPorRed = (_, _, _) => { };

		/// <summary>FUN_00458c93: empieza a colocar el edificio del tipo: DAT_004d6678 |= 3, el prototipo en mano, cursor 0 y el minimapa
		/// oculto.</summary>
		public void EmpezarColocar(int tipo)
		{
			Colocando = true;
			Opcion2 = true;
			EnMano = tipo;
			PonerCursor(0);
			OcultarMinimapa();
		}

		/// <summary>FUN_00458cba (el «thunk» de FUN_00443f9e en el decompilado): termina de colocar: DAT_004d6678 &amp;= 0xfc y el minimapa
		/// vuelve.</summary>
		public void TerminarColocar()
		{
			Colocando = false;
			Opcion2 = false;
			MostrarMinimapa();
		}

		/// <summary>FUN_0040f829 (vslot 0x19c del bulldozer, el botón de un edificio de su menú): con un trabajo en curso manda la orden de obra
		/// por red; si su variable 0xb (0xff si no la tiene; se compara en 16 bits) ya es ese tipo, termina de colocar (FUN_00458cba); si no,
		/// cierra el menú y empieza a colocarlo.</summary>
		public void EncargoDeObra(int trabajoActual, int? variable0b, int tipo)
		{
			if (trabajoActual != 0)
				OrdenDeObraPorRed(0xff, 0, 0);   // con un trabajo en curso: abortarlo (0x40f83d: 0xff, 0, 0, +0x2c)
			if ((ushort)(variable0b ?? 0xff) == (byte)tipo)
				TerminarColocar();
			else
			{
				CerrarMenu();
				EmpezarColocar(tipo);
			}
		}

		/// <summary>FUN_00456493: la tecla del menú va a la enfocada: rearma su recuadro (su vslot 0x198); sin enfocada, nada.</summary>
		public void RearmarRecuadro() => Enfocada?.Recuadro();

		/// <summary>DAT_004d6638: las órdenes elegidas (de 64) bajo el cursor.</summary>
		public ulong Elegidas;

		/// <summary>DAT_004d6648: la celda bajo el ratón (x | y &lt;&lt; 8).</summary>
		public int CeldaRaton;

		/// <summary>FUN_004739d8 (cada cuadro sobre la vista del mapa): con el minimapa visible y el ratón en su marco, cursor 0xd. Si no, la
		/// celda bajo el ratón (FUN_0047abd4, <paramref name="celda"/>); poniendo el punto de reunión (DAT_004d6687) con enfocada, cursor
		/// 0x2f si la celda está en la zona del punto de la enfocada (su 0xc4, FUN_00431fce) y 5 si no. Si no, el objeto bajo el ratón:
		/// con la celda explorada, su ocupante (FUN_00455e57, sin reservas); sin él, si el tile es de agua profunda (0x4c8d18) el sumergido
		/// de esa celda (FUN_00470f1e). Las elegidas se vacían; con grupo activo y Shift/Ctrl (DAT_004c93f8 &amp; 3), cursor 0x22 con
		/// elegidas = la selección, y 0x23 si bajo el ratón hay una unidad propia marcada; sin objeto y con selección, elegidas = la
		/// selección y cursor 8 (0x2a en formación, FUN_00422036) o, con DAT_004c93f8 &amp; 0xc, 0x28 (0x29 en formación); con objeto, su
		/// vslot 0x194 (cursor 0xb de partida). Luego cada seleccionada queda marcada si su tipo está en las elegidas. El cursor va a
		/// FUN_004469d1.</summary>
		public void CursorDelMapa(bool sobreMinimapa, (int X, int Y) celda, bool poniendoReunion, int teclas, IMapaCursor mapa)
		{
			if (sobreMinimapa)
			{
				PonerCursor(0xd);
				return;
			}

			CeldaRaton = (byte)celda.X | (byte)celda.Y << 8;
			if (poniendoReunion && Enfocada != null)
			{
				PonerCursor(mapa.MismaZona(mapa.PuntoReunion(Enfocada), CeldaRaton) ? (byte)0x2f : (byte)5);
				return;
			}

			byte cursor = 0xb;
			var palabra = mapa.Palabra(CeldaRaton & 0xff, CeldaRaton >> 8) & 0xf1ff;   // FUN_00430ce6
			BajoRaton = (palabra & 0xf000) == 0xf000 ? null : mapa.Ocupante(CeldaRaton & 0xff, CeldaRaton >> 8);
			if (BajoRaton == null && mapa.AguaProfunda(palabra & 0x1ff))
				BajoRaton = mapa.Sumergido(CeldaRaton & 0xff, CeldaRaton >> 8);
			Elegidas = 0;
			if (Activo < Grupos && (teclas & 3) != 0)
			{
				cursor = 0x22;
				Elegidas |= TiposSeleccion;
				if (BajoRaton != null && BajoRaton.EsUnidad && BajoRaton.Dueno == JugadorLocal && BajoRaton.Marcada)
					cursor = 0x23;
			}
			else if (BajoRaton == null)
			{
				if (Seleccion.Count != 0)
				{
					Elegidas |= TiposSeleccion;
					cursor = (teclas & 0xc) == 0 ? (byte)(EnFormacion ? 0x2a : 8) : (byte)(EnFormacion ? 0x29 : 0x28);
				}
			}
			else
				mapa.SobreObjeto(BajoRaton, ref cursor, TiposSeleccion, ref Elegidas);

			foreach (var u in Seleccion)
				u.Marcada = (Elegidas & Bit(u.Tipo)) != 0;
			PonerCursor(cursor);
		}

		/// <summary>FUN_004748de (el clic sobre la vista del mapa, por el cursor actual DAT_004cae84 y los botones DAT_004cae5c): colocando
		/// un edificio, nada. En el editor: con DAT_004d6685, nada; con DAT_004c93f8 &amp; 0x3c, la brocha del botón 8 o 0x10. Con
		/// DAT_004c835a &amp; 2, nada. Sin el botón 1: con el recuadro (3) lo suelta, sobre el minimapa (0x19) cursor 0xd; con el botón 2 y
		/// cursor, deselecciona y cursor 0. Con el botón 1, por cursor: 0xd (minimapa) cierra el menú, cursor 0x19 y centra; 0x19 con el
		/// botón 0x200 envuelve el ratón al marco del minimapa (si cambió, lo mueve) y centra; 3 arrastra el recuadro; 6, 9, 0xb y 0x16
		/// empiezan el recuadro y cursor 3; 7, 8, 0xa, 0xc, 0xe–0x15 y 0x24–0x2a dan las órdenes, cursor 0 y, sin DAT_004d3601 &amp; 2,
		/// deseleccionan; 0x22/0x23 alternan y cursor 0; 0x2f pone el punto de reunión y cursor 0.</summary>
		public void ClicEnVista(int teclas, int botones, int cursor, bool editorOcupado, bool sinOrdenes, bool conservarSeleccion,
			Minimapa.Marco m, int rx, int ry, int mundoAncho, int mundoAlto, IClicVista a)
		{
			if (Colocando)
				return;
			if (Editor)
			{
				if (editorOcupado)
					return;
				if ((teclas & 0x3c) != 0)
				{
					if ((botones & 8) != 0)
						a.Brocha(true);
					else if ((botones & 0x10) != 0)
						a.Brocha(false);
					return;
				}
			}

			if (sinOrdenes)
				return;
			if ((botones & 1) == 0)
			{
				if (cursor == 3)
					a.Soltar();
				else if (cursor == 0x19)
					a.Cursor(0xd);
				if ((botones & 2) == 0 || cursor == 0)
					return;
				a.Deseleccionar();
				a.Cursor(0);
				return;
			}

			void Ordenes()
			{
				a.Ordenes();
				a.Cursor(0);
				if (!conservarSeleccion)
					a.Deseleccionar();
			}

			switch (cursor)
			{
				case 3:
					a.ArrastrarRecuadro();
					return;
				case 6 or 9 or 0xb or 0x16:
					a.EmpezarRecuadro();
					a.Cursor(3);
					return;
				case 7 or 8 or 0xa or 0xc or (>= 0xe and < 0x16) or (>= 0x24 and < 0x2b):
					Ordenes();
					return;
				case 0xd:
					a.CerrarMenu();
					a.Cursor(0x19);
					a.Centrar((short)(rx - m.DespX - m.X0), (short)(ry - m.DespY - m.Y0));
					return;
				case 0x19:
				{
					if ((botones & 0x200) == 0)
						return;
					int lx = (ushort)rx, ly = (ushort)ry;
					while ((short)lx < m.X0)
						lx = (ushort)(lx + mundoAncho);
					while (m.X1 < (short)lx)
						lx = (ushort)(lx - mundoAncho);
					while ((short)ly < m.Y0)
						ly = (ushort)(ly + mundoAlto);
					while (m.Y1 < (short)ly)
						ly = (ushort)(ly - mundoAlto);
					if ((short)lx != (ushort)rx || (short)ly != (ushort)ry)
						a.MoverRaton((short)lx, (short)ly);
					a.Centrar((short)(lx - m.DespX - m.X0), (short)(ly - m.DespY - m.Y0));
					return;
				}
				case 0x22 or 0x23:
					a.Alternar(botones);
					a.Cursor(0);
					return;
				case 0x2f:
					a.PonerReunion();
					a.Cursor(0);
					return;
			}
		}

		/// <summary>DAT_004c835c: el jugador local.</summary>
		public byte JugadorLocal;

		/// <summary>DAT_004d6670: el objeto bajo el ratón.</summary>
		public ISeleccionable BajoRaton;

		/// <summary>~FUN_00474046: el menú de la selección (celdas por tipo y la de servicio, ~FUN_004564bc); el argumento dice si se arma.</summary>
		public System.Action<bool> MenuSeleccion;

		// FUN_00421e99: arma la lista de miembros de cada uno de los diez grupos
		public GruposDeControl()
		{
			for (var k = 0; k < Grupos; k++)
				Miembros[k] = new List<ISeleccionable>();
		}

		static ulong Bit(int tipo) => 1ul << (tipo & 63);

		/// <summary>FUN_00473764: quita la marca a la enfocada y a cada seleccionada, vacía la selección, cierra el menú del recuadro
		/// (FUN_00456b6a), vacía su conjunto, apaga DAT_004d6678 &amp; 2 y deja sin grupo activo (y DAT_004d6687 = 0).</summary>
		public void Deseleccionar()
		{
			if (Enfocada != null)
				Enfocada.Marcada = false;
			Enfocada = null;
			foreach (var u in Seleccion)
				u.Marcada = false;
			Seleccion.Clear();
			CerrarMenu();
			TiposSeleccion = 0;
			Opcion2 = false;
			Activo = Ninguno;
		}

		/// <summary>FUN_004220a2 (tecla del grupo): el activo otra vez deselecciona; un grupo con miembros reemplaza la selección por ellos (en
		/// su orden, marcados), con su conjunto de tipos, y pasa a ser el activo; uno vacío no hace nada.</summary>
		public void Elegir(int k)
		{
			if (k == Activo)
			{
				Deseleccionar();
				return;
			}

			if (Miembros[k].Count == 0)
				return;
			Deseleccionar();
			Activo = (byte)k;
			foreach (var u in Miembros[k])
			{
				Seleccion.Add(u);
				u.Marcada = true;
			}

			TiposSeleccion = Tipos[k];
		}

		/// <summary>FUN_00422145: disuelve el grupo (si era el activo, antes deselecciona): cada miembro queda sin grupo y el conjunto vacío.</summary>
		public void Disolver(int k)
		{
			if (k == Activo)
				Deseleccionar();
			foreach (var u in Miembros[k])
			{
				u.Grupo = Ninguno;
				QuitarGuia(u);   // FUN_004223c0(0, u)
			}
			Miembros[k].Clear();
			Tipos[k] = 0;
		}

		/// <summary>FUN_004223c0(0, u): si la unidad es guía, el comando 10 se la quita.</summary>
		void QuitarGuia(ISeleccionable u)
		{
			if (u.Guia)
				EnviarGuia?.Invoke(u, false);
		}

		/// <summary>FUN_00421f33: reelige la guía del grupo k (Logica.Unidades.Formacion.Reelegir); el anterior la pierde y el nuevo la toma por
		/// el comando 10 (FUN_004223c0 solo lo manda si la marca cambia).</summary>
		void ReelegirGuia(int k)
		{
			var r = Logica.Unidades.Formacion.Reelegir(Miembros[k].Select(m => (m, m.Estructura, FuerzaDe?.Invoke(m) ?? 0, m.Guia)),
				(a, b) => DistanciaEntre?.Invoke(a, b) ?? 0);
			if (r is not var (nuevo, viejo))
				return;
			if (viejo != null)
				QuitarGuia(viejo);
			if (!nuevo.Guia)
				EnviarGuia?.Invoke(nuevo, true);
		}

		/// <summary>FUN_004221ab: vacía los diez grupos (listas y conjuntos de tipos); las unidades conservan su número de grupo y la
		/// selección y el activo no cambian.</summary>
		public void VaciarTodos()
		{
			for (var k = 0; k < Grupos; k++)
			{
				Miembros[k].Clear();
				Tipos[k] = 0;
			}
		}

		/// <summary>FUN_004222ee (Ctrl + tecla): con selección y el grupo vacío, el grupo pasa a ser el activo, cada seleccionada entra a él
		/// (FUN_00422253) y se elige su guía (FUN_00421f33); si el grupo tiene miembros, nada.</summary>
		public void Asignar(int k)
		{
			if (Seleccion.Count == 0 || Miembros[k].Count != 0)
				return;
			Activo = (byte)k;
			foreach (var u in Seleccion)
				Poner(u, k);
			ReelegirGuia(k);
		}

		/// <summary>FUN_00422253: la unidad sale de su grupo anterior (si queda vacío se disuelve, FUN_00422145; si no, se recalcula su
		/// conjunto) y entra al final del nuevo, que recalcula el suyo.</summary>
		public void Poner(ISeleccionable u, int k)
		{
			var anterior = u.Grupo;
			if (anterior < Grupos && Miembros[anterior].Contains(u))
			{
				QuitarGuia(u);   // FUN_004223c0(0, u)
				Miembros[anterior].Remove(u);
				if (Miembros[anterior].Count == 0)
					Disolver(anterior);
				else
					Recalcular(anterior);
			}

			u.Grupo = (byte)k;
			if (k < Grupos && !Miembros[k].Contains(u))
			{
				Miembros[k].Add(u);
				Recalcular(k);
			}
		}

		/// <summary>DAT_004c9350: la cuenta de recuentos hasta la revisión de los grupos (FUN_00422401, cada 6).</summary>
		public byte Revision;

		/// <summary>Emisor del comando 10 (FUN_004223c0): pone (verdadero) o quita la marca de guía +0x31 &amp; 0x20 de la unidad; su receptor
		/// (FUN_0044ded1) la aplica al empezar el ciclo siguiente.</summary>
		public System.Action<ISeleccionable, bool> EnviarGuia;
		/// <summary>Vslot 0x10c de la unidad: su fuerza.</summary>
		public System.Func<ISeleccionable, int> FuerzaDe;
		/// <summary>FUN_0043121b sobre las celdas +0x34 de dos unidades (Chebyshev envuelta).</summary>
		public System.Func<ISeleccionable, ISeleccionable, int> DistanciaEntre;

		/// <summary>FUN_00422401 (en el recuento, tras la cola de diplomacia): con la cuenta en 0 vuelve a 5 y, en cada grupo con miembros y un
		/// solo dominio (FUN_00421fd4), reelige su guía (FUN_00421f33 = Logica.Unidades.Formacion.Reelegir): el anterior la pierde y el nuevo
		/// la toma por el comando 10 (FUN_004223c0 solo lo manda si la marca cambia); si no, baja la cuenta.</summary>
		public void RevisarGuias()
		{
			if (Revision != 0)
			{
				Revision--;
				return;
			}

			Revision = 5;
			for (var k = 0; k < Grupos; k++)
			{
				if (Miembros[k].Count != 0 && DominioUnico(k))
					ReelegirGuia(k);
			}
		}

		/// <summary>FUN_0042235f: al cargar una partida, vacía los diez grupos (FUN_004221ab) y recorre la lista de unidades de tierra: la que
		/// trae grupo (+0x50) y es del jugador local vuelve a él (FUN_00422253 = <see cref="Poner"/>); la de otro dueño lo pierde. La revisión
		/// queda en 5.</summary>
		public void Reconstruir(IEnumerable<ISeleccionable> unidades)
		{
			VaciarTodos();
			foreach (var u in unidades)
			{
				if (u.Grupo == Ninguno)
					continue;
				if (u.Dueno == JugadorLocal)
					Poner(u, u.Grupo);
				else
					u.Grupo = Ninguno;
			}
			Revision = 5;
		}

		/// <summary>FUN_00422036: la selección se mueve en formación (cursor 0x2a / 0x29) si el grupo activo es uno de los diez y tiene un solo
		/// dominio (<see cref="DominioUnico"/>).</summary>
		public bool EnFormacion => Activo < Grupos && DominioUnico(Activo);

		/// <summary>FUN_004221e2: el conjunto del grupo = los tipos de sus miembros.</summary>
		public void Recalcular(int k)
		{
			Tipos[k] = 0;
			foreach (var u in Miembros[k])
				Tipos[k] |= Bit(u.Tipo);
		}

		/// <summary>FUN_00421fd4: un grupo de 2 o más cuyos tipos caen en UNO solo de los Dominios (FUN_004544b5 = sin tipos en común).</summary>
		public bool DominioUnico(int k)
		{
			if (Miembros[k].Count < 2)
				return false;
			var n = 0;
			foreach (var d in Dominios)
				if ((Tipos[k] & d) != 0)
					n++;
			return n == 1;
		}

		/// <summary>FUN_0047393e: enfoca y marca el objeto y vacía el conjunto de la selección; si es del jugador local (o en el editor) y es
		/// unidad: la guía de un grupo elige su grupo (FUN_004220a2) y sale; si no, entra a la selección (sin repetirse) con su tipo en el
		/// conjunto. Del jugador local, al final rearma el recuadro (0x198).</summary>
		public void Seleccionar(ISeleccionable u)
		{
			if (u == null)
				return;
			Enfocada = u;
			u.Marcada = true;
			TiposSeleccion = 0;
			if (!Editor && u.Dueno != JugadorLocal)
				return;
			if (u.EsUnidad)
			{
				if (u.Guia && u.Grupo < Grupos)
				{
					Elegir(u.Grupo);
					return;
				}

				if (!Seleccion.Contains(u))
					Seleccion.Add(u);
				TiposSeleccion |= Bit(u.Tipo);
			}

			u.Recuadro();
		}

		/// <summary>FUN_004737cd: el conjunto de la selección = los tipos de sus unidades.</summary>
		public void RecalcularSeleccion()
		{
			TiposSeleccion = 0;
			foreach (var u in Seleccion)
				TiposSeleccion |= Bit(u.Tipo);
		}

		/// <summary>DAT_004d6678 &amp; 4: el menú de la selección está abierto (lo da el menú).</summary>
		public System.Func<bool> MenuAbierto = () => false;

		/// <summary>FUN_00473824 (una unidad entra a un edificio o sale del juego): si es unidad y está en la selección, sale de ella (FUN_0040f696 +
		/// FUN_00421e49), se recalcula el conjunto (FUN_004737cd) y, con el menú abierto, se rearma (FUN_00474046(1)); en todo caso sale de su
		/// grupo de control (FUN_00422253(u, 0xff)). Si estaba bajo el ratón (DAT_004d6670) queda nada; si era la enfocada (DAT_004d6674) pierde la
		/// marca (FUN_0045576a), se cierra el menú del recuadro (FUN_00456b6a) y queda nada. La marca de las que salen de la selección no se toca.</summary>
		public void Quitar(ISeleccionable u)
		{
			if (u.EsUnidad)
			{
				if (Seleccion.Remove(u))
				{
					RecalcularSeleccion();
					if (MenuAbierto())
						MenuSeleccion?.Invoke(true);
				}

				Poner(u, Ninguno);
			}

			if (BajoRaton == u)
				BajoRaton = null;
			if (Enfocada == u)
			{
				u.Marcada = false;
				CerrarMenu();
				Enfocada = null;
			}
		}

		/// <summary>FUN_004743e6 (el editor borra lo seleccionado): la vslot 0x244(0) de cada objeto de la selección, en orden, con el cursor de la lista
		/// (DAT_004d6658): si el objeto se quitó de la selección al morir, el cursor ya está en el siguiente y el paso lo salta; si era el último, termina.</summary>
		public void MatarSeleccion(System.Action<ISeleccionable> morir)
		{
			var i = 0;
			while (i != Seleccion.Count)
			{
				var cuenta = Seleccion.Count;
				morir(Seleccion[i]);
				if (Seleccion.Count < cuenta && i == Seleccion.Count)
					return;
				i++;
			}
		}

		/// <summary>Aplica lo que el Motor dice que salió en el tick (<c>Partida.SalenDeLaSeleccion</c>): <see cref="Quitar"/> a cada objeto que
		/// <paramref name="porId"/> conozca (nada si ya no existe).</summary>
		public void QuitarLosQueSalieron(IEnumerable<uint> ids, System.Func<uint, ISeleccionable> porId)
		{
			foreach (var id in ids)
				if (porId(id) is { } u)
					Quitar(u);
		}

		/// <summary>FUN_0042204a: si la selección es exactamente un grupo (todas en el grupo de la primera y tantas como él tiene), ese grupo
		/// pasa a ser el activo; si no, el activo no cambia.</summary>
		public void ActivoPorSeleccion()
		{
			if (Seleccion.Count == 0)
				return;
			var g = Seleccion[0].Grupo;
			if (g < Grupos && Seleccion.Count == Miembros[g].Count && Seleccion.TrueForAll(u => u.Grupo == g))
				Activo = g;
		}

		/// <summary>FUN_00473f16: sin selección, selecciona lo que está bajo el ratón (FUN_0047393e); con ella, recalcula su conjunto y pide el
		/// menú (~FUN_00474046).</summary>
		public void Terminar(bool menu)
		{
			if (Seleccion.Count == 0)
			{
				Seleccionar(BajoRaton);
				return;
			}

			RecalcularSeleccion();
			MenuSeleccion?.Invoke(menu);
		}

		/// <summary>FUN_004742f8 (clic con mayúsculas): si la enfocada no es unidad del jugador local, deselecciona; la enfocada queda en
		/// nada. Si bajo el ratón hay una unidad del jugador local, la agrega a la selección (marcada) o la quita (desmarcada); con grupo
		/// activo la mete en él al agregarla o la saca al quitarla (FUN_00422253), y sin él busca el activo por la selección (FUN_0042204a).
		/// Con selección queda, termina sin menú (FUN_00473f16).</summary>
		public void Alternar()
		{
			if (Enfocada != null && (!Enfocada.EsUnidad || Enfocada.Dueno != JugadorLocal))
				Deseleccionar();
			Enfocada = null;
			var u = BajoRaton;
			if (u == null || !u.EsUnidad || u.Dueno != JugadorLocal)
				return;
			var grupo = Ninguno;
			if (!Seleccion.Contains(u))
			{
				u.Marcada = true;
				Seleccion.Add(u);
				grupo = Activo;
			}
			else
			{
				u.Marcada = false;
				Seleccion.Remove(u);
			}

			if (Activo < Grupos)
				Poner(u, grupo);
			else
				ActivoPorSeleccion();
			if (Seleccion.Count != 0)
				Terminar(false);
		}

		/// <summary>FUN_00473f3c (celda de servicio del menú): deja solo las que necesitan servicio (0x344), o con el bit 0x80 de la palabra
		/// del ratón las que no; las que salen pierden la marca. Luego termina (FUN_00473f16) con el menú si iba el bit.</summary>
		public void FiltrarServicio(bool invertir)
		{
			Filtrar(u => u.NecesitaServicio != invertir);
			Terminar(invertir);
		}

		/// <summary>FUN_00473fb6 (celda de un tipo del menú; el tipo sale del sprite del botón con ~FUN_004182e9): deja solo las de ese tipo,
		/// o con el bit 0x80 de la palabra del ratón las de otro; luego termina (FUN_00473f16) con el menú si iba el bit.</summary>
		public void FiltrarTipo(int tipo, bool invertir)
		{
			Filtrar(u => (u.Tipo == tipo) != invertir);
			Terminar(invertir);
		}

		void Filtrar(System.Predicate<ISeleccionable> queda)
		{
			foreach (var u in Seleccion)
				if (!queda(u))
					u.Marcada = false;
			Seleccion.RemoveAll(u => !queda(u));
		}

		/// <summary>FUN_004742e1 (al soltar el recuadro): termina con menú (FUN_00473f16) y busca el activo por la selección (FUN_0042204a); el
		/// resto (~FUN_00443f9e, ~FUN_00446a68) es del ratón y del minimapa.</summary>
		public void Soltar()
		{
			Terminar(true);
			ActivoPorSeleccion();
		}

		/// <summary>DAT_004d6620/22: la esquina donde empezó el recuadro de arrastre (en pantalla).</summary>
		public short OrigenX, OrigenY;

		/// <summary>FUN_00473c47 (al pulsar sobre la vista): el recuadro empieza en el ratón y la selección se deshace (FUN_00473764); lo
		/// del minimapa y el límite del ratón a la vista (~FUN_00443f96, ~FUN_00446a3b) es de la interfaz.</summary>
		public void EmpezarRecuadro(short x, short y)
		{
			OrigenX = x;
			OrigenY = y;
			Deseleccionar();
		}

		/// <summary>FUN_00473c8a (al arrastrar): vacía la selección desmarcando cada una (el conjunto de tipos no se toca) y desmarca lo de
		/// bajo el ratón; las dos esquinas van a celda (FUN_0047ab15) y se ordenan; dibuja en la capa 7 el marco negro corrido (+1, +1) y el
		/// blanco (RectangleObj, FUN_00468f53). Entra cada ocupante de las celdas del rectángulo, bordes incluidos (~FUN_00455e57 con la
		/// envoltura FUN_00431164: <paramref name="ocupante"/> recibe la celda ya dentro del mundo y da nada si está vacía o reservada) que
		/// sea unidad del jugador local y no esté ya; y luego cada sumergido y cada avión en vuelo del jugador local cuya celda, en la copia
		/// más cercana (FUN_0047aa24/FUN_0047aa5f), cae estrictamente adentro (sin mirar si ya está).</summary>
		public void ArrastrarRecuadro(Interfaz ui, short x, short y, Perspectiva p, bool perspectiva, CamaraVista c,
			System.Func<int, int, ISeleccionable> ocupante, IEnumerable<ISeleccionable> sumergidos, IEnumerable<ISeleccionable> vuelo)
		{
			foreach (var u in Seleccion)
				u.Marcada = false;
			Seleccion.Clear();
			if (BajoRaton != null)
				BajoRaton.Marcada = false;
			var (ax, ay) = Perspectiva.ACelda(p, perspectiva, OrigenX, OrigenY, c);
			var (bx, by) = Perspectiva.ACelda(p, perspectiva, x, y, c);
			int x0 = System.Math.Min(ax, bx), x1 = System.Math.Max(ax, bx), y0 = System.Math.Min(ay, by), y1 = System.Math.Max(ay, by);
			new Rectangle(ui, (short)(OrigenX + 1), (short)(OrigenY + 1), (short)(x + 1), (short)(y + 1), ui.Negro, 7);
			new Rectangle(ui, OrigenX, OrigenY, x, y, ui.Blanco, 7);
			int ancho = c.MundoAncho / 24, alto = c.MundoAlto / 24;
			for (var cy = y0; cy <= y1; cy++)
				for (var cx = x0; cx <= x1; cx++)
				{
					int ex = cx < 0 ? cx + ancho : cx >= ancho ? cx - ancho : cx;
					int ey = cy < 0 ? cy + alto : cy >= alto ? cy - alto : cy;
					var u = ocupante(ex, ey);
					if (u != null && u.Dueno == JugadorLocal && u.EsUnidad && !Seleccion.Contains(u))
					{
						u.Marcada = true;
						Seleccion.Add(u);
					}
				}

			foreach (var lista in new[] { sumergidos, vuelo })
				foreach (var u in lista)
				{
					var (cx, cy) = Perspectiva.CeldaCercana(u.Celda.X, u.Celda.Y, c);
					if (u.Dueno == JugadorLocal && x0 < cx && cx < x1 && y0 < cy && cy < y1)
					{
						u.Marcada = true;
						Seleccion.Add(u);
					}
				}
		}

		// Lo que leen y llaman los widgets del HUD (GroupPanel y sus botones: GroupButton FUN_0042262c, SelectButton FUN_00422681)

		int IGruposControl.Miembros(byte grupo) => Miembros[grupo].Count;
		int IGruposControl.Seleccionadas => Seleccion.Count;
		byte IGruposControl.Elegido => Activo;
		bool IGruposControl.ConDominio(byte grupo, int dominio) => (Tipos[grupo] & Dominios[dominio]) != 0;
		void IGruposControl.Formar(byte grupo) => Asignar(grupo);
		void IGruposControl.Disolver(byte grupo) => Disolver(grupo);
		void IGruposControl.Elegir(byte grupo) => Elegir(grupo);
	}
}
