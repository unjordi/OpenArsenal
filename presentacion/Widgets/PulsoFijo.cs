namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Un pulso a ritmo fijo sobre cuadros de duración variable: verdadero a lo más una vez por cuadro y <c>porSegundo</c> veces por segundo (menos si
/// los cuadros no alcanzan).</summary>
public sealed class PulsoFijo
{
	/// <summary>NOTA DEL REMAKE (decisión del proyecto): los pasos por segundo de lo que se desliza (paneles, cilindros, listas y la cámara en el borde),
	/// en los menús y en la partida y en cualquier monitor; el exe da 25.</summary>
	public const double Paneles = 60;

	readonly double paso;
	double acumulado;

	public PulsoFijo(double porSegundo) => paso = 1 / porSegundo;

	public bool Paso(double delta)
	{
		acumulado += delta;
		if (acumulado < paso * 0.95)   // un cuadro de 60 Hz mide 16,6 ms con variación: sin el margen se saltaría alguno
			return false;
		acumulado = System.Math.Clamp(acumulado - paso, -paso, paso);
		return true;
	}
}
