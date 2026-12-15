using System.Collections.Generic;
using System.IO;
using System.Text;

namespace OpenArsenal.Motor.Archivos
{
	// ESCENARIO .agf ("ARSENAL 2.0"/"2.7") o PARTIDA .gam ("ARSENAL2.x"), en el orden del cargador FUN_00433008 (formato en
	// docs/formatos.md §Mapas; referencia en Python: herramientas/escenario-jugadores.py).
	public sealed class Escenario
	{
		public int Ancho, Alto;
		public int Clima;                       // byte 25: 0 irland · 1 winter · 2 sahara
		// REJILLA (DAT_004ca1c0, FUN_00430fef la lee cruda): u16 por celda, fila-mayor, desde el byte 149 = tile (& 0x1ff) | banderas
		// (0x100 bit alto del tile · 0x400 erodible · 0x800 construible · 0xf000 sin explorar); fuente única también en herramientas/rejilla.py
		public ushort[] Celda;
		public ulong[] Investigable = new ulong[8], Investigado = new ulong[8];   // FUN_00461106, bit i = investigación i
		public readonly List<Jugador> Jugadores = new();
		public byte[][] Efectos;                // FUN_004463c5: 22 B c/u (sin descifrar)
		public readonly List<Edificio> Edificios = new();
		public readonly List<Unidad> Unidades = new();
		public uint[] IdsObjeto;                // FUN_00459297: id de objeto por celda (0 = vacía, 0xffffffff = fuera)
		public byte[][] Misiles;                // FUN_00445a89: 51 B c/u
		public readonly List<Arbol> Arboles = new();
		public byte[] Diplomacia;               // FUN_004119c1: matriz 8×8, bit 0 = aliado
		public int FirmaFinal;                  // bytes que el cargador no lee: el estado del azar que guarda el escritor (FUN_00471bfe, 4 + 4 + 0xdc)
		public byte[] Firma, Textos;            // bytes 0–11 (versión) y los 4 × char[30] de la cabecera (FUN_00432d41), crudos
		public uint PunteroRejilla;             // primer u32 de la cabecera: el exe escribe DAT_004ca110 tal cual
		public byte[] Bytes24;                  // los 5 u8 de la cabecera (el segundo = clima)
		public byte[] Azar;                     // los FirmaFinal bytes del final
		public int JugadorLocal;                // DAT_004c835c
		public uint SiguienteId;                // DAT_004c281c: id del próximo objeto creado (FUN_0045471e)

		// medido igual al exe (docs/diferenciales.tsv): FUN_0040236a (AdfObj: u32 en dos lecturas de 2 bytes); FUN_004023b0 (AdfObj: u16 en dos lecturas de 1 byte); FUN_004023f8 (AdfObj: celda de 3 bytes); FUN_004038a5 (avión posado: +0x70…+0x72); FUN_0040e7bd (edificio: +0x48, +0x49); FUN_00423158 (miembros de campamento y grupo)
		public static Escenario Leer(string ruta) => Leer(File.ReadAllBytes(ruta));

		public static bool EsArchivo(byte[] d)
		{
			var c = Encoding.ASCII.GetString(d, 0, 12);
			return c.StartsWith("ARSENAL 2.0\0") || c.StartsWith("ARSENAL 2.7\0") || c.StartsWith("ARSENAL2.");
		}

		/// <summary>Ya pasó por <see cref="Normalizar"/> (una segunda vez volvería a sortear nombres y a pisar el estado del azar).</summary>
		public bool Normalizado { get; private set; }

