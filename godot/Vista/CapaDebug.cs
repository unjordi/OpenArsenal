using OpenArsenal.Presentacion.Vista;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Capa PutDebug del editor (presentacion/Vista/PutDebug, lista de dibujo 7, solo con DAT_004d6678 &amp; 8): las marcas de playas del generador, las rutas navales del
	/// jugador local y los puntos de una capa, con las mismas primitivas que DrawPath. Se dibuja como la ruta: con el recorte de la vista y la
	/// alineación y la fuente que fijan sus primitivas.</summary>
	public partial class CapaDebug : CapaRuta
	{
		public CapaDebug() => ZIndex = PutDebug.Capa;
	}
}
