using System.IO;
using System.Linq;
using Godot;
using OpenArsenal.Godot.Widgets;
using OpenArsenal.Logica.Unidades;
using OpenArsenal.Motor;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Los datos de la vista previa del terreno (PutVoxel) leídos de la Partida: la altura de cada celda es la banda de su tile
	/// (FUN_0043203e), los campamentos son los HQ y la tabla de senos es DAT_004d5348 (<see cref="Trig.Seno4096"/>).</summary>
	public sealed class DatosVistaTerrenoMundo : IDatosVistaTerreno
	{
		readonly Partida partida;
		readonly Motor.Unidades.Edificio[] campamentos;

		public DatosVistaTerrenoMundo(Partida p)
		{
			partida = p;
			campamentos = p.Edificios.Where(e => e.Tipo == 10).ToArray();
		}

		public int Ancho => partida.Mundo.Ancho;
		public int Alto => partida.Mundo.Alto;
		public int Altura(int columna, int fila) => Logica.Terreno.TerrenoMutable.Banda(partida.Mundo.TileCrudo(columna, fila));
		public int Divisor => 1;
		public int CentroX => Ancho / 2;
		public int CentroY => Alto / 2;
		public int Campamentos => campamentos.Length;
		public (int X, int Y) PuntoDe(int campamento) => (campamentos[campamento].X, campamentos[campamento].Y);
		public string NombreDe(int campamento) => $"Camp {campamentos[campamento].Dueno}";
		public bool Gira => false;
		public int Region => partida.Mundo.Clima;
		public short Seno(int i) => Trig.Seno4096[i];
	}
}
