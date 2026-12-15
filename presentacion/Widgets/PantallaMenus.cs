namespace OpenArsenal.Presentacion.Widgets;

/// <summary>La pantalla lógica de la intro y los menús: los 640 × 480 del exe escalados para caber en la ventana (escala fraccionaria, la misma en los dos
/// ejes) y centrados; lo que sobra en el eje largo queda negro. Las coordenadas de los widgets siguen siendo las del exe; <see cref="OrigenX"/>/<see cref="OrigenY"/>
/// es dónde cae su (0, 0) en la pantalla lógica.</summary>
public readonly record struct PantallaMenus(int Ancho, int Alto, float Escala, int OrigenX, int OrigenY)
{
	public const int AnchoExe = 640, AltoExe = 480;

	/// <summary>Ventana en píxeles: la escala es la mayor con la que los 640 × 480 caben enteros.</summary>
	public static PantallaMenus De(int anchoVentana, int altoVentana)
	{
		var escala = System.Math.Min(anchoVentana / (float)AnchoExe, altoVentana / (float)AltoExe);
		int ancho = System.Math.Max(AnchoExe, (int)System.Math.Round(anchoVentana / escala)), alto = System.Math.Max(AltoExe, (int)System.Math.Round(altoVentana / escala));
		return new PantallaMenus(ancho, alto, escala, (ancho - AnchoExe) / 2, (alto - AltoExe) / 2);
	}

	/// <summary>La raíz de la pantalla (640 × 480 en el exe) atiende el ratón en toda la pantalla lógica: conserva su rectángulo, porque Agregar mueve a cada
	/// hijo por la esquina de su padre (FUN_0047bff1), y con el estado 0x100 Panel.Tocar busca en sus hijos aunque el ratón esté fuera de ella.</summary>
	public static void AbrirRaiz(Panel raiz) => raiz.Estado |= 0x100;

	/// <summary>De la posición en la pantalla lógica a las coordenadas del exe (puede salir de 0…639 / 0…479: el cursor recorre toda la ventana).</summary>
	public (short X, short Y) AlExe(float x, float y) => ((short)System.Math.Clamp((int)x - OrigenX, -OrigenX, Ancho - OrigenX - 1), (short)System.Math.Clamp((int)y - OrigenY, -OrigenY, Alto - OrigenY - 1));
}
