using System.Collections.Generic;
using OpenArsenal.Motor.Efectos;

namespace OpenArsenal.Motor.Unidades
{
	// Edificio del mapa: tipo (0–12, tabla 0x4b7cd4; 13 campamento, 14 grupo) y celda de su esquina (+0x34/+0x35).
	public sealed class Edificio
	{
		public readonly int Tipo;
		public int X, Y;
		public uint Id;                                   // +0x2c
		public int Dueno, DuenoOriginal;                  // +0x1c, +0x1d
		public int Variante;                              // +0x4c: costera (astillero, refinería) o nación (HQ)
		public byte[] Cupo;                               // grupo de la IA (14): +0x50, 10 × (clase, ?, ?, miembros actuales)
		public int Encargo = 0xff, Cantidad = 1;          // +0x48 tipo de unidad del encargo (0xff = ninguno), +0x49 cantidad
		public int Vida;                                  // +0x26
		public ushort Palabra20, Palabra22;               // +0x20, +0x22
		public readonly List<Efecto> Partes = new();      // +0x44: partes animadas
		public readonly Trabajos Trabajos = new();        // +0x38 pila, +0x3c variables, +0x40 enlaces
		public Quieto Objeto;                             // su ocupante en la rejilla (lleva las banderas +0x30)
		public ushort[] Puntos = new ushort[7];           // grupo de la IA (tipo 14): +0x78…+0x84, celdas y << 8 | x
		public readonly List<ushort> Ruta = new();        // grupo de la IA: +0x88, la ruta (celdas en orden)
		public short Fuerza86;                            // grupo de la IA: +0x86, la fuerza reunida
		/// <summary>Llegó a una función de la producción sin portar (la unidad producida o reparada): el Motor ya no lo corre.</summary>
		public int Frontera { get => frontera; set { if (value != 0 && value != frontera) Infra.Contadores.Sube("Edificio.Frontera"); frontera = value; } }
		int frontera;
		uint banderas;

		/// <summary>+0x30 (las del ocupante si lo tiene).</summary>
		public uint Banderas
		{
			get => Objeto != null ? (uint)Objeto.BanderasObjeto : banderas;
			set
			{
				if (Objeto != null)
					Objeto.BanderasObjeto = (int)value;
				else
					banderas = value;
			}
		}

		/// <summary>+0x33 (el byte alto de <see cref="Banderas"/>).</summary>
		public int Banderas33
		{
			get => (int)(Banderas >> 24);
			set => Banderas = Banderas & 0xffffff | (uint)(byte)value << 24;
		}

		public Edificio(int tipo, int x, int y)
		{
			Tipo = tipo;
			X = x;
			Y = y;
		}

		public int Huella => Tipo < Datos.Edificios.Huella.Length ? Datos.Edificios.Huella[Tipo] : 0;   // los grupos de la IA (13, 14) miden 0 (vslot 0xa4)

		/// <summary>vslot 0x2a8 = FUN_0040a23e: |= bits en la capa de zonas en cada celda de su huella (lado × lado desde su esquina). Solo
		/// la llama el generador de mapas (0x4000 y 0x2000).</summary>
		public void MarcarZonas(Mundo mundo, int bits)
		{
			for (var dy = 0; dy < Huella; dy++)
				for (var dx = 0; dx < Huella; dx++)
					mundo.Zonas.Poner(X + dx, Y + dy, bits);
		}
		/// <summary>vslot 0x330 del astillero = FUN_00436604: la celda de enfrente de su grada, x | y &lt;&lt; 8, según la variante (0: +3,−1 · 1: −1,+3 ·
		/// 2: +0,+4 · 3: +4,+0; el eje que no se mueve no se envuelve). Con otra variante el exe deja basura (la mitad alta del puntero), no portada.</summary>
		public int CeldaDeFrente(Mundo mundo)
		{
			var (dx, dy) = Variante switch { 0 => (3, -1), 1 => (-1, 3), 2 => (0, 4), _ => (4, 0) };
			var x = dx == 0 ? X : mundo.Envolver(X + dx, 0).X;
			var y = dy == 0 ? Y : mundo.Envolver(0, Y + dy).Y;
			return x | y << 8;
		}

