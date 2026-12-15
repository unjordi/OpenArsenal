using Godot;
using OpenArsenal.Godot.Widgets;
using OpenArsenal.Presentacion.Widgets;
using Panel = OpenArsenal.Presentacion.Widgets.Panel;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>La barra de recursos de la partida: los tres SupplyPanel de w (presentacion/Widgets/Hud.cs, FUN_00476140 / FUN_00476310)
	/// sobre los datos del Motor, en la pantalla lógica del exe (viewport / zoom). El parpadeo (DAT_004d4b5d) lo da el marcapasos de la
	/// presentación de Principal.</summary>
	public partial class BarraRecursos : Node2D
	{
		readonly Interfaz ui;
		readonly Panel raiz;
		readonly System.Func<bool> parpadeo;

		/// <summary>Los desplazamientos que leen los paneles (cantidad en la tabla de campamentos, tope y tendencia en los registros).</summary>
		internal sealed class Datos : IDatosSuministro
		{
			public Motor.Partida P;
			int H => P.Humano < 0 ? 0 : P.Humano;
			public byte Local => (byte)H;
			public uint Campamento(int c, int d) => d switch { 0x2c => (uint)P.Finanzas[c], 0x34 => (uint)P.Combustible[c], _ => (uint)P.Metal[c] };
			public int Registro(int c, int d) => d switch
			{
				0x2c => (int)P.TopeFinanzas[c], 0x54 => (int)P.TopeCombustible[c], 0x40 => (int)P.TopeMetal[c],
				0x3c => P.Libros[c].Tendencia(Logica.Economia.Recurso.Finanzas),
				0x64 => P.Libros[c].Tendencia(Logica.Economia.Recurso.Combustible),
				_ => P.Libros[c].Tendencia(Logica.Economia.Recurso.Metal),
			};
		}

		/// <param name="parpadeo">La fase DAT_004d4b5d del marcapasos de la presentación.</param>
		public BarraRecursos(Motor.Partida partida, int anchoPantalla, int altoPantalla, System.Func<bool> parpadeo)
		{
			this.parpadeo = parpadeo;
			ui = new Interfaz { Fuentes = PintorGodot.Fuentes, Animar = true, AnchoPantalla = (short)anchoPantalla, AltoPantalla = (short)altoPantalla };
			ui.SembrarColores();   // FUN_0045a7cf
			ui.Recorte = new Interfaz.Rect { X0 = 0, Y0 = 0, X1 = (short)(anchoPantalla - 1), Y1 = (short)(altoPantalla - 1) };
			raiz = ui.RaizNueva(0x50, 0, 0, 0);   // FUN_0047daa3
			SupplyPanel.Armar(ui, new Datos { P = partida });
		}

		public override void _Process(double delta) => QueueRedraw();

		public override void _Draw()
		{
			ui.Intermitencia = parpadeo();
			var p = new PintorGodot(this, ui);
			foreach (var w in raiz.Hijos.Valores())
				w.Dibujar(p);
		}
	}
}