		/// <summary>Lo que el exe deja distinto de lo leído tal cual al cargar (FUN_00433008) y volver a guardar (FUN_00432e95): la firma de la
		/// versión actual «ARSENAL2.D»; el autor original cifrado pasa a ser el
		/// del estudio (FUN_00432dd6 dentro de FUN_00432d41); de cada jugador (FUN_00410ba1) presente y CPU quedan en 0/1 y el umbral de
		/// reparación (+0x3f) es el de su comandante 0x28…0x39 (tabla 0x4c32a0 + 0x2e); y solo quedan los efectos persistentes
		/// (FUN_004463c5). La corre la
		/// <see cref="Partida"/> al cargar.</summary>
		/// <param name="nombres">las bases de nombres (*.nam): con ellas, la base de cada jugador pasa a ser la de su nacionalidad
		/// (FUN_00443250 en FUN_00410ba1) y cada unidad de un jugador (dueño &lt; 8) con su nombre fuera de la lista de su base pide uno nuevo
		/// (vslot 0x23c = FUN_00459091 → 0xcc = FUN_00454ace → FUN_0044331a) con <paramref name="azar"/>, en el orden del archivo; las de vslot 0x40
		/// verdadera (las defensas 39–43) quedan con el nombre 0 sin sortear.</param>
		/// <param name="azar">el azar del exe al cargar: el cargador no lee el estado del archivo, y el escritor (FUN_00471bfe) guarda el
		/// vivo, así que con él los bytes finales pasan a ser su estado tras los sorteos de la carga.</param>
		public Escenario Normalizar(OpenArsenal.Logica.Unidades.Nombres nombres = null, OpenArsenal.Logica.AzarExe azar = null)
		{
			if (Normalizado)
				return this;
			Normalizado = true;
			Firma = System.Text.Encoding.ASCII.GetBytes("ARSENAL2.D\0\0");   // lo que escribe FUN_00432e95 (12 B desde s_ARSENAL2_D)
			OpenArsenal.Motor.Infra.EntradaPartida.Texto4(Textos);
			foreach (var j in Jugadores)
			{
				j.Presente = (byte)(j.Presente != 0 ? 1 : 0);
				j.Cpu = (byte)(j.Cpu != 0 ? 1 : 0);
				var k = j.Comandante - 0x28;
				if (k >= 0 && k < 0x12)
					j.B3c[3] = OpenArsenal.Motor.Infra.DatosInfra.Comandantes[k * 0x2f + 0x2e];
			}
			if (nombres != null)
				foreach (var j in Jugadores)
					j.BaseNombres = (byte)nombres.Indice(j.Nacionalidad);
			Efectos = System.Array.FindAll(Efectos, b => OpenArsenal.Motor.Efectos.Efecto.Persistente(b[16], b[18]));
			foreach (var o in System.Linq.Enumerable.Concat<Objeto>(Edificios, Unidades))
			{
				// la raíz la reescribe el exe con su código de clase (FUN_00454297: vslot 4 − DAT_004c2810); el del archivo es el de su versión
				var codigo = o is Edificio ed ? Datos.Clases.CodigoEdificio[ed.Tipo] : Datos.Clases.CodigoUnidad[((Unidad)o).Tipo];
				o.Raiz[0] = (byte)codigo;
				o.Raiz[1] = (byte)(codigo >> 8);
				// las clases con torreta (FUN_0047101e, también el super tanque FUN_004711ff) leen +0x70/+0x71 pasando el byte por valor
				// a la vslot 0x6c del lector (0x47102c: mov cl,[edi+0x70]; push ecx): los consume sin guardarlos y quedan en 0
				if (o is Unidad u2 && Unidad.TieneTorreta(u2.Tipo) && u2.Propio.Length >= 2)
				{
					u2.Propio[0] = 0;
					u2.Propio[1] = 0;
				}
				if (o is Edificio e2 && e2.Tipo < 13)
				{
					// la vslot 0x298 de los edificios (FUN_0040a059), que el cargador corre tras leer cada uno: base de sprite = vslot 0x278 y +9 = 1
					o.Sprite = Datos.Clases.SpriteEdificio[e2.Tipo][(e2.Extra ?? 0) & 0xf];
					o.Raiz[3] = 1;
				}
			}
			// efectos (FUN_004463c5), misiles (FUN_00445a89) y plantas (FUN_00472b4a) llevan el código de su clase en la raíz; la planta recalcula su base de sprite
			// con su especie y etapa (FUN_004723c3: mínimo de la fila especie · 4 + etapa de la tabla 0x4c4ec8)
			foreach (var ef in Efectos)
			{
				ef[0] = (byte)Datos.Clases.CodigoEfecto;
				ef[1] = (byte)(Datos.Clases.CodigoEfecto >> 8);
			}
			foreach (var m in Misiles)
			{
				m[0] = (byte)Datos.Clases.CodigoMisil;
				m[1] = (byte)(Datos.Clases.CodigoMisil >> 8);
			}
			foreach (var a in Arboles)
			{
				a.Raiz[0] = (byte)Datos.Clases.CodigoPlanta;
				a.Raiz[1] = (byte)(Datos.Clases.CodigoPlanta >> 8);
				a.Sprite = OpenArsenal.Logica.Terreno.Planta.Cuadros[a.Especie * 4 + a.Etapa].Min;
			}
			if (nombres != null)
				foreach (var u in Unidades)
					if (u.Dueno < 8 && nombres.FueraDeLista(u.Dueno, Jugadores[u.Dueno].BaseNombres, u.Nombre))
						u.Nombre = OpenArsenal.Motor.Unidades.Unidad.SinNombre(u.Tipo) ? 0 : nombres.Sacar(Jugadores[u.Dueno].BaseNombres, azar);   // vslot 0x40: sin nombre, sin sortear
			if (azar != null)
			{
				var estado = azar.Estado();
				Azar = new byte[estado.Length * 4];
				System.Buffer.BlockCopy(estado, 0, Azar, 0, Azar.Length);
				FirmaFinal = Azar.Length;
			}
			return this;
		}