		/// <summary>vslot 0x338 del astillero = FUN_00436694: ¿todas las celdas del bloque junto a la grada las pasa el bulldozer (DAT_004c8c40 sobre el
		/// byte bajo del tile)? Con la huella h el bloque es, por variante, filas × columnas: 0: [1, h+1) × [−1, h+1) · 1: [−1, h+1) × [1, h+1) ·
		/// 2: [−1, h−1) × [−1, h+1) · 3: [−1, h+1) × [−1, h−1). Una variante fuera de 0–3 da falso.</summary>
		public bool AlrededoresLibres(Mundo mundo)
		{
			int f0, f1, c0, c1;
			switch (Variante)
			{
				case 0: f0 = 1; f1 = Huella + 1; c0 = -1; c1 = Huella + 1; break;
				case 1: f0 = -1; f1 = Huella + 1; c0 = 1; c1 = Huella + 1; break;
				case 2: f0 = -1; f1 = Huella - 1; c0 = -1; c1 = Huella + 1; break;
				case 3: f0 = -1; f1 = Huella + 1; c0 = -1; c1 = Huella - 1; break;
				default: return false;
			}

			for (var f = f0; f < f1; f++)
				for (var c = c0; c < c1; c++)
					if (!mundo.PasableTile(0, mundo.Celda(X + c, Y + f) & 0xff))
						return false;
			return true;
		}

		/// <summary>vslot 0x8: el nombre de su clase en el exe (Datos.Clases, p. ej. la mina FUN_0040c879 = "MineObj").</summary>
		public string Clase => Datos.Clases.Edificio[Tipo];

		int En(Mundo mundo, int dx, int dy)
		{
			var (x, y) = mundo.Envolver(X + dx, Y + dy);
			return x | y << 8;
		}

		/// <summary>Celda de entrada (vslot 0xb4), x | y &lt;&lt; 8: FUN_0040a30c = esquina + huella − 1 en cada eje; astillero FUN_0040d0a8
		/// (variantes 0–1: +3,+3 · 2–3: la esquina); aeródromo FUN_0040d92d (+3,+2); refinería FUN_0040c652 (0: +1,+2 · 1: +2,+1 ·
		/// 2: +1,+0 · 3: +0,+1).</summary>
		public int Entrada(Mundo mundo) => (Tipo, Variante) switch
		{
			(3, < 2) => En(mundo, 3, 3),
			(3, _) => En(mundo, 0, 0),
			(4, _) => En(mundo, 3, 2),
			(5, 0) => En(mundo, 1, 2),
			(5, 1) => En(mundo, 2, 1),
			(5, 2) => En(mundo, 1, 0),
			(5, _) => En(mundo, 0, 1),
			_ => En(mundo, Huella - 1, Huella - 1),
		};

		/// <summary>Punto de agua (vslot 0xb8): FUN_0040c3fe = la esquina; plataforma FUN_0040deb2 (+2,+2); astillero FUN_0040d0f7
		/// (0: +0,−1 · 1: −1,+0 · 2: +3,+4 · 3: +4,+3); refinería FUN_0040c6f9 (0: +1,−1 · 1: −1,+1 · 2: +1,+3 · 3: +3,+1).</summary>
		public int PuntoAgua(Mundo mundo) => (Tipo, Variante) switch
		{
			(11, _) => En(mundo, 2, 2),
			(3, 0) => En(mundo, 0, -1), (3, 1) => En(mundo, -1, 0), (3, 2) => En(mundo, 3, 4), (3, _) => En(mundo, 4, 3),
			(5, 0) => En(mundo, 1, -1), (5, 1) => En(mundo, -1, 1), (5, 2) => En(mundo, 1, 3), (5, _) => En(mundo, 3, 1),
			_ => En(mundo, 0, 0),
		};

		/// <summary>Centro (vslot 0xbc = FUN_0040a36a): esquina + huella / 2 en cada eje.</summary>
		public int Centro(Mundo mundo) => En(mundo, Huella >> 1, Huella >> 1);

		/// <summary>Celda donde nace la unidad producida (vslot 0xc0): FUN_0040a3cc = esquina + (huella − 1)/2 en cada eje; astillero
		/// FUN_0040d03a (0 y 3: +2,+1; 1 y 2: +1,+2); aeródromo FUN_0040d8f6 (+2,+1); HQ FUN_00461493 (+3,+3).</summary>
		public int Salida(Mundo mundo) => Tipo switch
		{
			3 => Variante is 0 or 3 ? En(mundo, 2, 1) : En(mundo, 1, 2),
			4 => En(mundo, 2, 1),
			10 => En(mundo, 3, 3),
			_ => En(mundo, (Huella - 1) / 2, (Huella - 1) / 2),
		};

		/// <summary>Celda hacia la que sale la unidad (vslot 0xc4): la entrada (FUN_0040c450 → 0xb4) o, en astillero, refinería y
		/// plataforma (FUN_0040c6dc → 0xb8), el punto de agua.</summary>
		public int PuntoSalida(Mundo mundo) => Tipo is 3 or 5 or 11 ? PuntoAgua(mundo) : Entrada(mundo);

		/// <summary>Rumbo de la unidad que nace y sale (vslot 0x274): 10 (FUN_00419ef8); el astillero FUN_0040d09c: 10 con variante &gt; 1, si no 2.</summary>
		public int RumboSalida => Tipo == 3 && Variante <= 1 ? 2 : 10;

