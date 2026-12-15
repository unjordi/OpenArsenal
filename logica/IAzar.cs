namespace OpenArsenal.Logica
{
	// Azar inyectado: la lógica nunca crea su propio generador. El Motor lo implementa con el azar del exe.
	public interface IAzar
	{
		// entero en [0, max)
		int Siguiente(int max);
	}
}
