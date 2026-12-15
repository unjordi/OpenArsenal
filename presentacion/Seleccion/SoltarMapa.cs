using System;

namespace OpenArsenal.Presentacion.SeleccionDelJugador
{
	/// <summary>Lo que el soltar del ratón sobre el mapa (FUN_00474b6d) pide al editor y a la partida.</summary>
	public interface ISoltarMapa
	{
		/// <summary>FUN_0047519f: aplica el mapa generado pendiente (<see cref="Editor.AccionesEditor"/>).</summary>
		void AplicarGenerado();
		/// <summary>FUN_00458cc6: el tipo del edificio en mano y su celda (0xff = ninguno: no cabe).</summary>
		int Celda(out int x, out int y);
		/// <summary>FUN_00409c73: crea el edificio (dueño 0xff para el tipo 0xb y la mina 0xc).</summary>
		object CrearEdificio(int tipo, int dueno, int x, int y);
		/// <summary>Vslot 0xa4 del edificio: su huella.</summary>
		int Huella(object edificio);
		/// <summary>FUN_0043d369: restaura la zona de la mina recién puesta.</summary>
		void RestaurarMina(int x, int y, int huella);
		/// <summary>FUN_00474d8a: crea la capa PutMedia (<see cref="Vista.PutMedia"/>).</summary>
		void CrearPutMedia();
		/// <summary>FUN_0047abd4: la celda bajo el ratón.</summary>
		(int X, int Y) CeldaDelRaton();
		/// <summary>FUN_00430dd9: pone la baldosa del pincel (DAT_004c4f04) en la celda de la rejilla.</summary>
		void PonerBaldosa(int x, int y);
		/// <summary>FUN_00442f50: el aviso al jugador (0xfe = falta de fondos para el edificio).</summary>
		void Aviso(int clase, int jugador, int mensaje, int argumento);
		/// <summary>FUN_004739d8: el cursor del mapa de este cuadro.</summary>
		void CursorDelMapa();
	}

	/// <summary>Vslot 0x5c por clase, medida en las 53 unidades y los 15 edificios del exe: solo el bulldozer (unidad 0) es constructor.</summary>
	public static class Constructores
	{
		public static bool De(bool esUnidad, int tipo) => esUnidad && tipo == 0;
	}

	public sealed partial class GruposDeControl
	{
		/// <summary>FUN_00474b6d (soltar el ratón sobre el mapa). Editor (DAT_004d6678 &amp; 8): con el mapa generado pendiente y sin teclas
		/// 0x3c, lo aplica; colocando un edificio, con el botón 2 termina de colocar (FUN_00458cba) y cursor 0, y sin él pone el edificio de
		/// la celda (dueño 0xff el 0xb y la mina 0xc, la mina restaura su zona) y cursor 0; con el pincel de terreno (DAT_004d6685) pone la
		/// capa PutMedia y, con el botón 8, la baldosa en la celda del ratón, o con el botón 2 apaga el pincel. Fuera del editor, o en él
		/// sin colocar ni pincel: sin colocar, con los botones 0–7 vacíos, el cursor del mapa; colocando, sin el botón 2 y con el bulldozer
		/// enfocado, la celda de colocar: sin tipo nada; con finanzas menores que el costo, el aviso 0xfe; si no, la orden de obra, termina
		/// de colocar, deselecciona y cursor 0. En lo demás termina de colocar, cursor 0 y rearma el recuadro del bulldozer enfocado.</summary>
		/// <param name="pincel">DAT_004d6685 (lo apaga el botón 2).</param>
		public void SoltarEnMapa(int teclas, int botones, bool generado, ref bool pincel, int local, uint finanzas, Func<int, int> costo, ISoltarMapa a)
		{
			if (Editor)
			{
				if (generado && (teclas & 0x3c) == 0)
					a.AplicarGenerado();
				if (Colocando)
				{
					if ((botones & 2) == 0)
					{
						var tipo = a.Celda(out var x, out var y);
						if (tipo != 0xff)
						{
							var e = a.CrearEdificio(tipo, tipo is 0xc or 0xb ? 0xff : local, x, y);
							if (tipo == 0xc)
								a.RestaurarMina(x, y, a.Huella(e));
							PonerCursor(0);
						}
						return;
					}

					TerminarColocar();
					PonerCursor(0);
					return;
				}

				if (pincel)
				{
					if ((botones & 2) == 0)
					{
						a.CrearPutMedia();
						if ((botones & 8) != 0)
						{
							var c = a.CeldaDelRaton();
							a.PonerBaldosa(c.X, c.Y);
						}
					}
					else
						pincel = false;
					return;
				}
			}

			if (!Colocando)
			{
				if ((botones & 7) == 0)
					a.CursorDelMapa();
				return;
			}

			if ((botones & 2) == 0 && Enfocada != null && Enfocada.Constructor)
			{
				var tipo = a.Celda(out var cx, out var cy);
				if (tipo != 0xff)
				{
					if (finanzas < (uint)costo(tipo))
						a.Aviso(0xfe, local, 0x28, -1);
					else
					{
						OrdenDeObraPorRed(tipo, cx, cy);
						TerminarColocar();
						Deseleccionar();
						PonerCursor(0);
					}
				}
				return;
			}

			TerminarColocar();
			PonerCursor(0);
			if (Enfocada != null && Enfocada.Constructor)
				Enfocada.Recuadro();
		}
	}
}