		/// <summary>Efecto de la demolición (vslot 0x27c): el byte +0 de la tabla de edificios (FUN_0040a044); astillero y refinería
		/// (FUN_0040c7ae) y HQ (FUN_004616b9, la nación) + 2·variante.</summary>
		public static int IdDemolicion(int tipo, int variante) =>
			(byte)(Datos.Edificios.Demolicion[tipo] + (tipo is 3 or 5 or 10 ? 2 * variante : 0));

		/// <summary>Lo que el golpe a un edificio necesita de la partida.</summary>
		public sealed class EfectosGolpe
		{
			public Mundo Mundo;
			public System.Func<Edificio, IAtacante, bool> Guerra = (_, _) => false;   // vslot 0xe0
			public System.Action<Edificio> Morir = _ => { };                          // vslot 0x244(1)
			public System.Action<Edificio, IAtacante> Puntuacion = (_, _) => { };      // FUN_004628d2(atacante, 6, tipo, …)
			public System.Action<Edificio, object> PuntuacionFuego = (_, _) => { };    // FUN_004628d2(dueño del enlace 0x19, 6, tipo, …): el fuego lo destruye
			public System.Action<int, IAtacante> Avistar = (_, _) => { };              // FUN_00422fa2(dueño, atacante)
			public System.Action<Edificio> Aviso = _ => { };                       // FUN_00442f90(0xf4, dueño, 0x28, celda): "bajo ataque"
			public System.Action<int, int> Fuego = (_, _) => { };                  // FUN_0046b1ca(id, …, 0x1c) con el estéreo del lugar: (id, celda del centro)
		}

		/// <summary>GOLPE recibido (vslot 0x178 = FUN_0040bff2) con el daño del arma y el atacante (o null). Con vida, de los tipos 0–12 (0x60) y
		/// fuera del editor: daño = (100 − blindaje del tipo) · daño / 100. Si no lo destruye, resta y, bajo la mitad de su vida máxima (0x16c(2)),
		/// se incendia (0x188); si lo destruye, el atacante puntúa, la vida queda en 0 y se destruye (0x244). Con atacante: la mina y la
		/// plataforma (0x58) solo lo anotan como agresor (0x174 = FUN_00454dda); los demás, si están en guerra, le dan XP ofensiva = factor del
		/// tipo (0x110) · daño / 100 (0x374), lo anotan, lo registran en los avistamientos del campamento del dueño (FUN_00422fa2) y dan el
		/// aviso 0xf4.</summary>
		public void Golpe(int danio, IAtacante atacante, EfectosGolpe e)
		{
			if (Vida == 0 || Tipo > 12)
				return;
			var ef = (100 - Datos.Edificios.Blindaje[Tipo]) * (danio & 0xffff) / 100;
			if (ef < (ushort)Vida)
			{
				Vida = (ushort)(Vida - ef);
				if (Vida < Datos.Edificios.VidaMax[Tipo] / 2)
					Incendiar(atacante);
			}
			else
			{
				if (atacante != null)
					e.Puntuacion(this, atacante);
				Vida = 0;
				e.Morir(this);
			}

			if (atacante == null)
				return;
			if (Tipo is 11 or 12)
			{
				AnotarAgresor(atacante, e.Mundo);
				return;
			}

			if (!e.Guerra(this, atacante))
				return;
			atacante.Xp.Mejorada = (atacante.Banderas30 & 0x8000) != 0;   // 0x374 lee +0x30 & 0x8000 del atacante
			atacante.Xp.SumarOf(Datos.Edificios.FactorXp[Tipo] * ef / 100);
			AnotarAgresor(atacante, e.Mundo);
			e.Avistar(Dueno, atacante);
			e.Aviso(this);
		}

		/// <summary>vslot 0x324 = FUN_0040bf01 (el recuento la llama con +0x32 &amp; 0x180, fuego chico o grande): con vida, el fuego quita 4 (8 con
		/// el grande); si no lo destruye, bajo la cuarta parte de la vida máxima (0x16c(4)) vuelve a incendiarlo (0x188) con el atacante del
		/// enlace 0x19; si lo destruye, ese atacante puntúa, la vida queda en 0 y se destruye (0x244(1)). Antes, suena el fuego (0x3c; el 0x3b con el grande).</summary>
		public void Arder(EfectosGolpe e)
		{
			if (Vida == 0)
				return;
			var centro = Centro(e.Mundo);
			e.Fuego(0x3c, centro);   // el crepitar (0x3c) y, con el fuego grande, el 0x3b, en su centro (0xbc)
			if ((Banderas & 0x1000000) != 0)
				e.Fuego(0x3b, centro);
			var n = (Banderas & 0x1000000) != 0 ? 8 : 4;
			var atacante = Trabajos.Enlace<object>(0x19) as Unidad;
			if (n < (ushort)Vida)
			{
				Vida = (ushort)(Vida - n);
				if (Tipo <= 12 && Vida < Datos.Edificios.VidaMax[Tipo] / 4)
					Incendiar(atacante);
			}
			else
			{
				if (Trabajos.Enlace<object>(0x19) is { } quien)
					e.PuntuacionFuego(this, quien);
				Vida = 0;
				e.Morir(this);
			}
		}