		public static Escenario Leer(byte[] d)
		{
			if (!EsArchivo(d))
				throw new InvalidDataException("no es un escenario ni una partida de ARSENAL 2");
			var r = new Lector(d, 16);
			var e = new Escenario { Firma = d[..12], PunteroRejilla = System.BitConverter.ToUInt32(d, 12), Ancho = (int)r.U32(), Alto = (int)r.U32(), Clima = d[25] };
			e.Bytes24 = d[24..29];
			e.Textos = d[29..149];
			var n = e.Ancho * e.Alto;
			r.Pos = 149;   // firma 12 + 3 × u32 + 5 × u8 + 4 × char[30] (FUN_0040229a + FUN_00432dd6)
			e.Celda = new ushort[n];
			for (var i = 0; i < n; i++)
				e.Celda[i] = r.U16();

			e.JugadorLocal = r.U8();     // FUN_004022df
			e.SiguienteId = r.U32();     // FUN_0040233c
			for (var j = 0; j < 8; j++)
				e.Investigable[j] = r.U64();
			for (var j = 0; j < 8; j++)
				e.Investigado[j] = r.U64();
			for (var j = 0; j < 8; j++)
				e.Jugadores.Add(Jugador.Leer(r, j));

			e.Efectos = new byte[r.U16()][];
			for (var i = 0; i < e.Efectos.Length; i++)
				e.Efectos[i] = r.Bytes(22);
			for (int i = 0, k = r.U16(); i < k; i++)
				e.Edificios.Add(Edificio.Leer(r));
			for (var lista = 0; lista < 4; lista++)   // FUN_0041b30f por lista: cuántas (u16) y cada una por su tipo (la fábrica FUN_00417936 y su 0x10)
				for (int i = 0, k = r.U16(); i < k; i++)
					e.Unidades.Add(Unidad.Leer(r, lista));

			e.IdsObjeto = new uint[n];
			for (var i = 0; i < n; i++)
				e.IdsObjeto[i] = r.U32();
			e.Misiles = new byte[r.U16()][];
			for (var i = 0; i < e.Misiles.Length; i++)
				e.Misiles[i] = r.Bytes(51);   // cada uno FUN_00445920 (raíz, posición y lo del misil)
			for (int i = 0, k = r.U16(); i < k; i++)
				e.Arboles.Add(Arbol.Leer(r));
			e.Diplomacia = r.Bytes(64);
			e.FirmaFinal = r.Largo - r.Pos;
			e.Azar = r.Bytes(e.FirmaFinal);
			return e;
		}
	}

