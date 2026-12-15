namespace OpenArsenal.Logica.Unidades
{
	// ARMAS ESPECIALES (docs/diseno-juego.md §Armas especiales; FUN_00472ca4 + FUN_0044546c): el CARRO (H Bomb 15 / V2 16 / V1 17) va a su
	// lanzador; si está cargado (+0x32&8) o en enfriamiento (+0x54) espera; a tiro entrega la carga, pone +0x54 = 50 al lanzador y se vuelve
	// un Cart vacío (tipo 18). El lanzador solo dispara su arma especial cargado, y al disparar se descarga (evento de puntuación 12/13/14).
	public sealed class Lanzador
	{
		public const int EnfriamientoCarga = 50;

		public bool Cargado { get; private set; }
		public int Enfriamiento { get; private set; }

		// ¿acepta una carga ahora? (no cargado y sin enfriamiento)
		public bool Acepta => !Cargado && Enfriamiento == 0;

		// devuelve si se cargó (para dar la condición y el aviso al dueño)
		public bool Cargar()
		{
			if (Cargado)
				return false;
			Cargado = true;
			Enfriamiento = EnfriamientoCarga;
			return true;
		}

		public void Tick()
		{
			if (Enfriamiento > 0)
				Enfriamiento--;
		}

		// al disparar: devuelve si iba cargado (entonces se descarga y cuenta el evento)
		public bool Disparar()
		{
			if (!Cargado)
				return false;
			Cargado = false;
			return true;
		}
	}

	public static class Carro
	{
		public const int Revision = 15, AlcanceCuadrado = 4;  // entrega a ≤ 2 celdas (distancia al cuadrado ≤ 4)

	}
}
