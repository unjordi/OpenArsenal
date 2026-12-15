using Godot;
using OpenArsenal.Motor;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Widgets;

/// <summary>FUN_004715e3 para una o varias interfaces: en cada cuadro les pone los pulsos de animación y de parpadeo, y da las centésimas que bajan sus
/// temporizadores.</summary>
public sealed class RelojInterfaz
{
	public readonly Marcapasos Pulsos = new();
	readonly PulsoFijo paneles = new(PulsoFijo.Paneles);
	public uint Centesimas => Pulsos.Centesimas;

	public RelojInterfaz() => Pulsos.Arrancar(Ms());

	/// <summary>El reloj en milisegundos y múltiplo de 10. NOTA DEL REMAKE: el marcapasos (FUN_004718e2) pierde en cada vuelta los milisegundos que no llegan a
	/// una centésima; el exe da una vuelta por centésima y casi no pierde, pero a 60 cuadros por segundo serían 6,7 de cada 16,7 ms.</summary>
	public static uint Ms() => (uint)(Time.GetTicksMsec() / 10 * 10);

	public void Cuadro(double delta, params Interfaz[] interfaces)
	{
		Pulsos.Paso(Ms());
		var desliza = paneles.Paso(delta);
		foreach (var u in interfaces)
		{
			if (u == null)
				continue;
			(u.Animar, u.PulsoPaneles, u.TickParpadeo) = (Pulsos.PulsoRapido, desliza, Pulsos.Alterna60);
			(u.Intermitencia, u.Intermitencia5e) = (Pulsos.Fase5d, Pulsos.Fase5e);
		}
	}
}