	// registro de jugador (FUN_00410ba1)
	public sealed class Jugador
	{
		public int Indice;
		public byte Presente, Cpu, Color, Nacion, Comandante, BaseNombres;
		public string Nacionalidad, Nombre, Ciudad;
		public byte[] NacionalidadCruda, NombreCrudo, CiudadCruda;   // los char[] tal cual (tras el 0 queda lo que había en memoria)
		public uint Finanzas, Metal, Combustible, R38;
		public byte[] B3c, B48;                 // +0x3c lealtad · +0x3d cautela · +0x3e altruismo/armas especiales · +0x3f umbral de reparación
		public byte[] B40;                      // +0x40…+0x47: contacto con cada campamento (FUN_00411ab1 lo pone en 1)
		public uint Banderas;
		public byte B50;
		public ushort CiudadPos, CiudadPos2;    // y << 8 | x, 0xffff = ninguna
		public readonly List<(byte Tipo, byte Variante, ushort Pos)> Plan = new();   // FUN_004108b4: plan de construcción
		public readonly List<(ushort A, ushort B)> Lista2 = new();                   // FUN_00410933: rutas navales del escenario

		public static Jugador Leer(Lector r, int indice)
		{
			var j = new Jugador { Indice = indice, Presente = r.U8(), Cpu = r.U8(), Color = r.U8(), Nacion = r.U8(), Comandante = r.U8(), BaseNombres = r.U8() };
			j.NacionalidadCruda = r.Bytes(15);
			r.Pos -= 15;
			j.Nacionalidad = r.Cadena(15);
			j.NombreCrudo = r.Bytes(20);
			r.Pos -= 20;
			j.Nombre = r.Cadena(20);
			j.Finanzas = r.U32();
			j.Metal = r.U32();
			j.Combustible = r.U32();
			j.R38 = r.U32();
			j.B3c = r.Bytes(4);
			j.B40 = r.Bytes(8);
			j.B48 = r.Bytes(4);
			j.Banderas = r.U32();
			j.B50 = r.U8();
			j.CiudadCruda = r.Bytes(18);
			r.Pos -= 18;
			j.Ciudad = r.Cadena(18);
			j.CiudadPos = r.U16();
			j.CiudadPos2 = r.U16();
			for (int i = 0, k = r.U16(); i < k; i++)
				j.Plan.Add((r.U8(), r.U8(), r.U16()));
			for (int i = 0, k = r.U16(); i < k; i++)
				j.Lista2.Add((r.U16(), r.U16()));
			return j;
		}
	}

	// objeto base serializado (raíz FUN_00468ec6 + posición FUN_0046f902 + FUN_00458fd3)
	public class Objeto
	{
		public int Px, Py, Sprite, Dueno, DuenoOriginal, NivelOf, XpOf, Vida, Nombre, X, Y;
		public ushort Palabra20, Palabra22;                           // +0x20 / +0x22 (Logica.EstadoObjeto)
		public uint Id, Banderas;                                     // +0x2c id de objeto (el de la rejilla FUN_00459297) · +0x30
		public readonly List<ushort> Trabajos = new();                // pila +0x38, de la cima al fondo (0x1cc: alta al final, 0x1c4)
		public readonly List<(ushort Clave, ushort Valor)> Variables = new();   // +0x3c en el orden del archivo (0x1ec: alta al frente)
		public readonly List<(ushort Rol, uint Id)> Enlaces = new();  // +0x40: rol → id de objeto (0x214)

		public byte[] Raiz;                                           // los 8 bytes de la raíz (FUN_00468ec6) que el cargador no usa

