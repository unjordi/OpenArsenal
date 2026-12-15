using System.Linq;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	// AVIÓN EN VUELO (tipos 45–53, lista 0x4c7e80; clase Flying): su registro con el offset del exe. Lo corre el bucle de objetos
	// FUN_0041c084 sobre la lista de vuelo: 0xf0, 0x380 (tick de vuelo) y, con +0x30 & 0x84 en 0, el 0x1a8 (FUN_004079fc).
	public sealed partial class Avion : IOcupante, IAtacante
	{
		public readonly int Tipo;
		public uint Id;                                   // +0x2c
		public int Dueno { get; set; }                    // +0x1c
		public int DuenoOriginal;                         // +0x1d
		public bool EsUnidad => true;
		public int BanderasObjeto => (int)Banderas;
		public void Empujar(int dir) { }                  // vslot 0x18c de los aviones en vuelo: vacía

		public short Px, Py;                              // +0x10, +0x12
		public int Sprite;                                // +0x14
		public int Vida;                                  // +0x26
		public int Nombre;                                // +0x28
		public int Celda;                                 // +0x34 (x | y << 8)
		public uint Banderas;                             // +0x30
		public EstadoObjeto Palabras;                     // +0x20 / +0x22
		public int Meta;                                  // +0x48 / +0x49
		public sbyte PasoX, PasoY;                        // +0x4a, +0x4b
		public byte B4c, Rumbo, Giro, B4f, B50;           // +0x4c…+0x50
		public readonly Experiencia Xp;                   // +0x1e/+0x24 ofensiva, +0x51/+0x56 defensiva
		public int NivelDef { get => Xp.NivelDef; set => Xp.Restaurar(value, Xp.XpDef, Xp.NivelOf, Xp.XpOf); }   // +0x51
		public int NivelOf { get => Xp.NivelOf; set => Xp.Restaurar(Xp.NivelDef, Xp.XpDef, value, Xp.XpOf); }   // +0x1e
		public int XpOf { get => Xp.XpOf; set => Xp.Restaurar(Xp.NivelDef, Xp.XpDef, Xp.NivelOf, value); }       // +0x24
		public int XpDef { get => Xp.XpDef; set => Xp.Restaurar(Xp.NivelDef, value, Xp.NivelOf, Xp.XpOf); }      // +0x56
		int IAtacante.Tipo => Tipo;
		uint IAtacante.Id => Id;
		int IAtacante.CeldaAtacante => Celda;
		uint IAtacante.Banderas30 { get => Banderas; set => Banderas = value; }
		Experiencia IAtacante.Xp => Xp;
		public ushort Combustible, Espera54, U58;         // +0x52, +0x54, +0x58 (error de Bresenham, con signo)
		public ushort Dx, Dy;                             // +0x5c, +0x5e
		public short P60, P62, Centro64, Centro66, Punto68, Punto6a;   // +0x60…+0x6b
		public byte Etapa, RumboMeta, B6e, Velocidad, Carga, Modo, Altura72, Altura73;   // +0x6c…+0x73

		/// <summary>La fila del avión que comparan el diferencial y los bancos de aire con la del exe (partida_exe.py avion): id, posición, sprite, celda,
		/// +0x30, el registro de +0x48 a +0x74, la pila de trabajos, sus variables y sus enlaces (rol:id).</summary>
		public string Fila() =>
			$"{Id} {Px} {Py} {Sprite} {Celda & 0xff} {Celda >> 8} {Banderas} {Meta} {PasoX} {PasoY} {Rumbo} {Giro} {B4f} " +
			$"{Combustible} {Espera54} {(short)U58} {Dx} {Dy} {P60} {P62} {Centro64} {Centro66} {Punto68} {Punto6a} " +
			$"{Etapa} {RumboMeta} {B6e} {Velocidad} {Carga} {Modo} {Altura72} {Altura73} {Restante} " +
			$"{string.Join("/", Trabajos.Pila())};{string.Join("/", Trabajos.Variables().Select(v => $"{v.Clave}={v.Valor}"))};" +
			string.Join("/", Trabajos.Enlaces().Select(e => $"{e.Rol}:{e.Objeto switch { Edificio b => b.Id, Movil mv => mv.IdObjeto, Unidad uu => uu.Id, Quieto q => q.Id, Avion av => av.Id, Camion cm => cm.Id, _ => 0u }}"));
		public ushort Restante;                           // +0x74
		public readonly Trabajos Trabajos = new();
		public bool DeCaida;                              // avión del archivo que pasó a correr al caer derribado (Partida.CorrerCayendo)
		public Unidad EntroEn;                            // al posarse en un portaaviones: su registro en la lista de adentro (Partida.EntrarEnPortaaviones)

		readonly Partida p;
		int AnchoPx => p.Mundo.Ancho * 24;
		int AltoPx => p.Mundo.Alto * 24;
		int SpriteBase => Datos.Unidades.Sprite[Tipo];        // 0x4b91e0 + tipo·0x54
		int GiroTabla => Datos.Unidades.Giro[Tipo];           // 0x4b91f4
		int VelocidadTabla => Datos.Unidades.Velocidad[Tipo]; // 0x4b91f1

		public Avion(Partida partida, Archivos.Unidad a)
		{
			p = partida;
			Tipo = a.Tipo;
			Xp = new Experiencia(Datos.Unidades.BaseXp[Tipo], Datos.Unidades.Blindaje[Tipo]);
			Id = a.Id;
			Dueno = a.Dueno;
			DuenoOriginal = a.DuenoOriginal;
			(Px, Py, Sprite, Vida, Nombre) = ((short)a.Px, (short)a.Py, a.Sprite, a.Vida, a.Nombre);
			Celda = a.X | a.Y << 8;
			Banderas = a.Banderas;
			Palabras = new EstadoObjeto { Actual = a.Palabra20, Anterior = a.Palabra22 };
			Xp.Restaurar(a.NivelDef, a.XpDef, a.NivelOf, a.XpOf);
			Meta = a.U48;
			(PasoX, PasoY) = ((sbyte)(a.U4a & 0xff), (sbyte)(a.U4a >> 8));
			(B4c, Rumbo, Giro, B4f, B50) = (a.B4c[0], a.B4c[1], a.B4c[2], a.B4c[3], a.B4c[4]);
			(Combustible, Espera54, U58) = ((ushort)a.Combustible, a.U54, a.U58);
			var v = a.Vuelo;
			ushort W(int i) => (ushort)(v[i] | v[i + 1] << 8);
			(Dx, Dy) = (W(0), W(2));
			(P60, P62, Centro64, Centro66, Punto68, Punto6a) = ((short)W(4), (short)W(6), (short)W(8), (short)W(10), (short)W(12), (short)W(14));
			(Etapa, RumboMeta, B6e, Velocidad, Carga, Modo, Altura72, Altura73) = (v[16], v[17], v[18], v[19], v[20], v[21], v[22], v[23]);
			Restante = a.Vuelo74;
		}

		/// <summary>El avión que sale de un estacionado (FUN_00408243: la fábrica FUN_00417936 con el tipo + 0x10); sus campos los copia
		/// Partida.Lanzar.</summary>
		internal Avion(Partida partida, int tipo)
		{
			p = partida;
			Tipo = tipo;
			B50 = 0xff;   // la base de unidad (FUN_0041831d) deja +0x50 en 0xff
			Xp = new Experiencia(Datos.Unidades.BaseXp[Tipo], Datos.Unidades.Blindaje[Tipo]);
		}

		/// <summary>0x3bc = FUN_00408354(celda, trabajo): sprite base, rumbo 0, +0x4c 0, altura +0x73 0 y +0x72 0x60, +0x32 &amp;= ~0x40,
		/// velocidad de la tabla; llena el combustible con lo que tenga el campamento (0x118 / 0x128); carga +0x70 (0x3ac = FUN_00404e73: byte
		/// +3 de la tabla de vuelo; el 52 con +0x32 &amp; 8, FUN_00407f63: 1). Según el trabajo del estacionado: 1 o 6 → punto en la celda
		/// (0x3c0); 8 → ataca al enlace 3 (0x2f4) o, sin él, vuela a la celda (0x3c8); 0x1c → aterriza en el enlace 3 (0x2a0); 0x34 → vuela a
		/// la celda (0x3c8). Entra SEGUNDO a la lista de vuelo y pasa al modo 2 (despegando).</summary>
		internal void Despegue(int celda, int trabajo)
		{
			Sprite = SpriteBase;
			(Rumbo, B4c, Altura73) = (0, 0, 0);
			Banderas &= ~0x400000u;
			Velocidad = (byte)VelocidadTabla;
			Altura72 = 0x60;
			var falta = (ushort)(Datos.Unidades.CostoCombustible[Tipo] - Combustible);
			var hay = (ushort)p.Combustible[Dueno & 7];
			if (hay < falta)
				falta = hay;
			if (falta != 0)
			{
				Combustible = (ushort)(Combustible + falta);
				((IPartidaFabrica)p).Cobrar(Dueno, Logica.Economia.Recurso.Combustible, falta);
			}

			Carga = (byte)(Tipo == 52 && (Banderas & 0x80000) != 0 ? 1 : Datos.VueloModos.Registro[Tipo - 0x2d][3]);
			var b3 = Trabajos.Enlace<object>(3);
			switch (trabajo)
			{
				case 1 or 6:
					FijarPunto((short)((celda & 0xff) * 24 + 12), (short)((celda >> 8) * 24 + 12), 0xff);   // 0x3c0 = FUN_004066d3
					break;
				case 8 when b3 != null:
					Atacar(b3);
					break;
				case 8 or 0x34:
					VolarACelda(celda);
					break;
				case 0x1c when b3 != null:
					AterrizarEn(b3);
					break;
			}

			p.Vuelo.Insert(System.Math.Min(1, p.Vuelo.Count), this);
			CambiarModo(2);
		}

		/// <summary>0x290 = FUN_00406704(celda), la orden de mover del jugador: si se detiene (0x1ac), vuela al centro de la celda con rumbo
		/// libre (0x3c0 = FUN_004066d3(celda, 0xff)) y el acuse 0x280(0) = FUN_00418dcc (Partida.AcuseDeOrden).</summary>
		public void OrdenMover(int celda) => OrdenMover(celda, 0xff);

		/// <summary>0x284 = FUN_00406736(celda, rumbo) (la del líder de una formación): igual, con ese rumbo de llegada.</summary>
		public void OrdenMover(int celda, int rumbo)
		{
			if (!Detener())
				return;
			FijarPunto((short)((celda & 0xff) * 24 + 12), (short)((celda >> 8 & 0xff) * 24 + 12), rumbo);   // 0x3c0 = FUN_004066d3
			p.AcuseDeOrden(Dueno, Banderas, Celda, Tipo, 0);   // 0x280(0)
		}

		// 0x3c8 = FUN_0040679d(celda): si se detiene, destino el centro de la celda con rumbo libre y la cima pasa a 0x34
		void VolarACelda(int celda)
		{
			if (!Detener())
				return;
			FijarPunto((short)((celda & 0xff) * 24 + 12), (short)((celda >> 8) * 24 + 12), 0xff);
			Trabajos.Reemplazar(0x34);
		}

		int B32 => (int)(Banderas >> 16 & 0xff);
		int B33 => (int)(Banderas >> 24 & 0xff);

		/// <summary>0xf0 (FUN_004547cf), 0x380 (FUN_004061ae) y, con +0x30 &amp; 0x84 en 0, el 0x1a8 (FUN_004079fc).</summary>
		public void Tick()
		{
			Palabras.PasarRecuento();
			TickVuelo();
			if ((Banderas & 0x84) == 0)
				Despacho();
		}

		// 0x380 = FUN_004061ae: baja +0x4e, +0x54 y +0x4f; mueve (0x3d8 recto con +0x30 & 0x10000, 0x3ec hacia el punto con 0x100000, 0x3e4
		// los modos con 0x78000000, si no 0x3dc el giro); gasta combustible por encima de 0x31; celda = px / 24 (FUN_0047adf4) y la
		// vista 0x190(0) en ella; el sonido no se modela. En modo normal (+0x33 & 0x78 = 0) busca su base (0x3f4): sin ella y con menos de 0x32 de
		// combustible muere (0x244); con ella, sin volver ya (+0x32 &amp; 0x40) y si la distancia en px pasa de velocidad·(combustible − 0x32),
		// vuelve (0x3f0).
		void TickVuelo()
		{
			if (Giro != 0)
				Giro--;
			if ((short)Espera54 != 0)
				Espera54--;
			if (B4f != 0)
				B4f--;
			if ((Banderas & 0x10000) != 0)
				Recto();
			else if ((Banderas & 0x100000) != 0)
				HaciaPunto();
			else if ((Banderas & 0x78000000) != 0)
				ModoTick();
			else
				Girar();
			if (Combustible > 0x31)
				Combustible--;
			Celda = (Px / 24 & 0xff) | (Py / 24 & 0xff) << 8;
			p.Ver(Celda & 0xff, Celda >> 8, Tipo, Dueno, false);   // 0x190(0), cada tick (0x406254)
			p.SonarEn(Datos.Unidades.SonidoMov[Tipo], Celda, 0x14);   // el sonido del motor: u16 +0x38 del registro (0x4b921a)
			if ((B33 & 0x78) != 0)
				return;
			var b = Base();
			if (b == null)
			{
				if (Combustible < 0x32)
					Morir();
			}
			else if ((B32 & 0x40) == 0 && VelocidadTabla * (Combustible - 0x32) < p.DistanciaPxVuelo(Px, Py, p.PosDe(b).X, p.PosDe(b).Y))
				Volver(b);
		}
	}
}
