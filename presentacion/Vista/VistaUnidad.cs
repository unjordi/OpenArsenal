using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Un texto de la vista centrado en (X, Y), con contorno (FUN_0041dd47), en la fuente y con el color (de jugador) y tono de su
	/// rampa dados.</summary>
	public readonly record struct TextoEnCapa(int Capa, string Texto, int X, int Y, int Fuente, int Color, int Tono);

	/// <summary>Lo que dibuja una unidad SIN seleccionar (la selección, su barra, su ruta y su línea al blanco son del paso 15).</summary>
	public static class VistaUnidad
	{
		/// <summary>Las que dibujan torreta (vslot 0x18 = FUN_00471049).</summary>
		public static bool ConTorreta(int tipo) => tipo is 3 or (>= 8 and <= 13) or 20;


		static int Motor_Datos_Sprite(int tipo) => OpenArsenal.Motor.Datos.Unidades.Sprite[tipo];

		/// <summary>Carga del carro (vslot 0x498: 15 = FUN_00419ad5, 16 = FUN_00419b96, 17 = FUN_00419b1a, 18 = FUN_00419ac8 → nada).</summary>
		public static int Carga(int tipo) => tipo switch { 15 => 0xf64, 16 => 0x12b0, 17 => 0x10b0, _ => 0 };

		// posición (x, y) por rumbo de cada cañón de los barcos (16 pares de bytes con signo del exe; las vuelca vista-capas.py tablas)
		static readonly (int X, int Y)[] Destructor1 = { (-12, 0), (-10, -4), (-8, -7), (-3, -8), (0, -8), (3, -8), (8, -7), (10, -4), (12, 0), (11, 4), (8, 6), (4, 8), (0, 8), (-4, 8), (-8, 6), (-11, 4) };   // 0x4c459c
		static readonly (int X, int Y)[] Destructor2 = { (14, -1), (13, 3), (10, 6), (6, 9), (0, 10), (-6, 9), (-10, 6), (-13, 3), (-14, -1), (-12, -5), (-9, -8), (-4, -10), (0, -10), (4, -10), (9, -8), (12, -5) };   // 0x4c45bc
		static readonly (int X, int Y)[] Crucero1 = { (-16, 0), (-15, -4), (-11, -8), (-6, -10), (0, -12), (5, -10), (10, -8), (14, -4), (16, 0), (15, 4), (12, 8), (7, 11), (0, 12), (-7, 11), (-11, 8), (-16, 4) };   // 0x4c45e0
		static readonly (int X, int Y)[] Crucero2 = { (-10, -2), (-9, -4), (-7, -6), (-4, -8), (0, -10), (3, -8), (6, -6), (8, -4), (9, -2), (9, 1), (7, 3), (4, 5), (0, 5), (-4, 5), (-7, 3), (-9, 1) };   // 0x4c4600
		static readonly (int X, int Y)[] Crucero3 = { (19, 1), (18, 6), (14, 11), (8, 14), (0, 15), (-8, 14), (-15, 11), (-13, 6), (-20, 1), (-18, -4), (-13, -8), (-8, -11), (0, -12), (7, -11), (13, -8), (17, -4) };   // 0x4c4620
		static readonly (int X, int Y)[] Acorazado1 = { (-16, 0), (-15, -4), (-12, -8), (-7, -10), (0, -11), (6, -10), (11, -8), (14, -4), (16, 0), (15, 4), (11, 8), (7, 11), (0, 12), (-7, 11), (-12, 8), (-15, 4) };   // 0x4c4644
		static readonly (int X, int Y)[] Acorazado2 = { (-10, -2), (-10, -5), (-8, -7), (-4, -8), (0, -9), (3, -8), (7, -7), (9, -5), (10, -2), (9, 1), (7, 3), (4, 5), (0, 5), (-4, 5), (-8, 3), (-10, 1) };   // 0x4c4664
		static readonly (int X, int Y)[] Acorazado3 = { (18, 0), (17, 6), (13, 9), (7, 12), (0, 14), (-8, 13), (-14, 9), (-18, 5), (-19, 0), (-17, -5), (-13, -9), (-7, -12), (0, -13), (7, -12), (12, -9), (17, -5) };   // 0x4c4684
		public static readonly (int X, int Y)[][] TablasBarcos = { Destructor1, Destructor2, Crucero1, Crucero2, Crucero3, Acorazado1, Acorazado2, Acorazado3 };
		const int BocaCohetesX = -4, BocaCohetesY = -5, BocaCohetesZ = -14;   // 0x4b91dc
		public const int RecargaCompleta = 100;   // 0x4bc680

		/// <summary>Bocas de las hélices de los aviones (0x4b7720 + fila·0xd, fila = tipo − 0x1d posado o − 0x2d en vuelo): cantidad y
		/// 4 × (x, y, z) con signo; las vuelca vista-capas.py tablas.</summary>
		public static readonly sbyte[][] Helices =
		{
			new sbyte[] { 1, 13, 0, -3, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
			new sbyte[] { 1, 13, 0, -3, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
			new sbyte[] { 1, 11, 0, -3, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
			new sbyte[] { 1, 13, 0, -3, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
			new sbyte[] { 2, 11, 7, -3, 11, -7, -3, 0, 0, 0, 0, 0, 0 },
			new sbyte[] { 2, 12, 9, -2, 12, -9, -2, 0, 0, 0, 0, 0, 0 },
			new sbyte[] { 4, 15, 16, -2, 16, 8, -2, 16, -8, -2, 15, -16, -2 },
			new sbyte[] { 4, 14, 17, 0, 15, 8, 0, 15, -8, 0, 14, -17, 0 },
			new sbyte[] { 1, 13, 0, -3, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
			new sbyte[] { 2, -6, 8, 2, -6, -8, 2, 0, 0, 0, 0, 0, 0 }
		};

		const int PieRotonda = 0x972;   // 2418: la base giratoria de la Super Gun y de la V1 Ramp
		const int CarroRampa = 0x1090;  // 4240: el carro con la V1 sobre la rampa

		// desplazamiento de boca girado por el rumbo (FUN_00405028 con escala 1 en la vista plana): (x', y' + z')
		static (int X, int Y) Boca(int rumbo, int x, int y, int z)
		{
			var (a, b, c) = Logica.Unidades.Trig.RotarConEscala(rumbo, (sbyte)x, (sbyte)y, (sbyte)z, 1f);
			return (a, b + c);
		}

		/// <summary>Los cuadros del cuerpo según la vslot 0x18 de la clase, en orden de dibujo.</summary>
		/// <summary>Etapa del despegue del motor (FUN_004054f6 hélice, FUN_004056a5 reactor) según base − base de la tabla: cuadro base y
		/// multiplicador de z.</summary>
		static (int F, int M) Etapa(bool reactor, int rumbo, short d)
		{
			var extra = !reactor && rumbo < 8 ? 0x80 : 0;
			if (d < 0x20) return (reactor ? 0x15c0 : 0xbbc, 0);
			if (d < 0x30) return (reactor ? 0x1600 : 0xc3c, -1);
			if (d < 0x40) return (reactor ? 0x1640 : 0xcbc, -2);
			if (d < 0x50) return (reactor ? 0x1580 : 0xbfc + extra, 1);
			return (reactor ? 0x1540 : 0xc7c + extra, 2);
		}

		/// <summary>Las bocas del motor de un avión en vuelo (FUN_0040556e hélice / FUN_00405705 reactor), sin caer (+0x30 &amp; 0x40000000):
		/// por boca de la tabla 0x4b7720 (fila tipo − 0x2d) su desplazamiento girado (x', y' + (y·alabeo)/3 + z·m; la z girada no se suma) y
		/// el cuadro base F; alabeo = ±1 con +0x30 &amp; 0x20000 (+1 con &amp; 0x2000000); si no, en despegue (+0x30 &amp; 0x78000000) F y m de
		/// la etapa (FUN_004054f6 / FUN_004056a5).</summary>
		public static List<(int Dx, int Dy, int F)> Bocas(int tipo, int rumbo, uint banderas, int sprite, bool reactor)
		{
			var salida = new List<(int, int, int)>();
			rumbo &= 15;
			if ((banderas & 0x40000000) != 0)
				return salida;
			var (f, m) = (reactor ? 0x15c0 : 0xbbc, 0);
			var alabeo = 0;
			if ((banderas & 0x20000) != 0)
				alabeo = (banderas & 0x2000000) != 0 ? 1 : -1;
			else if ((banderas & 0x78000000) != 0)
				(f, m) = Etapa(reactor, rumbo, (short)(sprite - Motor_Datos_Sprite(tipo)));
			var h = Helices[tipo - 0x2d];
			for (var k = 0; k < h[0]; k++)
			{
				int ox = h[1 + 3 * k], oy = h[2 + 3 * k], oz = h[3 + 3 * k];
				var (rx, ry, _) = Logica.Unidades.Trig.RotarConEscala(rumbo, (sbyte)ox, (sbyte)oy, (sbyte)oz, 1f);
				salida.Add((rx, ry + (short)(oy * alabeo / 3 + oz * m), f));
			}

			return salida;
		}

		static void Cuerpo(List<SpriteEnCapa> s, int tipo, int capa, int x, int y, int sprite, int rumbo, int torreta, int color,
			uint banderas, int torreta2, int recarga, int b6e)
		{
			rumbo &= 15;
			void En((int X, int Y)[] t, int frame) => s.Add(new SpriteEnCapa(capa, frame, x + t[rumbo].X, y + t[rumbo].Y, false, color));
			void Barco((int X, int Y)[][] delante, int fDelante, (int X, int Y)[] detras, int fDetras)
			{
				// FUN_0042ca27 (casco) y, con rumbo < 9, los cañones de delante, la cubierta (base + rumbo + 0x10) y el de atrás; si no, al revés
				s.Add(new SpriteEnCapa(capa, sprite + rumbo, x, y, false, color));
				if (rumbo < 9)
				{
					foreach (var t in delante)
						En(t, fDelante);
					s.Add(new SpriteEnCapa(capa, sprite + rumbo + 0x10, x, y, false, color));
					En(detras, fDetras);
				}
				else
				{
					En(detras, fDetras);
					s.Add(new SpriteEnCapa(capa, sprite + rumbo + 0x10, x, y, false, color));
					foreach (var t in delante)
						En(t, fDelante);
				}
			}

			void Helices(int fila, int b72)
			{
				// la parte de dibujo de la vslot 0x4a8 = FUN_004039d6: cuadro 0xaa0 + rumbo·8 + +0x72 en cada boca girada (el autómata que
				// avanza +0x70/+0x71/+0x72 tras dibujar es del Motor)
				var h = VistaUnidad.Helices[fila];
				for (var k = 0; k < h[0]; k++)
				{
					var (dx, dy) = Boca(rumbo, h[1 + 3 * k], h[2 + 3 * k], h[3 + 3 * k]);
					s.Add(new SpriteEnCapa(capa, 0xaa0 + rumbo * 8 + (b72 & 0xff), x + dx, y + dy, false, color));
				}
			}

			void Motor(bool reactor)
			{
				// vslot 0x3b4 = FUN_0040556e (hélice) / 0x3b8 = FUN_00405705 (reactor): cuadro F + rumbo·8 (·4 el reactor) + +0x6e en cada
				// boca (Bocas); el escape del reactor lo crea EfectosDeVista.Escape con las mismas bocas
				foreach (var (dx, dy, f) in Bocas(tipo, rumbo, banderas, sprite, reactor))
					s.Add(new SpriteEnCapa(capa, f + rumbo * (reactor ? 4 : 8) + (b6e & 0xff), x + dx, y + dy, false, color));
			}

			switch (tipo)
			{
				case >= 45 and <= 53:   // FUN_00405886 (Fortress 52: FUN_00407f96 con las marcas base + rumbo + 0x984 con +0x32 & 8): rumbo < 8
				{                       // motor y cuerpo, si no cuerpo y motor (el +0x6e que avanza al dibujar es del Motor)
					if (rumbo < 8)
						Motor(false);
					s.Add(new SpriteEnCapa(capa, sprite + rumbo, x, y, false, color));
					if (tipo == 52 && (banderas >> 16 & 8) != 0)
						s.Add(new SpriteEnCapa(capa, sprite + rumbo + 0x984, x, y, false, color));
					if (rumbo >= 8)
						Motor(false);
					break;
				}
				case 54:  // FUN_00408082: al revés, rumbo < 8 cuerpo y reactor
					if (rumbo >= 8)
						Motor(true);
					s.Add(new SpriteEnCapa(capa, sprite + rumbo, x, y, false, color));
					if (rumbo < 8)
						Motor(true);
					break;
				case >= 29 and <= 37:   // FUN_00403ad7 (Fortress 36: FUN_00404cf2, con las marcas de la bomba armada base + rumbo + 0x984
				{                       // con +0x32 & 8): con rumbo < 8 las hélices primero, si no después
					if (rumbo < 8)
						Helices(tipo - 0x1d, torreta2);
					s.Add(new SpriteEnCapa(capa, sprite + rumbo, x, y, false, color));
					if (tipo == 36 && (banderas >> 16 & 8) != 0)
						s.Add(new SpriteEnCapa(capa, sprite + rumbo + 0x984, x, y, false, color));
					if (rumbo >= 8)
						Helices(tipo - 0x1d, torreta2);
					break;
				}
				case 38:  // FUN_00403b4e: solo el cuerpo
					s.Add(new SpriteEnCapa(capa, sprite + rumbo, x, y, false, color));
					break;
				case 22:  // FUN_00467d42: cañón 0x1b8 + rumbo +0x70 delante, 0x198 + rumbo +0x72 atrás
					Barco(new[] { Destructor1 }, 0x1b8 + (torreta & 0xff), Destructor2, 0x198 + (torreta2 & 0xff));
					break;
				case 23:  // FUN_00468450: dos cañones delante (0xa02 en vez de 0x1b8 mejorado, +0x30 & 0x8000), 0x198 atrás
					Barco(new[] { Crucero1, Crucero2 }, ((banderas & 0x8000) != 0 ? 0xa02 : 0x1b8) + (torreta & 0xff), Crucero3, 0x198 + (torreta2 & 0xff));
					break;
				case 24:  // FUN_00468923: torretas 0xa8 + rumbo (+0x70 las dos de delante, +0x72 la de atrás)
					Barco(new[] { Acorazado1, Acorazado2 }, 0xa8 + (torreta & 0xff), Acorazado3, 0xa8 + (torreta2 & 0xff));
					break;
				case 41:  // FUN_00416eab: pie 0x932 + rumbo; cohetes 0x1330 + rumbo en la boca (−4, −5 + 5k, −14), de k = (recarga
				          // completa − recarga +0x54)/5 a 2 (todos con la recarga en 0 o completa); la parrilla 0x1320 + rumbo con el color 6
				{
					s.Add(new SpriteEnCapa(capa, 0x932 + rumbo, x, y, false, color));
					var falta = (ushort)(RecargaCompleta - recarga);
					var k0 = falta == RecargaCompleta ? 0 : falta / 5;
					for (var k = k0; k <= 2; k++)
					{
						var (dx, dy) = Boca(rumbo, BocaCohetesX, (sbyte)(BocaCohetesY + 5 * k), BocaCohetesZ);
						s.Add(new SpriteEnCapa(capa, 0x1330 + rumbo, x + dx, y + dy, false, color));
					}
					s.Add(new SpriteEnCapa(capa, 0x1320 + rumbo, x, y, false, 6));
					break;
				}
				case 5:   // FUN_0047360e: cuerpo y torreta base + 0x10 + rumbo +0x70 en la boca (−6, 0, −1)
				{
					s.Add(new SpriteEnCapa(capa, sprite + rumbo, x, y, false, color));
					var (dx, dy) = Boca(rumbo, -6, 0, -1);
					s.Add(new SpriteEnCapa(capa, sprite + 0x10 + (torreta & 0xff), x + dx, y + dy, false, color));
					break;
				}
				case 14:  // FUN_0047138c: cuerpo y, con el misil listo (+0x32 & 8), el misil 0x12b0 + (0x12e0 − base) + rumbo en (−7 + c, 0, −12 + c)
				{
					s.Add(new SpriteEnCapa(capa, sprite + rumbo, x, y, false, color));
					if ((banderas >> 16 & 8) != 0)
					{
						var d = (short)(0x12e0 - sprite);
						var c = (sbyte)(d / 8 + 4);
						var (dx, dy) = Boca(rumbo, (sbyte)(-7 + c), 0, (sbyte)(-12 + c));
						s.Add(new SpriteEnCapa(capa, 0x12b0 + d + rumbo, x + dx, y + dy, false, color));
					}
					break;
				}
				case >= 15 and <= 18:   // FUN_00472bff: cuerpo y su carga + rumbo en (0, 3, −3)
				{
					s.Add(new SpriteEnCapa(capa, sprite + rumbo, x, y, false, color));
					if (Carga(tipo) != 0)
					{
						var (dx, dy) = Boca(rumbo, 0, 3, -3);
						s.Add(new SpriteEnCapa(capa, Carga(tipo) + rumbo, x + dx, y + dy, false, color));
					}
					break;
				}
				case 42:  // FUN_00416c96: pie giratorio 2418 + rumbo y el cañón
					s.Add(new SpriteEnCapa(capa, PieRotonda + rumbo, x, y, false, color));
					s.Add(new SpriteEnCapa(capa, sprite + rumbo, x, y, false, color));
					break;
				case 43:  // FUN_00416cf2: pie, la rampa con el color 6 y, cargada (+0x32 & 8), el carro 4240 + rumbo en (−20, 0, −5)
				{
					s.Add(new SpriteEnCapa(capa, PieRotonda + rumbo, x, y, false, color));
					s.Add(new SpriteEnCapa(capa, sprite + rumbo, x, y, false, 6));
					if ((banderas >> 16 & 8) != 0)
					{
						var (dx, dy) = Boca(rumbo, -20, 0, -5);
						s.Add(new SpriteEnCapa(capa, CarroRampa + rumbo, x + dx, y + dy, false, color));
					}
					break;
				}
				default:  // FUN_0042ca27 / FUN_0041838a, con torreta FUN_00471049
					s.Add(new SpriteEnCapa(capa, sprite + rumbo, x, y, false, color));
					if (ConTorreta(tipo))
						s.Add(new SpriteEnCapa(capa, sprite + 0x10 + ((banderas & 0x8000) != 0 ? 0x10 : 0) + (torreta & 15), x, y, false, color));
					break;
			}
		}

		/// <summary>Vslot 0x14 (FUN_004185c7) y 0x18 (FUN_0042ca27 → FUN_0041838a, y FUN_00471049 con torreta), en el orden en que entran a
		/// las listas: la unidad en su capa (+9) con el casco base + rumbo y, con torreta, base + 0x10 + rumbo de torreta (+0x10 más si
		/// está mejorada, +0x30 &amp; 0x8000), los dos con su color; con la opción DAT_004d4b5e y +0x31 &amp; 8 el sprite 2378 (contaminado)
		/// en (x − 10, y − 10), color 6, en la capa siguiente; y con grupo de control (+0x50 ≠ −1) la etiqueta " N" en la fuente 1 con el
		/// tono 10 de su rampa, centrada en (x, y + 12), capa 5 (objeto de texto FUN_00468fb8 en y + 0xf, que se dibuja 3 px arriba).
		/// Seleccionada (+0x30 &amp; 1) la cuelga más abajo, debajo del indicador (Seleccion: <paramref name="seleccion"/> 1 = secundario,
		/// + 3; 2 = principal, + 12). <paramref name="partes"/>: su lista +0x44 desde la cabeza. (x, y) = su posición en px (+0x10/+0x12).
		/// <paramref name="enVista"/>(cuadro, x, y) = FUN_0046f992 con el punto proyectado (nulo = todo se ve): la sombra (FUN_0046fd26) y el
		/// cuerpo (FUN_0046fb19 con su cuadro +0x14 = <paramref name="sprite"/>) entran solo si tocan la vista y, sin el cuerpo, la unidad no
		/// deja nada más; cada parte (FUN_004462e2) y el aviso de contaminado (FUN_0046fbad) igual; la etiqueta del grupo no se recorta.
		/// <paramref name="nombre"/>: el nombre propio con +0x31 &amp; 0x20 (nulo sin él), que la etiqueta antepone.</summary>
		// medido igual al exe (docs/diferenciales.tsv): FUN_00469097 (los textos encolados: x, y, cadena, color)
		public static (List<SpriteEnCapa> Sprites, List<TextoEnCapa> Textos) Piezas(int tipo, int capa, int x, int y, int sprite, int rumbo,
			int torreta, int color, uint banderas, int grupo, bool opcionContaminado, int torreta2 = 0, int recarga = 0, int b6e = 0,
			int altura = 0, int seleccion = 0, IReadOnlyList<ParteVista> partes = null, System.Func<int, int, int, bool> enVista = null,
			int rumboMeta = 0, string nombre = null)
		{
			bool Se(int f, int px, int py) => enVista?.Invoke(f, px, py) ?? true;
			var sprites = new List<SpriteEnCapa>();
			var textos = new List<TextoEnCapa>();
			// vslot 0x14 del Transport y del Hovercraft (FUN_00466ac3): con la rampa abierta (+0x33 & 0x40) su vslot 0x49c (FUN_00466db8)
			// encola antes la RAMPA, cuadro +0x70 + (base + rumbo + 1), en la capa 2 con su color (FUN_0046fc77). Con la meta +0x4c fuera de
			// 0/4/8/12 el exe toma la dirección del objeto como cuadro: NOTA DEL REMAKE, sin rampa (la rampa solo se abre alineada).
			if (tipo is 25 or 28 && (banderas >> 24 & 0x40) != 0 && (byte)rumboMeta is 0 or 4 or 8 or 12)
			{
				var f = (ushort)((byte)torreta + (ushort)((byte)rumbo + (short)sprite) + 1);
				if (Se(f, x, y))
					sprites.Add(new SpriteEnCapa(2, f, x, y, false, color));
			}
			if (tipo >= 45)   // vslot 0x14 de los aviones en vuelo (FUN_0040590a): su SOMBRA, cuadro del cuerpo, en la capa 4, (alt/3 + 2) a la
			{                 // derecha y alt + alt/3 + 2 abajo (alt = altura +0x73 con signo)
				var a = (sbyte)altura;
				var d = a / 3 + 2;
				if (Se(sprite + (rumbo & 15), x + d, y + a + d))
					sprites.Add(new SpriteEnCapa(4, sprite + (rumbo & 15), x + d, y + a + d, true, color));
			}
			if (!Se(sprite, x, y))
				return (sprites, textos);
			Cuerpo(sprites, tipo, capa, x, y, sprite, rumbo, torreta, color, banderas, torreta2, recarga, b6e);
			// las partes +0x44 (FUN_004462e2 → FUN_0046fa6a): tras el cuerpo, cada una en su capa en (x + X, y + Y) (escala 1 en plano) con
			// su color, desde la cabeza de la lista
			if (partes != null)
				foreach (var p in partes)
					if (Se(p.Frame, (short)(x + p.X), (short)(y + p.Y)))
						sprites.Add(new SpriteEnCapa(p.Capa, p.Frame, (short)(x + p.X), (short)(y + p.Y), false, p.Color));
			if (opcionContaminado && (banderas >> 8 & 8) != 0 && Se(VistaEdificio.Contaminado, x - 10, y - 10))
				sprites.Add(new SpriteEnCapa(capa + 1, VistaEdificio.Contaminado, x - 10, y - 10, false, 6));
			if (Etiqueta(x, y, grupo, nombre, seleccion, color) is { } etiqueta)
				textos.Add(etiqueta);
			return (sprites, textos);
		}

		/// <summary>La etiqueta de FUN_004185c7 bajo la unidad: con nombre propio (+0x31 &amp; 0x20, la guía de su grupo) "%s " con el nombre (vslot 0xd0 =
		/// ~FUN_00454afb) y con grupo de control (≠ −1) "%s %i" sobre eso; nula sin ninguno de los dos.</summary>
		public static TextoEnCapa? Etiqueta(int x, int y, int grupo, string nombre, int seleccion, int color)
		{
			var etiqueta = nombre != null ? $"{nombre} " : "";
			if (grupo != -1)
				etiqueta = $"{etiqueta} {grupo}";
			return etiqueta.Length == 0 ? null : new TextoEnCapa(5, etiqueta, x, y + (seleccion == 2 ? 0x18 : seleccion == 1 ? 0xf : 0xc), 1, color, 10);
		}

		/// <summary>Las clases cuya vslot 0x18 pasa por FUN_0042ca27 (la ruta de la seleccionada): las comunes (FUN_0042ca27), con torreta
		/// (FUN_00471049), los barcos 22–24 y el Toxic 14; y por FUN_0041838a (la línea al blanco): esas más las defensas 39/40.</summary>
		public static bool ConRuta(int tipo) => tipo is (>= 0 and <= 4) or (>= 6 and <= 14) or (>= 19 and <= 28) or 44;

		public static bool ConLinea(int tipo) => ConRuta(tipo) || tipo is 39 or 40;

		/// <summary>Lo que la vslot 0x18 de la unidad SELECCIONADA (+0x30 &amp; 1) agrega a su dibujo: la línea roja (DAT_004d3fc8, color −2)
		/// de su punto en pantalla (<paramref name="x"/>, <paramref name="y"/>) al de su blanco (enlace 0, vslot 0x1f4; +0x10/+0x12 proyectado)
		/// si |dx| &lt; DAT_004c983c y |dy| &lt; DAT_004c9830 (FUN_0041838a), y su ruta +0x6c desde su celda +0x34 con el tono 10 de su color
		/// (FUN_0042ca27 → FUN_0045adb5). <paramref name="nodos"/>: las celdas de la ruta +0x6c (vacía = sin ruta).</summary>
		public static List<Primitiva> LineaYRuta(int tipo, bool seleccionada, int x, int y, (int X, int Y)? blanco, int celda,
			IReadOnlyList<int> nodos, int color, int anchoMundo, int altoMundo, System.Func<int, int, (int X, int Y)> proyectar = null)
		{
			var salida = new List<Primitiva>();
			if (!seleccionada)
				return salida;
			if (ConLinea(tipo) && blanco is { } b)
			{
				var p = proyectar?.Invoke(b.X, b.Y) ?? b;
				int bx = (short)p.X, by = (short)p.Y;
				if (System.Math.Abs((short)x - bx) < anchoMundo * 12 && System.Math.Abs((short)y - by) < altoMundo * 12)
					salida.Add(new Primitiva(Trazo.Linea, (short)x, (short)y, bx, by, -2, 0));
			}
			if (ConRuta(tipo) && nodos.Count > 0)
				salida.AddRange(DrawPath.Ruta(new[] { celda }.Concat(nodos).ToList(), color, anchoMundo, altoMundo, proyectar));
			return salida;
		}

		/// <summary>Rótulo del portaaviones (26), en blanco (DAT_004d3988) con la fuente 6 y alineación 9 en la capa 5.</summary>
		public const int RotuloFuente = 6, RotuloAlineacion = 9, RotuloCapa = 5;

		/// <summary>FUN_004669bb (vslot 0x14 del portaaviones, tras FUN_004185c7): si es del jugador local (+0x1c = DAT_004c835c) y no trae
		/// +0x30 &amp; 0x40, el número de aviones a bordo (vslot 0x2b0, "%i" de un byte) en (x + 12, y − 12); si no, nada.</summary>
		public static (string Texto, int X, int Y)? RotuloPortaaviones(int x, int y, int dueno, int jugadorLocal, uint banderas, int aBordo) =>
			(byte)dueno == (byte)jugadorLocal && (banderas & 0x40) == 0 ? ($"{(byte)aBordo}", (short)(x + 12), (short)(y - 12)) : null;
	}
}