		protected void LeerBase(Lector r)
		{
			Raiz = r.Bytes(8);
			Px = r.U16();
			Py = r.U16();
			Sprite = r.U16();
			Dueno = r.U8();
			DuenoOriginal = r.U8();
			NivelOf = r.U8();
			var w = new ushort[5];
			for (var i = 0; i < 5; i++)
				w[i] = r.U16();
			Palabra20 = w[0];
			Palabra22 = w[1];
			XpOf = w[2];
			Vida = w[3];
			Nombre = w[4];
			Id = r.U32();
			Banderas = r.U32();
			var celda = r.U16();
			X = celda & 0xff;
			Y = celda >> 8;
			var a = new Infra.LecturaDeLector(r);
			Trabajos.AddRange(Infra.GuardadoObjeto.LeerTrabajos(a));   // 0x1cc → 0x1c4 = FUN_004558b5: alta al final de la pila
			Variables.AddRange(Infra.GuardadoObjeto.LeerVariables(a));
			Enlaces.AddRange(Infra.GuardadoObjeto.LeerEnlaces(a));
		}
	}

	// edificio inicial; 13 = campamento, 14 = grupo de la IA (Squad)
	public sealed class Edificio : Objeto
	{
		public int Tipo, B48, B49;
		public int? Extra;                      // tipos 3/5/10: +0x4c (en el HQ = nación)
		public readonly List<uint> Miembros = new();   // 13/14: ids de objeto
		public byte[] Cupo;                     // 14: +0x50, 10 × (clase, ?, ?, miembros actuales)
		public ushort[] Reunion;                // 14: 7 celdas (+0x78…+0x84); las dos primeras = punto de reunión de tierra y de agua
		public readonly List<ushort> Ruta = new();   // 14: +0x88, la ruta del grupo (FUN_0045c7e3), en orden
		public short Fuerza86;                  // 14: +0x86, la fuerza reunida del grupo

		// edificio inicial: FUN_0040e87f; el grupo de la IA (tipo 14, Squad) lo lee FUN_004269e0
		public static Edificio Leer(Lector r)
		{
			var e = new Edificio { Tipo = r.U8() };
			e.LeerBase(r);
			e.B48 = r.U8();
			e.B49 = r.U8();
			if (e.Tipo == 3 || e.Tipo == 5 || e.Tipo == 10)   // +0x4c: astillero y refinería (variante), HQ FUN_00461424 (nación)
				e.Extra = r.U8();
			if (e.Tipo == 13 || e.Tipo == 14)   // el campamento IAobj nace por FUN_00422fce (base de edificio FUN_00409cc9 y su lista +0x4c); el grupo, FUN_0042686f
			{
				for (long i = 0, k = r.U32(); i < k; i++)
					e.Miembros.Add(r.U32());
				e.Extra = e.Miembros.Count;
			}

			if (e.Tipo == 14)
			{
				e.Cupo = new byte[40];
				for (var i = 0; i < 40; i++)
					e.Cupo[i] = r.U8();
				e.Reunion = new ushort[7];
				for (var i = 0; i < 7; i++)
					e.Reunion[i] = r.U16();
				e.Fuerza86 = (short)r.U16();
				for (int i = 0, n = r.U16(); i < n; i++)
					e.Ruta.Add(r.U16());
			}

			return e;
		}
	}

