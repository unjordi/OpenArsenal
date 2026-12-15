using System;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>El fundido de pantalla en color verdadero (FUN_0045aa7a / FUN_0045aa10; con paleta de 256 colores el exe interpola la paleta en 50 pasos con FUN_0045aaba): un nivel 0…0x40 (DAT_004d3fe4) que el dibujo del
	/// cuadro usa para oscurecer (PTR_FUN_004baae8, la mezcla que dejan sus llamadores), avanzado uno cada dos tics del temporizador
	/// DAT_004d398c; al terminar, el manejador del cuadro pasa a lo siguiente y, si se oscureció, vuelve el dibujo normal (FUN_00421a68).</summary>
	public sealed class Fundido
	{
		public int Nivel;          // DAT_004d3fe4
		public bool Aclarar;       // DAT_004d3678: de 0x40 a 0 (verdadero) o de 0 a 0x40
		public int Espera;         // DAT_004d398c: lo baja la lista de temporizadores
		public bool EnLista;       // dado de alta en la lista de temporizadores (FUN_0047174e / FUN_0047177c)
		public bool DibujoNormal;  // FUN_00421a68: el cuadro vuelve a dibujarse sin mezcla
		public Action Siguiente;   // PTR_FUN_004c31d8
		public Action CadaCuadro;  // DAT_004d4014 (nulo = ninguna)

		/// <summary>FUN_0045abe2: la salida con fundido en color verdadero (DAT_004c91d8 != 0): fija la mezcla de oscurecer (PTR_FUN_004baae0) y arranca el fundido
		/// aclarando. El fundido por paleta del modo de 8 bits (FUN_0045ab40) es de DirectDraw y no existe en el remake.</summary>
		public static Fundido IniciarEnColorVerdadero(Interfaz ui, Action siguiente, Action cadaCuadro) => Iniciar(ui, siguiente, cadaCuadro, true);

		/// <summary>FUN_0045aa7a: arranca el fundido y lo deja como manejador del cuadro (PTR_FUN_004b7a78).</summary>
		public static Fundido Iniciar(Interfaz ui, Action siguiente, Action cadaCuadro, bool aclarar)
		{
			var f = new Fundido { Aclarar = aclarar, Nivel = aclarar ? 0x40 : 0, Siguiente = siguiente, CadaCuadro = cadaCuadro, Espera = 0, EnLista = true };
			ui.Manejador = () => f.Paso(ui);
			ui.Fundido = f;
			return f;
		}

		/// <summary>FUN_0045aa10: cada cuadro corre <see cref="CadaCuadro"/>; con el temporizador en 0 lo recarga a 2 y mueve el nivel uno hacia
		/// su fin; si ya llegó, da de baja el temporizador, el manejador pasa a <see cref="Siguiente"/> y, si se oscureció, vuelve el dibujo
		/// normal.</summary>
		public void Paso(Interfaz ui)
		{
			CadaCuadro?.Invoke();
			if (Espera != 0)
				return;
			Espera = 2;
			if (!Aclarar)
			{
				if (Nivel < 0x40)
				{
					Nivel++;
					return;
				}
			}
			else if (Nivel > 0)
			{
				Nivel--;
				return;
			}
			EnLista = false;
			ui.Manejador = Siguiente;
			if (!Aclarar)
				DibujoNormal = true;
		}
	}
}
