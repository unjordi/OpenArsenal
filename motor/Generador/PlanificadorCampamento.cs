using System.Collections.Generic;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor.Generador
{
	/// <summary>El planificador de campamento del generador (objeto de 0xa8 B, métodos no virtuales FUN_004380d4…FUN_0043a722): cuatro listas de
	/// edificios, dos iteradores de relleno (+0x40 por tierra, +0x70 por agua), el modo (+0xa0 = campamento) y la posición actual (+0xa2).</summary>
	/// <summary>Una celda de la lista +0x30 del planificador (el exe guarda un puntero a un u16: x | y &lt;&lt; 8).</summary>
	public sealed class CeldaRef
	{
		public int Valor;

		public CeldaRef(int valor) => Valor = valor & 0xffff;
	}

	public sealed class PlanificadorCampamento
	{
		readonly Mundo mundo;
		readonly SitiosEdificio sitios;

		/// <summary>+0x00, +0x10, +0x20, +0x30.</summary>
		public ListaCursor<Edificio> Lista0 { get; } = new();
		public ListaCursor<Edificio> Lista1 { get; } = new();
		public ListaCursor<Edificio> Lista2 { get; } = new();
		public ListaCursor<CeldaRef> Lista3 { get; } = new();

		/// <summary>+0x40 y +0x70.</summary>
		public RellenoExe Tierra { get; }
		public RellenoExe Agua { get; }

		/// <summary>+0xa0.</summary>
		public int Modo { get; }

		/// <summary>+0xa1.</summary>
		public int Alterna { get; set; }

		/// <summary>FUN_004383bd: listas vacías, los dos iteradores con sus predicados (+0x6c = FUN_004382cb, +0x9c = FUN_00438316).</summary>
		public PlanificadorCampamento(Mundo mundo, SitiosEdificio sitios, int modo)
		{
			this.mundo = mundo;
			this.sitios = sitios;
			Modo = modo & 0xff;
			Tierra = new RellenoExe(mundo.Ancho, mundo.Alto) { Predicado = (x, y) => CeldaTierra(x, y, Modo) };
			Agua = new RellenoExe(mundo.Ancho, mundo.Alto) { Predicado = (x, y) => CeldaAguaOTierra(x, y, Modo) };
		}

		/// <summary>Tile de agua para los barcos (conjunto 0x4c8c58).</summary>
		bool TileAgua(int x, int y) => mundo.PasableTile(22, mundo.CeldaCruda(x, y) & 0xff);

		bool Bit8Zona(int x, int y) => (sitios.ZonaAlta(sitios.Indice(x, y)) & 8) != 0;

		/// <summary>FUN_004382cb: el tile está en el conjunto del bulldozer (0x4c8c40) y el territorio es libre o del campamento.</summary>
		public bool CeldaTierra(int x, int y, int modo) =>
			mundo.PasableTile(0, mundo.CeldaCruda(x, y) & 0xff) && sitios.DuenoCompatible(y * mundo.Ancho + x, modo);

		/// <summary>FUN_00438316: tile de agua, o bit 8 de la zona y territorio libre o del campamento.</summary>
		public bool CeldaAguaOTierra(int x, int y, int modo) =>
			TileAgua(x, y) || (Bit8Zona(x, y) && sitios.DuenoCompatible(y * mundo.Ancho + x, modo));

		/// <summary>FUN_00438370: tile de agua o bit 8 de la zona.</summary>
		public bool CeldaAgua(int x, int y) => TileAgua(x, y) || Bit8Zona(x, y);

		/// <summary>FUN_00438853: la celda (x | y &lt;&lt; 8) corrida un paso según el tile que pisa: 0x49–0x4b y 0x8b hacia y + 1, 0x4c–0x4e y 0x8e hacia
		/// y − 1, 0x4f–0x51 y 0x8d hacia x − 1, 0x52–0x54 y 0x87 hacia x + 1 (envuelto una vez); cualquier otro tile la deja igual.</summary>
		public int Desvio(int celda)
		{
			int x = celda & 0xff, y = (celda >> 8) & 0xff;
			switch (mundo.Celda(x, y) & 0x1ff)
			{
				case 0x49: case 0x4a: case 0x4b: case 0x8b: y = EnvolverY(y + 1); break;
				case 0x4c: case 0x4d: case 0x4e: case 0x8e: y = EnvolverY(y - 1); break;
				case 0x4f: case 0x50: case 0x51: case 0x8d: x = EnvolverX(x - 1); break;
				case 0x52: case 0x53: case 0x54: case 0x87: x = EnvolverX(x + 1); break;
			}

			return (x & 0xff) | (y & 0xff) << 8;
		}

		int EnvolverX(int x) => x < 0 ? x + mundo.Ancho : x >= mundo.Ancho ? x - mundo.Ancho : x;

		int EnvolverY(int y) => y < 0 ? y + mundo.Alto : y >= mundo.Alto ? y - mundo.Alto : y;

		/// <summary>FUN_004387b2: ¿sirve la celda para que el camino del campamento pase por ella? Bit 8 de su zona, territorio libre o del campamento,
		/// aún sin marcar en el iterador de agua, y alcanzable desde algún edificio de <see cref="Lista1"/> y —desviada por su tile— de <see cref="Lista2"/>.</summary>
		public bool CeldaValida(int x, int y)
		{
			if (!Bit8Zona(x, y) || !sitios.DuenoCompatible(y * mundo.Ancho + x, Modo))
				return false;
			if (Agua.Marcada(x, y))
				return false;
			var celda = x | y << 8;
			return sitios.AlgunoLlega(Lista1.Elementos, celda) && sitios.AlgunoLlega(Lista2.Elementos, Desvio(celda));
		}

		/// <summary>FUN_004380d4: <paramref name="n"/> edificios del tipo de la fábrica, cada uno del campamento <paramref name="pos"/> (la vslot 0x280 fija +0x1c y +0x1d), sin esquina
		/// aún, con el encargo, agregados a la lista.</summary>
		public static void CrearEdificios(int n, int tipo, int pos, ListaCursor<Edificio> lista, int encargo)
		{
			for (var i = 0; i < (n & 0xff); i++)
				lista.AgregarTras(new Edificio(tipo, 0, 0) { Dueno = pos & 0xff, DuenoOriginal = pos & 0xff, Encargo = encargo & 0xff });
		}

		/// <summary>FUN_0043811d: los edificios que pide el nivel (1–5) del campamento, en la lista +0x00: un HQ (10) y cuatro casas (0), luego
		/// por nivel refinerías (5), fundiciones (2), astilleros (3), fábricas (1) y aeródromos (4). Deja el cursor en el primero y lo devuelve.</summary>
		public Edificio CrearInicial(int campo, int nivel)
		{
			void C(int n, int tipo) => CrearEdificios(n, tipo, campo, Lista0, 0xff);
			C(1, 10);
			sitios.EntradaBase[campo & 7] = Lista0.Elementos[0].Entrada(mundo);   // la 0x280 del HQ (FUN_00461448) guarda su entrada en DAT_004c83d4
			C(4, 0);
			switch (nivel & 0xff)
			{
				case 1: C(1, 5); C(1, 2); C(1, 3); C(2, 1); break;
				case 2: C(2, 5); C(2, 2); C(2, 3); C(3, 1); C(1, 4); break;
				case 3: C(2, 5); C(3, 2); C(3, 3); C(4, 1); C(2, 4); break;
				case 4: C(3, 5); C(3, 2); C(4, 3); C(5, 1); C(3, 4); break;
				case 5: C(3, 5); C(4, 2); C(4, 3); C(6, 1); C(4, 4); break;
			}

			Lista0.Primero();
			return Lista0.Elementos[0];
		}

		/// <summary>La lista global de edificios (DAT_004c83a0).</summary>
		public ListaCursor<Edificio> Global => sitios.ListaGlobal;

		/// <summary>FUN_004382a9: marca el edificio como del generador (+0x33 |= 0x80), aplica su vslot 0x2d8 y lo agrega a la lista global.</summary>
		public bool Activar(Edificio e)
		{
			e.Banderas |= 0x80000000u;
			sitios.Colocar(e);
			Global.AgregarTras(e);
			return true;
		}

		/// <summary>+0xa2 y +0xa4: la esquina del edificio que se mira.</summary>
		public int PosX { get; private set; }
		public int PosY { get; private set; }

		/// <summary>+0xa6.</summary>
		public int Limite { get; private set; }

		/// <summary>FUN_00438e94: vacía los dos iteradores, fija el límite y siembra el de tierra con las cuatro esquinas de cada edificio de
		/// <see cref="Lista0"/> cuya letra (RegistroEdificio) está en la <paramref name="plantilla"/> (cadena terminada en 0, como el strchr del exe).</summary>
		public void Preparar(int limite, byte[] plantilla)
		{
			Tierra.Vaciar();
			Agua.Vaciar();
			Alterna = 0;
			Limite = limite & 0xffff;
			Lista0.Primero();
			for (var n = Lista0.Count; n > 0; n--)
			{
				var e = Lista0.Elementos[Lista0.Cursor];
				var letra = Infra.DatosInfra.RegistroEdificio[e.Tipo * 0x40];
				if (Strchr(plantilla, letra))
				{
					PosX = e.X;
					PosY = e.Y;
					var s = e.Huella - 1;
					Tierra.Agregar(e.X, e.Y);
					Tierra.Agregar(e.X, e.Y + s);
					Tierra.Agregar(e.X + s, e.Y);
					Tierra.Agregar(e.X + s, e.Y + s);
				}

				if (Lista0.Cursor != Lista0.Count)
					Lista0.Cursor++;
			}
		}

		static bool Strchr(byte[] cadena, byte c)
		{
			for (var i = 0; i < cadena.Length; i++)
			{
				if (cadena[i] == c)
					return true;
				if (cadena[i] == 0)
					return false;
			}

			return false;
		}

		/// <summary>FUN_00438c01: la búsqueda del planificador. Siembra los iteradores (<see cref="Preparar"/> con <paramref name="siembra"/>) y, anillo por
		/// anillo, expande el de tierra: cada celda que no sirve de camino (<see cref="CeldaValida"/> falso) recibe a los edificios de <see cref="Lista0"/>
		/// aún sin colocar cuya letra queda en <paramref name="plantilla"/> (la 0x2d0 de su clase); los colocados se activan, y los de tipo 1 y 3 pasan a
		/// <see cref="Lista1"/> y <see cref="Lista2"/>. Devuelve true si todos quedaron colocados; si se acaba el límite, retira los del campamento y
		/// devuelve false.</summary>
		public bool Buscar(int limite, byte[] plantilla, byte[] siembra)
		{
			Preparar(limite, siembra);
			var local = new byte[17];
			for (var i = 0; i < 16 && i < plantilla.Length && plantilla[i] != 0; i++)
				local[i] = plantilla[i];
			while (true)
			{
				Tierra.Anillo++;
				Tierra.Tope = Tierra.Cuenta;
				if (Limite < Tierra.Anillo)
				{
					Global.Primero();
					while (Global.Cursor != Global.Count)
					{
						var g = Global.Elementos[Global.Cursor];
						if (g.Dueno == Modo)
						{
							g.Banderas &= 0x7fffffffu;
							sitios.Retirar(g);
							Global.Quitar();
						}
						else
							Global.Cursor++;
					}

					Lista1.Primero();
					while (Lista1.Count != 0)
						Lista1.Quitar();
					Lista2.Primero();
					while (Lista2.Count != 0)
						Lista2.Quitar();
					return false;
				}

				while (Tierra.SiguienteConExtra(out var x, out var y, Modo, (cx, cy, m) => CeldaTierra(cx, cy, m)))
				{
					PosX = x;
					PosY = y;
					if (CeldaValida(x, y))
					{
						Agua.Agregar(x, y);
						continue;
					}

					var todos = true;
					Lista0.Primero();
					if (Lista0.Cursor == Lista0.Count)
						return true;
					do
					{
						var e = Lista0.Elementos[Lista0.Cursor];
						if ((e.Banderas & 0x80000000u) == 0)
						{
							var letra = Infra.DatosInfra.RegistroEdificio[e.Tipo * 0x40];
							var k = System.Array.IndexOf(local, letra);
							if (k >= 0 && k < 16 + 1)
							{
								if (sitios.Sitio2d0(e, x, y))
								{
									Activar(e);
									if (local[k + 1] == (byte)'1')
										local[k] = (byte)'0';
									if (e.Tipo == 1)
										Lista1.AgregarTras(e);
									else if (e.Tipo == 3)
										Lista2.AgregarTras(e);
								}
								else
									todos = false;
							}
						}

						if (Lista0.Cursor != Lista0.Count)
							Lista0.Cursor++;
					}
					while (Lista0.Cursor != Lista0.Count);
					if (todos)
						return true;
				}

				Alterna ^= 1;
				if (Alterna != 0)
				{
					Agua.Tope = Agua.Cuenta;
					if (Agua.Expandidos < Agua.Cuenta)
						while (Agua.SiguienteConExtra(out var ax, out var ay, Modo, (cx, cy, m) => CeldaAguaOTierra(cx, cy, m)))
						{
							PosX = ax;
							PosY = ay;
							if ((mundo.Zonas.Cruda(ax, ay) & 0x800) != 0)
								Tierra.Agregar(ax, ay);
						}
				}
			}
		}

		/// <summary>FUN_00439b7a: ¿alguna celda de <see cref="Lista3"/> está a <paramref name="max"/> o menos de (x, y)? (distancia de ajedrez toroidal,
		/// FUN_0043129b). Recorre desde el primero y deja el cursor donde para (o en la cola).</summary>
		public bool CercaDeLista3(int x, int y, int max)
		{
			Lista3.Primero();
			for (var n = Lista3.Count; n > 0; n--)
			{
				var c = Lista3.Elementos[Lista3.Cursor].Valor;
				if ((short)(mundo.Distancia(c & 0xff, c >> 8, x, y) & 0xff) <= (short)max)
					return true;
				if (Lista3.Cursor != Lista3.Count)
					Lista3.Cursor++;
			}

			return false;
		}

		/// <summary>La activación completa de un edificio colocado (0x284 y el id 0xc8): la pone la partida (<c>Partida.ActivarEdificio</c>).</summary>
		public System.Action<Edificio> ActivarEdificio { get; set; } = _ => { };

		/// <summary>FUN_00439150: un paso de la extensión del campamento. Sube el anillo del iterador de tierra y, mientras no pase del límite y queden
		/// edificios en <see cref="Lista0"/>, expande: cada celda que no sirve de camino recibe al primer edificio de la lista que cabe (0x2d0): se
		/// puntúa (0x2d8), se activa (0x284 + 0xc8), entra a la lista global tras el cursor y sale de la lista; si se acaban, devuelve false. Las celdas de
		/// camino van al iterador de agua, que alterna con el de tierra como en <see cref="Buscar"/>.</summary>
		public bool Extender()
		{
			Tierra.Anillo++;
			Tierra.Tope = Tierra.Cuenta;
			if (!(Tierra.Anillo < (short)Limite && Lista0.Count != 0))
				return false;
			while (Tierra.SiguienteConExtra(out var x, out var y, Modo, (cx, cy, m) => CeldaTierra(cx, cy, m)))
			{
				PosX = x;
				PosY = y;
				if (CeldaValida(x, y))
				{
					Agua.Agregar(x, y);
					continue;
				}

				Lista0.Primero();
				while (Lista0.Cursor != Lista0.Count)
				{
					var e = Lista0.Elementos[Lista0.Cursor];
					if (!sitios.Sitio2d0(e, x, y))
					{
						if (Lista0.Cursor != Lista0.Count)
							Lista0.Cursor++;
						continue;
					}

					sitios.Colocar(e);
					ActivarEdificio(e);
					Global.AgregarTras(e);
					Lista0.Quitar();
					if (Lista0.Count == 0)
						return false;
				}
			}

			Alterna ^= 1;
			if (Alterna != 0)
			{
				Agua.Tope = Agua.Cuenta;
				if (Agua.Expandidos < Agua.Cuenta)
					while (Agua.SiguienteConExtra(out var ax, out var ay, Modo, (cx, cy, m) => CeldaAguaOTierra(cx, cy, m)))
					{
						PosX = ax;
						PosY = ay;
						if ((mundo.Zonas.Cruda(ax, ay) & 0x800) != 0)
							Tierra.Agregar(ax, ay);
					}
			}

			return true;
		}

		/// <summary>El cierre de la activación (id primero y luego la 0x284): lo pone la partida.</summary>
		public System.Action<Edificio> ActivarEdificioIdPrimero { get; set; } = _ => { };

		/// <summary>FUN_00438fda: cada edificio de <see cref="Lista0"/> recibe su id y su activación (0xc8 y 0x284), pierde la marca de generador
		/// (+0x33 &amp; 0x7f) y sale de la lista.</summary>
		public void Liberar()
		{
			Lista0.Primero();
			while (Lista0.Count != 0)
			{
				var e = Lista0.Elementos[Lista0.Cursor];
				ActivarEdificioIdPrimero(e);
				e.Banderas &= 0x7fffffffu;
				Lista0.Quitar();
			}
		}

		/// <summary>FUN_004390c7: prepara el planificador para una extensión: descarta lo que quedaba en <see cref="Lista0"/> (FUN_0041c277 lo quita y lo
		/// destruye), toma los edificios ya colocados del campamento (FUN_00435dbe con todos los tipos), siembra los iteradores con los de las letras de
		/// la <paramref name="plantilla"/> (<see cref="Preparar"/>), vacía la lista y la llena con <paramref name="n"/> edificios nuevos del <paramref name="tipo"/>.</summary>
		public void PrepararExtension(int n, int tipo, int limite, byte[] plantilla, int encargo)
		{
			Lista0.Primero();
			while (Lista0.Count != 0)
				Lista0.Quitar();
			sitios.RecolectarPorTipoYDueno(Lista0, -1, Modo, false);
			Preparar(limite, plantilla);
			Lista0.Primero();
			while (Lista0.Count != 0)
				Lista0.Quitar();
			CrearEdificios(n, tipo, Modo, Lista0, encargo);
		}

		/// <summary>FUN_00439022: la extensión de varios campamentos a la vez. Prepara a cada planificador (<see cref="PrepararExtension"/>) y luego, en
		/// rondas, da un paso a cada uno (<see cref="Extender"/>); el que ya no puede seguir sale de la ronda. Medido en el exe: cada planificador recibe
		/// un paso por ronda, en el orden de la lista, y el que devuelve false se quita al momento.</summary>
		public static void ExtenderLista(IReadOnlyList<PlanificadorCampamento> planes, int n, int tipo, int radio, byte[] plantilla, int encargo)
		{
			if (n <= 0)
				return;
			foreach (var p in planes)
				p.PrepararExtension(n, tipo, radio, plantilla, encargo);
			var activos = new List<PlanificadorCampamento>(planes);
			while (activos.Count != 0)
				for (var i = 0; i < activos.Count;)
				{
					if (activos[i].Extender())
						i++;
					else
						activos.RemoveAt(i);
				}
		}

		/// <summary>FUN_00439890: crea un búnker (6) del campamento con el <paramref name="encargo"/> y lo coloca en la primera celda de tierra que lo
		/// admite (0x2d0), anillo por anillo hasta el límite: lo puntúa (0x2d8), lo activa (0x284 + 0xc8), le fija el enlace 4 (<paramref name="enlace4"/>) y
		/// la variable 0x22 (<paramref name="variable22"/>, con los bytes cambiados; −1 = ninguna) y lo agrega a la lista global. Sin sitio, lo descarta.</summary>
		public void ColocarBunker(int encargo, Edificio enlace4, int variable22)
		{
			var b = new Edificio(6, 0, 0) { Dueno = Modo, DuenoOriginal = Modo, Encargo = encargo & 0xff, Banderas = 0x100, Vida = Datos.Edificios.VidaMax[6] };
			Tierra.Anillo++;
			Tierra.Tope = Tierra.Cuenta;
			while (Tierra.Anillo <= (short)Limite)
			{
				while (Tierra.SiguienteConExtra(out var x, out var y, Modo, (cx, cy, m) => CeldaTierra(cx, cy, m)))
				{
					PosX = x;
					PosY = y;
					if (!sitios.Sitio2d0(b, x, y))
						continue;
					sitios.Colocar(b);
					ActivarEdificio(b);
					if (enlace4 != null)
						b.Trabajos.Enlazar(4, enlace4);
					if (variable22 >= 0)
						b.Trabajos.Fijar(0x22, (variable22 & 0xff) << 8 | variable22 >> 8 & 0xff);
					Global.AgregarTras(b);
					return;
				}

				Tierra.Anillo++;
				Tierra.Tope = Tierra.Cuenta;
			}
		}

		/// <summary>FUN_00439747: por cada edificio de <see cref="Lista0"/> cuya letra está en la <paramref name="plantilla"/>, siembra el iterador de tierra con sus
		/// cuatro esquinas (vaciándolo antes) y le coloca un búnker con el <paramref name="encargo"/> y ese edificio como enlace 4.</summary>
		public void ColocarBunkers(int encargo, byte[] plantilla, int limite)
		{
			Limite = limite & 0xffff;
			Lista0.Primero();
			for (var n = Lista0.Count; n > 0; n--)
			{
				var e = Lista0.Elementos[Lista0.Cursor];
				if (Strchr(plantilla, Infra.DatosInfra.RegistroEdificio[e.Tipo * 0x40]))
				{
					Tierra.Vaciar();
					PosX = e.X;
					PosY = e.Y;
					var s = e.Huella - 1;
					Tierra.Agregar(e.X, e.Y);
					Tierra.Agregar(e.X, e.Y + s);
					Tierra.Agregar(e.X + s, e.Y);
					Tierra.Agregar(e.X + s, e.Y + s);
					ColocarBunker(encargo, e, -1);
				}

				if (Lista0.Cursor != Lista0.Count)
					Lista0.Cursor++;
			}
		}

		/// <summary>FUN_004388eb: desde la celda (x, y) sube por los padres del iterador de tierra hasta su raíz y, si el iterador de agua conoce esa raíz con
		/// padre, escribe un muelle (FUN_00436942, de 7 a 9) en ella y otro en la raíz de su cadena de agua; sigue desde esa celda en tierra.</summary>
		public void MarcarMuelles(int x, int y) => Muelles.MuellesDelCamino(new RejillasMundo(mundo), Tierra, Agua, x, y);

		/// <summary>FUN_00438498: la búsqueda de caminos del campamento. Siembra el iterador de tierra con las entradas de las fábricas y del HQ del
		/// campamento que quedan en la zona de su base y reúne en <see cref="Lista0"/> los edificios de otra zona; deja un representante por grupo de
		/// edificios a 14 celdas o menos; expande tierra y agua alternando y, cada vez que una celda de tierra no válida cae en la entrada de alguno de la lista,
		/// marca los muelles de su camino y lo saca de la lista, hasta vaciarla o agotar los dos iteradores.</summary>
		public void BuscarCaminos()
		{
			var @base = sitios.EntradaBase[Modo & 7] & 0xffff;
			Alterna = 0;
			Tierra.Predicado = (x, y) => mundo.PasableTile(0, mundo.CeldaCruda(x, y) & 0xff);
			Agua.Predicado = (x, y) => CeldaAgua(x, y);
			Tierra.Vaciar();
			Agua.Vaciar();
			Global.Cursor = 0;
			foreach (var e in sitios.Escanear())
			{
				var tipo = e.Tipo;
				if (tipo > 10 && tipo != 12)
					continue;
				var entrada = e.Entrada(mundo);
				if (mundo.Zonas.Misma(entrada & 0xff, entrada >> 8, @base & 0xff, @base >> 8))
				{
					if (e.Dueno == Modo && (tipo == 1 || tipo == 10))
						Tierra.Agregar(entrada & 0xff, entrada >> 8);
				}
				else
					Lista0.AgregarTras(e);
			}

			Lista0.Primero();
			if (Lista0.Cursor != Lista0.Count)
				do
				{
					var nodoA = Lista0.Cursor;
					var a = Lista0.Elementos[nodoA];
					var ca = a.Centro(mundo);
					Lista0.Primero();
					while (Lista0.Cursor != Lista0.Count)
					{
						var b = Lista0.Elementos[Lista0.Cursor];
						var cb = b.Centro(mundo);
						if (ReferenceEquals(a, b) || b.Tipo == 10 || !mundo.Zonas.Misma(ca & 0xff, ca >> 8, cb & 0xff, cb >> 8)
							|| (byte)mundo.Distancia(ca & 0xff, ca >> 8, cb & 0xff, cb >> 8) > 14)
						{
							if (Lista0.Cursor != Lista0.Count)
								Lista0.Cursor++;
						}
						else
						{
							if (Lista0.Cursor < nodoA)
								nodoA--;
							Lista0.Quitar();
						}
					}

					Lista0.Cursor = nodoA;
					if (Lista0.Cursor != Lista0.Count)
						Lista0.Cursor++;
				}
				while (Lista0.Cursor != Lista0.Count);
			do
			{
				Tierra.Tope = Tierra.Cuenta;
				if (Tierra.Cuenta <= Tierra.Expandidos)
				{
					Agua.Tope = Agua.Cuenta;
					if (Agua.Cuenta <= Agua.Expandidos)
						break;
				}

				while (true)
				{
					if (Tierra.Siguiente(out var x, out var y))
					{
						PosX = x;
						PosY = y;
						if (!CeldaValida(x, y))
						{
							var celda = x | y << 8;
							Lista0.Primero();
							while (Lista0.Cursor != Lista0.Count)
							{
								var e = Lista0.Elementos[Lista0.Cursor];
								var ent = e.Entrada(mundo);
								if ((ent & 0xffff) == celda)
								{
									MarcarMuelles(x, y);
									Lista0.Quitar();
									break;
								}

								if (Lista0.Cursor != Lista0.Count)
									Lista0.Cursor++;
							}
						}
						else
							Agua.Agregar(x, y);
						continue;
					}

					break;
				}

				Alterna ^= 1;
				if (Alterna != 0)
					while (Agua.Siguiente(out var ax, out var ay))
					{
						PosX = ax;
						PosY = ay;
						if ((mundo.Zonas.Cruda(ax, ay) & 0x800) != 0)
							Tierra.Agregar(ax, ay);
					}
			}
			while (Lista0.Count != 0);
			Lista0.Primero();
			while (Lista0.Count != 0)
				Lista0.Quitar();
		}

		static readonly int[] TilesBunker = { 0x71, 0x74, 0x78, 0x72 };
		static readonly int[] TilesRampaBunker = { 0x4a, 0x4d, 0x50, 0x53 };

		/// <summary>FUN_00437146: una celda envuelta una vez para la lista +0x30.</summary>
		CeldaRef NuevaCelda(int x, int y)
		{
			x = x < 0 ? x + mundo.Ancho : x >= mundo.Ancho ? x - mundo.Ancho : x;
			y = y < 0 ? y + mundo.Alto : y >= mundo.Alto ? y - mundo.Alto : y;
			return new CeldaRef((x & 0xff) | (y & 0xff) << 8);
		}

		/// <summary>FUN_004399ce: reúne los sitios de búnker del campamento. Toma sus edificios colocados, siembra el iterador con los de la plantilla
		/// «QFSAEURTO» (<see cref="Preparar"/> con <paramref name="limite"/>) y expande la tierra hasta el <paramref name="radio"/>: las celdas de tile 0x71, 0x74,
		/// 0x78 o 0x72, y las de rampa (0x4a, 0x4d, 0x50, 0x53) a más de 3 de otra ya elegida, entran a <see cref="Lista3"/>. Luego, por cada una (vaciando
		/// el iterador y sembrándolo con ella) coloca un búnker con la variable 0x22 = esa celda (<see cref="ColocarBunker"/>).</summary>
		public void BuscarSitiosBunker(int encargo, int radio, int limite)
		{
			sitios.RecolectarPorTipoYDueno(Lista0, -1, Modo, true);
			Preparar(limite, System.Text.Encoding.ASCII.GetBytes("QFSAEURTO\0"));
			Lista0.Primero();
			while (Lista0.Count != 0)
				Lista0.Quitar();
			Tierra.Anillo++;
			Tierra.Tope = Tierra.Cuenta;
			if (Tierra.Anillo <= (short)radio)
				while (true)
				{
					if (Tierra.SiguienteConExtra(out var x, out var y, Modo, (cx, cy, m) => CeldaTierra(cx, cy, m)))
					{
						PosX = x;
						PosY = y;
						var tile = mundo.CeldaCruda(x, y) & 0xff;
						if (System.Array.IndexOf(TilesBunker, tile) < 0)
						{
							if (System.Array.IndexOf(TilesRampaBunker, tile) < 0)
								continue;
							if (CercaDeLista3(x, y, 3))
								continue;
						}

						Lista3.AgregarTras(NuevaCelda(x, y));
						continue;
					}

					Tierra.Anillo++;
					Tierra.Tope = Tierra.Cuenta;
					if (Tierra.Anillo > (short)radio)
						break;
				}

			Lista3.Primero();
			while (Lista3.Count != 0)
			{
				Tierra.Vaciar();
				var c = Lista3.Elementos[Lista3.Cursor].Valor;
				Tierra.Agregar(c & 0xff, c >> 8);
				ColocarBunker(encargo, null, c);
				Lista3.Quitar();
			}
		}

		/// <summary>FUN_004396a0: el cierre de un campamento. Toma sus edificios, les pone búnkeres según tres plantillas (encargos 0x28 «QUROT», 0x29 «QAST» y
		/// 0x27 «QFSERO»), busca los caminos entre sus grupos (<see cref="BuscarCaminos"/>) y reparte los sitios de búnker restantes.</summary>
		public void CerrarCampamento()
		{
			Lista0.Primero();
			while (Lista0.Count != 0)
				Lista0.Quitar();
			sitios.RecolectarPorTipoYDueno(Lista0, -1, Modo, true);
			ColocarBunkers(0x28, System.Text.Encoding.ASCII.GetBytes("QUROT\0"), 10);
			ColocarBunkers(0x29, System.Text.Encoding.ASCII.GetBytes("QAST\0"), 8);
			ColocarBunkers(0x27, System.Text.Encoding.ASCII.GetBytes("QFSERO\0"), 6);
			Lista0.Primero();
			while (Lista0.Count != 0)
				Lista0.Quitar();
			BuscarCaminos();
			BuscarSitiosBunker(0x27, 0x19, 10);
			Lista0.Primero();
			while (Lista0.Count != 0)
				Lista0.Quitar();
		}

		/// <summary>FUN_00438986: recorre el mapa fila por fila; en cada celda con la marca 0x800 de la rejilla cuyo coste (x + 2, y + 2) llega a
		/// <paramref name="costeMinimo"/>, de zona mayor de 400, con sitio válido para el HQ, sin un tipo 10 a menos de <paramref name="radioHq"/>, con el
		/// radio libre y que el planificador logra completar (los cuatro <see cref="Buscar"/>), libera el campamento, lo agrega a <paramref name="planes"/>,
		/// le asigna ciudad (<paramref name="alEncontrar"/>, con el campamento) y pasa al siguiente. Devuelve true al llegar a 8 campamentos.</summary>
		public static bool BuscarCampamentos(Mundo mundo, SitiosEdificio sitios, ListaCursor<PlanificadorCampamento> planes, int nivel, int radioHq,
			int limiteB, int limiteA, int costeMinimo, int radioLibre, System.Action<PlanificadorCampamento> preparar, System.Action<int> alEncontrar, ref int campamento)
		{
			var enc = System.Text.Encoding.ASCII;
			var actual = campamento;
			PlanificadorCampamento Nuevo()
			{
				var p = new PlanificadorCampamento(mundo, sitios, actual);
				preparar(p);
				return p;
			}

			var plan = Nuevo();
			var hq = plan.CrearInicial(actual, nivel);
			for (var y = 0; y < mundo.Alto; y++)
				for (var x = 0; x < mundo.Ancho; x++)
				{
					if ((short)(mundo.CeldaCruda(x, y) & 0x800) == 0)
						continue;
					if (!(costeMinimo <= sitios.Coste((short)(x + 2), (short)(y + 2))
						&& Capas.TamanoDeZona(mundo, x, y) > 400
						&& sitios.Sitio2d0(hq, x, y)
						&& sitios.TipoCerca(new Candidato(hq.Tipo, hq.X, hq.Y, hq.Dueno, hq.Encargo), radioHq & 0xff, 10, -1) == null
						&& sitios.RadioLibre(x + 2, y + 2, radioLibre)
						&& plan.Activar(hq)
						&& plan.Buscar(limiteB, enc.GetBytes("E1U1F1S1\0"), enc.GetBytes("Q\0"))))
						continue;
					if (!(plan.Buscar(limiteA, enc.GetBytes("HEU\0"), enc.GetBytes("Q\0"))
						&& plan.Buscar(limiteA, enc.GetBytes("S\0"), enc.GetBytes("QE\0"))
						&& plan.Buscar(limiteA, enc.GetBytes("AF\0"), enc.GetBytes("QUES\0"))))
						continue;
					plan.Liberar();
					planes.AgregarTras(plan);
					alEncontrar(actual);
					actual++;
					campamento = actual;
					if (actual == 8)
						return true;
					plan = Nuevo();
					hq = plan.CrearInicial(actual, nivel);
				}

			return false;
		}

		/// <summary>FUN_004393f4: el generador de campamentos. Costas (<paramref name="costas"/> = FUN_004372fb), capas de costes y zonas (FUN_004392c3,
		/// 00437e82, 00437f66 con <paramref name="radio"/> = DAT_004c9860), territorio (<paramref name="territorio"/> = FUN_0040a9d0), cuatro pasadas de
		/// <see cref="BuscarCampamentos"/> (cada una solo si la anterior no llegó a 8), el filtro de zonas 0x9fff, las seis extensiones
		/// (<see cref="ExtenderLista"/>) y el cierre de cada campamento (<see cref="CerrarCampamento"/>; FUN_0043c0d8 solo saca el nodo de la lista).
		/// <paramref name="nivel"/> = DAT_004bbe70 (2 al arrancar). Devuelve los campamentos hallados (DAT_004ca11c).</summary>
		public static int GenerarCampamentos(Mundo mundo, SitiosEdificio sitios, int nivel, int radio, System.Action costas, System.Action territorio,
			System.Action<PlanificadorCampamento> preparar, System.Action<int> alEncontrar)
		{
			var enc = System.Text.Encoding.ASCII;
			costas();
			Capas.CalcularCostes(mundo, out var coste, out var coste2, radio);
			sitios.FijarCostes(coste, coste2);   // FUN_004392c3 deja DAT_004ca1cc y DAT_004ca1d0, que leen las pasadas de búsqueda
			Capas.MarcarZonasDeBunker(mundo, radio);
			Capas.MarcarZonasCosteras(mundo, radio);
			territorio();
			var mayor = Infra.Aritmetica.MaxAbs(mundo.Ancho, mundo.Alto);
			var planes = new ListaCursor<PlanificadorCampamento>();
			var campamento = 0;
			var n10 = (byte)(nivel * 10);
			var r = (byte)(mayor / 4);
			var llena = BuscarCampamentos(mundo, sitios, planes, nivel, r, 0xc, (byte)(n10 + 10), 7, 0xb, preparar, alEncontrar, ref campamento);
			if (!llena)
				llena = BuscarCampamentos(mundo, sitios, planes, nivel, r, 0xf, (byte)(n10 * 4 / 3 + 10), 6, 10, preparar, alEncontrar, ref campamento);
			if (!llena)
			{
				r = (byte)((short)(mayor / 4) / 2);
				llena = BuscarCampamentos(mundo, sitios, planes, nivel, r, 0x12, (byte)((long)n10 * 5 / 3 + 10), 5, 9, preparar, alEncontrar, ref campamento);
				if (!llena)
					BuscarCampamentos(mundo, sitios, planes, nivel, r, 0x15, (byte)((n10 + 5) * 2), 4, 8, preparar, alEncontrar, ref campamento);
			}

			Capas.FiltrarZonas(mundo, 0x9fff);
			var lista = planes.Elementos;
			ExtenderLista(lista, nivel & 0xffff, 4, 0x3c, enc.GetBytes("FUES\0"), 0xff);
			ExtenderLista(lista, nivel & 0xffff, 7, 0xf, enc.GetBytes("A\0"), 0xff);
			ExtenderLista(lista, (nivel - 1) & 0xffff, 9, 0x1e, enc.GetBytes("FA\0"), 0xff);
			ExtenderLista(lista, (nivel - 2) & 0xffff, 8, 0xf, enc.GetBytes("T\0"), 0x2b);
			ExtenderLista(lista, (nivel - 1) & 0xffff, 8, 0x1e, enc.GetBytes("FAS\0"), 0x2a);
			ExtenderLista(lista, (nivel << 2) & 0xffff, 0, 0x3c, enc.GetBytes("QUEFS\0"), 0xff);
			foreach (var p in lista.ToArray())
				p.CerrarCampamento();
			return campamento;
		}

		/// <summary>FUN_0043a43a: búsqueda con retroceso de las posiciones de <paramref name="lista"/> (los edificios del campamento). Para el edificio del
		/// cursor recorre el cuadrado de lado <paramref name="radio"/> alrededor de (<paramref name="x"/>, <paramref name="y"/>): donde su 0x2d0 da cierto y
		/// la esquina queda en la misma zona que la de partida, suma su 0x2d8; si es el último de la lista y mejora <paramref name="mejor"/>, la guarda y
		/// asigna a todos los edificios su posición como variable 1 (esquina con los bytes cambiados); si no, avanza el cursor y recurre. Retira (0x2d4) y
		/// resta. Al terminar el cursor retrocede uno.</summary>
		public void Optimizar(ListaCursor<Edificio> lista, int x, int y, int radio, int puntos, ref int mejor)
		{
			radio &= 0xff;
			var e = lista.Elementos[lista.Cursor];
			var huella = (short)e.Huella;
			var fin = (short)(radio - huella + 1);
			for (var i = (short)-radio; i < fin; i++)
			{
				if ((short)-radio >= fin)
					continue;
				for (var cx = (x & 0xff) - radio; cx < (x & 0xff) - radio + (fin + radio); cx++)
				{
					var sitioValido = sitios.Sitio2d0(e, cx, (y & 0xff) + i);
					Traza?.Invoke($"s {e.Tipo} {cx},{(y & 0xff) + i} {(sitioValido ? 1 : 0)}");
					if (!sitioValido)
						continue;
					if (!mundo.Zonas.Misma(x & 0xff, y & 0xff, e.X, e.Y))
						continue;
					Traza?.Invoke($"v {e.Tipo} {e.X},{e.Y}");
					var s = (short)sitios.Colocar(e);
					puntos += s;
					if (lista.Cursor == lista.Count - 1)
					{
						if (puntos > mejor)
						{
							mejor = puntos;
							var guardado = lista.Cursor;
							lista.Cursor = 0;
							for (var k = lista.Count; k > 0; k--)
							{
								var q = lista.Elementos[lista.Cursor];
								q.Trabajos.Fijar(1, (q.X & 0xff) << 8 | q.Y & 0xff);
								if (lista.Cursor < lista.Count - 1)
									lista.Cursor++;
							}

							lista.Cursor = guardado;
						}
					}
					else
					{
						lista.Cursor++;
						Optimizar(lista, x, y, radio, puntos, ref mejor);
					}

					sitios.Retirar(e);
					puntos -= s;
				}
			}

			lista.Cursor--;
		}

		/// <summary>La vslot 0x32c del edificio (FUN_0040ba61, Partida.Desmontar): devuelve su huella, quita sus partes y libera sus celdas.</summary>
		/// <summary>Diagnóstico de las sondas: cada llamada a <see cref="OptimizarPosiciones"/>.</summary>
		public static System.Action<string> Traza { get; set; }

		public System.Action<Edificio> DesmontarEdificio { get; set; } = _ => { };

		/// <summary>La vslot 0x284 del edificio sin id (FUN_0040a55c): la que usa <see cref="OptimizarPosiciones"/>.</summary>
		public System.Action<Edificio> ActivarSinId { get; set; } = _ => { };

		/// <summary>FUN_0043a5ad: optimiza las posiciones de <paramref name="lista"/> alrededor de la esquina <paramref name="celda"/> (x | y &lt;&lt; 8): a cada
		/// edificio le fija la variable 1 con su esquina actual (bytes cambiados), lo desmonta (0x32c) y lo retira (0x2d4); corre <see cref="Optimizar"/>
		/// desde el primero con la mejor puntuación en −2³¹ + 1; y a cada uno le devuelve la esquina de su variable 1 (bytes cambiados), su 0x2d8 y su
		/// activación (0x284).</summary>
		public void OptimizarPosiciones(ListaCursor<Edificio> lista, int celda, int radio)
		{
			Traza?.Invoke("LLAMADA");
			if (Traza != null)
			{
				uint hz = 0;
				for (var yy = 0; yy < mundo.Alto; yy++)
					for (var xx = 0; xx < mundo.Ancho; xx++)
						hz = unchecked(hz * 1000003 + (uint)mundo.Zonas.Cruda(xx, yy));
				Traza("ZONAS " + hz + " T " + sitios.HashTerritorio());
			}
			Traza?.Invoke($"opt {celda & 0xff},{celda >> 8 & 0xff} r{radio & 0xff} n{lista.Count} " + string.Join("/", System.Linq.Enumerable.Select(lista.Elementos, q => $"{q.Tipo}@{q.X},{q.Y}")));
			lista.Primero();
			for (var k = lista.Count; k > 0; k--)
			{
				var e = lista.Elementos[lista.Cursor];
				e.Trabajos.Fijar(1, (e.X & 0xff) << 8 | e.Y & 0xff);
				DesmontarEdificio(e);
				sitios.Retirar(e);
				if (lista.Cursor < lista.Count - 1)
					lista.Cursor++;
			}

			lista.Primero();
			var mejor = -0x7fffffff;
			Optimizar(lista, celda & 0xff, celda >> 8 & 0xff, radio, 0, ref mejor);
			Traza?.Invoke("tras opt: " + string.Join("/", System.Linq.Enumerable.Select(lista.Elementos, q => (q.Trabajos.TryLeer(1, out var w1) ? ((w1 >> 8 & 0xff) + "," + (w1 & 0xff)) : "-"))));
			lista.Primero();
			for (var k = lista.Count; k > 0; k--)
			{
				var e = lista.Elementos[lista.Cursor];
				var v = e.Trabajos.TryLeer(1, out var leido) ? leido : 0;
				e.X = v >> 8 & 0xff;
				e.Y = v & 0xff;
				sitios.Colocar(e);
				ActivarSinId(e);
				if (lista.Cursor < lista.Count - 1)
					lista.Cursor++;
			}
		}

		/// <summary>FUN_0043a691: ordena la lista por huella (vslot 0xa4) de mayor a menor con pasadas de inserción hasta que ninguna mueve nada: cada
		/// edificio se quita (FUN_00421e49), se avanza por los siguientes mientras su huella sea menor (con ≥ 2 elementos) y se inserta antes del cursor
		/// (FUN_0045c8a3).</summary>
		public static void OrdenarPorHuella(ListaCursor<Edificio> lista)
		{
			if (lista.Count < 2)
				return;
			bool movido;
			do
			{
				movido = false;
				lista.Primero();
				while (lista.Cursor < lista.Count)
				{
					var e = lista.Elementos[lista.Cursor];
					lista.Quitar();
					if (lista.Count == 0)
						lista.Cursor = 0;
					var h = (short)e.Huella;
					while (lista.Cursor < lista.Count && h < (short)lista.Elementos[lista.Cursor].Huella)
					{
						movido = true;
						lista.Cursor++;
					}

					lista.AgregarAntes(e);
					if (lista.Cursor < lista.Count)
						lista.Cursor++;
				}
			}
			while (movido);
		}

		/// <summary>FUN_0043a722: optimiza las posiciones de los edificios de los ocho campamentos. Recalcula costes y rampas
		/// (<paramref name="transiciones"/> = FUN_0043dc09 antes), y por campamento: fija su punto (DAT_004ca26c) en el promedio toroidal de las esquinas de
		/// sus edificios, aparta los costeros (0x6c), los ordena por huella (<see cref="OrdenarPorHuella"/>), forma grupos alrededor del primero (los más
		/// cercanos: distancia + huella/2 ≤ radio creciente, de la misma zona) y optimiza cada grupo (<see cref="OptimizarPosiciones"/>); al final desmonta
		/// y vuelve a activar cada edificio y borra sus variables y enlaces. <paramref name="territorio"/> = FUN_0040a9d0(6).</summary>
		public static void OptimizarCampamentos(Mundo mundo, SitiosEdificio sitios, int radio, System.Action transiciones, System.Action<PlanificadorCampamento> preparar,
			System.Action<Edificio> desmontar, System.Action<Edificio> activar, System.Action<int> territorio, int solo = -1)
		{
			int Half(int v, int tam) => v > tam / 2 ? v - tam : v < -(tam / 2) ? v + tam : v;
			int Envuelve(int v, int tam) => (short)v < 0 ? tam + v : (short)v >= tam ? (short)v - tam : v & 0xff;
			var a = new ListaCursor<Edificio>();
			var b = new ListaCursor<Edificio>();
			transiciones();
			Capas.CalcularCostes(mundo, out var coste, out var coste2, radio);
			Capas.AjustarCostePorRampas(mundo, coste, radio);
			sitios.FijarCostes(coste, coste2);
			for (var c = 0; c < 8; c++)
			{
				if (solo >= 0 && c != solo)
					continue;   // diagnóstico de las sondas: un solo campamento
				var n = sitios.RecolectarActivos(a, c);
				if ((short)n == 0)
					continue;
				int sx = 0, sy = 0;
				for (var k = n; k > 0; k--)
				{
					var e = a.Elementos[a.Cursor];
					var ce = e.Centro(mundo);   // la vslot 0xbc es el CENTRO (esquina + huella / 2, envuelto)
					sx += Half(ce & 0xff, mundo.Ancho);
					sy += Half(ce >> 8 & 0xff, mundo.Alto);
					if (a.Cursor < a.Count - 1)
						a.Cursor++;
				}

				a.Primero();
				var cuenta = (short)n;
				sitios.PuntosCampamento[c] = Envuelve(sx / cuenta, mundo.Ancho) | Envuelve(sy / cuenta, mundo.Alto) << 8;
				for (var k = (short)n; k > 0; k--)
				{
					if (a.Elementos[a.Cursor] is { Tipo: 3 or 5 })
						a.Quitar();
					else if (a.Cursor < a.Count - 1)
						a.Cursor++;
				}

				OrdenarPorHuella(a);
				a.Primero();
				var plan = new PlanificadorCampamento(mundo, sitios, c);
				preparar(plan);
				while (a.Count > 0 && a.Cursor < a.Count)
				{
					var primero = a.Elementos[a.Cursor];
					var cursorSiguiente = a.Cursor + 1;
					b.AgregarTras(primero);
					var x0 = primero.Centro(mundo) & 0xffff;
					var faltan = 2;
					var r = 3;
					var limite = (short)primero.Huella + 2;
					while (r < limite)
					{
						a.Primero();
						while (a.Cursor < a.Count && faltan != 0)
						{
							var q = a.Elementos[a.Cursor];
							if (a.Cursor < a.Count - 1)
								a.Cursor++;
							else
								a.Cursor = a.Count;
							var d = Logica.Terreno.Distancia.Toroidal(x0 & 0xff, x0 >> 8, q.Centro(mundo) & 0xff, q.Centro(mundo) >> 8 & 0xff, mundo.Ancho, mundo.Alto) + (short)q.Huella / 2;
							if (d <= r && !b.Contiene(q) && mundo.Zonas.Misma(x0 & 0xff, x0 >> 8, q.X, q.Y))
							{
								b.AgregarTras(q);
								faltan--;
							}
						}

						r++;
						if (faltan == 0)
							break;
					}

					plan.OptimizarPosiciones(b, x0, (byte)(limite + 1));
					b.Primero();
					while (b.Count != 0)
						b.Quitar();
					a.Cursor = System.Math.Min(cursorSiguiente, a.Count);
				}

				sitios.RecolectarActivos(a, c);
				for (var k = a.Count; k > 0; k--)
				{
					var e = a.Elementos[a.Cursor];
					desmontar(e);
					activar(e);
					e.Trabajos.BorrarVariables();
					e.Trabajos.BorrarEnlaces();
					a.Quitar();
				}
			}

			territorio(6);
		}
	}
}