	// unidad inicial: base de unidad FUN_0041b1be + lo propio de su clase (deserializador del vtable)
	public sealed class Unidad : Objeto
	{
		public int Lista, Tipo, NivelDef, Combustible, XpDef;
		public ushort U48, U4a, U54, U58;                 // unidad (FUN_0041b1be): +0x48, +0x4a, +0x54, +0x58
		public byte[] B4c;                                // +0x4c…+0x51
		public ushort[] Vehiculo;                         // FUN_0042c2ce: +0x5c, +0x5e, +0x60, +0x62, +0x64, +0x66 (null si no es vehículo)
		public byte B68, B69;
		public readonly List<ushort> Ruta = new();        // +0x6c (FUN_0045c7e3), en orden
		public byte[] Vuelo;                              // aviones en vuelo: +0x5c…+0x73 (+0x6f velocidad)
		public ushort Vuelo74;                            // aviones en vuelo: +0x74 (lo que queda del tramo recto)
		public byte[] Propio = System.Array.Empty<byte>();   // lo propio de su clase tras el vehículo (con torreta: +0x70 rumbo de la torreta, +0x71)

		// FUN_0041b392: el deserializador de la unidad inicial
		public static Unidad Leer(Lector r, int lista)
		{
			var u = new Unidad { Lista = lista, Tipo = r.U8() };
			u.LeerBase(r);
			u.U48 = r.U16();
			u.U4a = r.U16();
			var b = u.B4c = r.Bytes(6);
			u.NivelDef = b[5];
			var w = new ushort[4];
			for (var i = 0; i < 4; i++)
				w[i] = r.U16();
			u.Combustible = w[0];
			u.U54 = w[1];
			u.XpDef = w[2];
			u.U58 = w[3];
			var t = u.Tipo;
			if (t >= 39 && t <= 43)            // defensas: solo la base
				return u;
			if (t >= 45 && t <= 53)            // aviones en vuelo (FUN_00405443): +0x5c…+0x6b (4 × u32), +0x6c…+0x73, +0x74 (u16)
			{
				u.Vuelo = r.Bytes(24);
				u.Vuelo74 = r.U16();
				return u;
			}

			u.Vehiculo = new ushort[6];        // vehículo FUN_0042c2ce
			for (var i = 0; i < 6; i++)
				u.Vehiculo[i] = r.U16();
			u.B68 = r.U8();
			u.B69 = r.U8();
			for (int i = 0, n = r.U16(); i < n; i++)
				u.Ruta.Add(r.U16());
			u.Propio = r.Bytes(Extra(t));   // lo propio de la clase (el transporte FUN_00466a4f: +0x70)
			return u;
		}

		public static bool TieneTorreta(int t) => t is 3 or 5 or 8 or 9 or 10 or 11 or 12 or 13 or 20 or 54;

		// bytes propios de cada clase tras el vehículo
		static int Extra(int t) => t switch
		{
			3 or 5 or 8 or 9 or 10 or 11 or 13 or 20 or 54 => 2,   // con torreta (FUN_0047101e)
			12 => 4,                                               // super tanque
			19 => 2,                                               // tanquero: +0x70 (FUN_00466256)
			21 or 44 => 3,                                         // submarino
			22 => 7,
			23 or 24 => 6,                                         // barcos
			25 or 28 => 1,
			>= 29 and <= 38 => 3,                                  // aviones posados
			_ => 0,
		};
	}

	// árbol / decorado (FUN_00472b4a → FUN_00472265, 24 B): px, py en píxeles (toroidal), sprite = 5850 + frame del banco del clima
	public sealed class Arbol
	{
		public int Px, Py, Sprite;
		public byte Especie, Etapa, Cuadro, B1f;   // +0x1c, +0x1d, +0x1e, +0x1f (FUN_00472265)
		public ushort Vaiven, Espera, Celda;       // +0x20, +0x22, +0x24 (x | y << 8)
		public byte[] Raiz;                        // los 8 bytes de la raíz que el cargador no usa

		public static Arbol Leer(Lector r)
		{
			var raiz = r.Bytes(8);
			var a = new Arbol { Raiz = raiz, Px = r.U16(), Py = r.U16(), Sprite = r.U16() };
			(a.Especie, a.Etapa, a.Cuadro, a.B1f) = (r.U8(), r.U8(), r.U8(), r.U8());
			(a.Vaiven, a.Espera, a.Celda) = (r.U16(), r.U16(), r.U16());
			return a;
		}
	}
}