		// vslot 0x188 = FUN_0040bdb9 (fuera del editor): el atacante queda en el enlace 0x19; el primer incendio pone el fuego chico (0x314) y
		// +0x30 |= 0x800000; el segundo, ya bajo la cuarta parte de la vida (0x16c(4)), el grande (0x318) y +0x30 |= 0x1000000.
		/// <summary>La vslot 0x188(0) de las teclas del editor (Ctrl+F): incendia el edificio sin atacante.</summary>
		public void IncendiarDelEditor() => Incendiar(null);

		/// <summary>vslot 0x188 con el atacante del proyectil: el daño de área del arma 0x13 (FUN_0044520a) la llama sobre lo que no es unidad antes de golpear.</summary>
		public void IncendiarPorArma(IAtacante atacante) => Incendiar(atacante);

		void Incendiar(IAtacante atacante)
		{
			Trabajos.Enlazar(0x19, atacante);
			if ((Banderas & 0x1000000) != 0)
				return;
			if ((Banderas & 0x800000) == 0)
			{
				Llamar(0x314);
				Banderas |= 0x800000;
			}
			else if (Vida < Datos.Edificios.VidaMax[Tipo] / 4)
			{
				Llamar(0x318);
				Banderas |= 0x1000000;
			}
		}

		// vslot 0x174 = FUN_00454dda desde un edificio: la distancia se mide desde su esquina (+0x34)
		void AnotarAgresor(IAtacante a, Mundo mundo)
		{
			var rol = Unidad.RolAgresor(a.Tipo);
			if (Trabajos.Enlace<object>(rol) is IAtacante actual && mundo != null)
			{
				int ca = actual.CeldaAtacante, cn = a.CeldaAtacante;
				if ((byte)mundo.Distancia(X, Y, ca & 0xff, ca >> 8) <= (byte)mundo.Distancia(X, Y, cn & 0xff, cn >> 8))
					return;
			}

			Trabajos.Enlazar(rol, a);
		}

		/// <summary>Crea las partes animadas al cargarse o quedar construido (vslot 0x298): primero FUN_0040a059, que con +0x32 &amp; 0x80
		/// pone el fuego chico (vslot 0x314) y con +0x33 &amp; 1 el grande (0x318); luego las partes propias del tipo. Cada parte entra al
		/// frente de <see cref="Partes"/>.</summary>
		public void CrearPartes()
		{
			if ((Banderas >> 16 & 0x80) != 0)
				Llamar(0x314);
			if ((Banderas >> 24 & 1) != 0)
				Llamar(0x318);
			Llamar(0x298);
		}

		void Llamar(int vslot)
		{
			foreach (var l in Datos.PartesEdificio.Llamadas)
				if (l.Tipo == Tipo && l.Vslot == vslot && l.Variante == (byte)Variante)
					Ayudante(l.Ayudante, l.A, l.B, l.C, l.D, l.E, l.F);
		}

		// los ayudantes de efecto de los edificios (FUN_00446558 con la lista +0x44; banderas 8 = posición relativa al edificio, sin envolver)
		void Ayudante(int vslot, int a, int b, int c, int d, int e, int f)
		{
			switch (vslot)
			{
				case 0x28c:   // FUN_00409fa4(tipo, capa)
					Crear(a, 0, 0, 0, b, Efecto.Relativo, Dueno);
					break;
				case 0x290:   // FUN_00409fed(tipo, x, y): desde la esquina de la huella, capa 4, dueño 0
					Crear(a, 0, b - 12 * Huella, c - 12 * Huella, 4, Efecto.Relativo | Efecto.Siempre, 0);
					break;
				case 0x294:   // FUN_00409fc6(tipo, x, y, capa)
					Crear(a, 0, b, c, d, Efecto.Relativo | Efecto.Siempre, Dueno);
					break;
				case 0x220:   // FUN_00455c07(tipo, veces, x, y, capa, banderas)
					Crear(a, b, c, d, e, f | Efecto.Relativo, Dueno);
					break;
			}
		}

		void Crear(int tipo, int veces, int x, int y, int capa, int banderas, int dueno) =>
			Efecto.Crear(Partes, (byte)tipo, (sbyte)veces, (short)x, (short)y, (byte)capa, (byte)banderas, (byte)dueno, 0, 0);
	}
}
