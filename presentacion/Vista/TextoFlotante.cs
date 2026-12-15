using System.Text;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Lo que el texto flotante lee de la vista.</summary>
	public interface IVistaFlotante
	{
		/// <summary>FUN_0047acb2: punto del mundo (px) a la pantalla.</summary>
		(short X, short Y) Proyectar(short x, short y);
		/// <summary>DAT_004d6708, DAT_004d6704, DAT_004d66c8, DAT_004d66c4: bordes izquierdo, de arriba, derecho y de abajo de la vista.</summary>
		short Izq { get; }
		short Arriba { get; }
		short Der { get; }
		short Abajo { get; }
		/// <summary>DAT_004c9838, DAT_004c9950: el mundo en píxeles.</summary>
		int MundoAncho { get; }
		int MundoAlto { get; }
		/// <summary>DAT_004d4b6d: pasó un tick de la partida en este cuadro.</summary>
		bool Pulso { get; }
	}

	/// <summary>ScoreTextObj (vtable 0x4b0548, 0x5c B): los puntos de un evento que suben sobre el mapa. Lo crea la puntuación del Motor
	/// (~FUN_004628d2, registro Partida.TextoPuntos con posición) y lo da de alta en la raíz (~FUN_0047d7f4); con Estado &amp; 1 la raíz lo
	/// quita.</summary>
	public sealed class TextoFlotante : Win
	{
		/// <summary>Tabla 0x4c3ed8 + nivel·0x18: el factor del nivel con puntos positivos (+0) y con cero o negativos (+6).</summary>
		public static readonly string[,] Factor =
		{
			{ "÷8", "×8" }, { "÷4", "×4" }, { "÷2", "×2" }, { "", "" },
			{ "×2", "÷2" }, { "×4", "÷4" }, { "×8", "÷8" }, { "÷10", "÷10" },
		};

		public const byte FuenteTexto = 7, AlineacionTexto = 0x2f;

		readonly IVistaFlotante vista;
		public byte[] Cadena;      // +0x40
		public int Puntos;         // +0x44
		public int Vida;           // +0x48
		public readonly int Mitad; // +0x4c
		public int AnchoTexto;     // +0x50
		public int AltoTexto;      // +0x54
		public short MundoX;       // +0x58
		public short MundoY;       // +0x5a
		public short PX, PY;       // +0xa, +0xc: el punto en pantalla

		/// <summary>FUN_00462a22: Win id 0xa7 de tamaño 0 y fuente 6; vida y su mitad, punto del mundo y puntos. Con un factor para su nivel
		/// y signo, el texto «{color c}base {color del nivel}{blink1}factor{blink0}» (c azul con puntos positivos, si no rojo) y los puntos
		/// quedan para la mitad de la vida; sin factor, de una vez los puntos (<see cref="MostrarPuntos"/>).</summary>
		public TextoFlotante(Interfaz ui, IVistaFlotante vista, int puntos, int @base, byte nivel, int vida, short mundoX, short mundoY)
			: base(ui, 0xa7, 0, 0, 0, 0, 0, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
		{
			this.vista = vista;
			Vida = vida;
			Mitad = vida / 2;
			MundoX = mundoX;
			MundoY = mundoY;
			Puntos = puntos;
			var factor = Factor[nivel, puntos > 0 ? 0 : 1];
			if (factor.Length == 0)
				MostrarPuntos();
			else
				PonerTexto($"{{color{(int)(puntos > 0 ? ui.Azul : ui.Rojo)}}}{@base} {{color{(int)ui.ColoresDificultad[System.Math.Min((int)nivel, 7)]}}}{{blink1}}{factor}{{blink0}}");
		}

		public override string Nombre() { Traza(0x08); return "ScoreTextObj"; }

		/// <summary>vslot 0x134 (FUN_00462ae4): copia el texto (a lo más 254 caracteres, FUN_00471a04), lo mide en la fuente 7 y se centra en
		/// el punto del mundo proyectado; con padre, se mueve a su esquina.</summary>
		public void PonerTexto(string texto)
		{
			Traza(0x134);
			var b = Encoding.Latin1.GetBytes(texto);
			Cadena = b.Length > 254 ? b[..254] : b;
			Ui.Fuentes.MedirFormato(Cadena, out AnchoTexto, out AltoTexto, FuenteTexto);
			(PX, PY) = vista.Proyectar(MundoX, MundoY);
			X0 = (short)(PX - (short)(AnchoTexto / 2));
			Y0 = (short)(PY - (short)(AltoTexto / 2));
			Y1 = (short)(Y0 + (short)AltoTexto - 1);
			X1 = (short)((short)AnchoTexto + X0 - 1);
			if (Padre != null)
				Mover(Padre.X0, Padre.Y0);
		}

		/// <summary>vslot 0x138 (FUN_00462b89): el texto pasa a ser los puntos: «{color rojo}n» si son negativos, «{color azul}n» hasta 199 y
		/// «{rainbow1}n{rainbow0}» desde 200; los puntos quedan en 0.</summary>
		public void MostrarPuntos()
		{
			Traza(0x138);
			PonerTexto(Puntos < 0 ? $"{{color{(int)Ui.Rojo}}}{Puntos}"
				: Puntos < 200 ? $"{{color{(int)Ui.Azul}}}{Puntos}"
				: $"{{rainbow1}}{Puntos}{{rainbow0}}");
			Puntos = 0;
		}

		/// <summary>vslot 0x44 (FUN_00462bda): sigue a su punto del mundo proyectado y dice si toca la vista.</summary>
		public override bool Visible()
		{
			Traza(0x44);
			var (x, y) = vista.Proyectar(MundoX, MundoY);
			Mover((short)(x - PX), (short)(y - PY));
			PX = x;
			PY = y;
			return X0 < vista.Der && Y0 < vista.Abajo && vista.Izq <= X1 && vista.Arriba <= Y1;
		}

		/// <summary>vslot 0x18 (FUN_00462c63): si se ve, el texto centrado en su punto (FUN_0041e473, fuente 7, rojo, alineación 0x2f). Con
		/// tick de la partida: a la mitad de la vida, si quedan puntos, los muestra; luego la vida baja y, acabada, se marca para quitarse
		/// (Estado |= 1); si no, sube 2 px y el punto se envuelve al mundo (FUN_0047ae58).</summary>
		public override void Dibujar(IPintor p)
		{
			Traza(0x18);
			if (Visible())
				p.TextoFormato(PX, PY, (short)AnchoTexto, (short)AltoTexto, Encoding.Latin1.GetString(Cadena), FuenteTexto, Ui.Rojo, AlineacionTexto);
			if (!vista.Pulso)
				return;
			if (Vida == Mitad && Puntos != 0)
				MostrarPuntos();
			if (Vida-- == 0)
			{
				Estado |= 1;
				return;
			}

			MundoY -= 2;
			MundoX = Envolver(MundoX, vista.MundoAncho);
			MundoY = Envolver(MundoY, vista.MundoAlto);
		}

		/// <summary>FUN_0047ae16 / FUN_0047ae37: más allá del mundo resta una vuelta, negativo suma una.</summary>
		static short Envolver(short v, int mundo)
		{
			return (short)(v > mundo ? v - mundo : v < 0 ? v + mundo : v);
		}
	}
}
