using System;

namespace OpenArsenal.Logica.Unidades
{
	// REPARACIÓN Y MEJORA (docs/diseno-juego.md §Reparación y mejora).
	//  · "necesita reparación" (FUN_004195cd): vida < vida máx. × umbral de reparación del dueño (registro +0x3f) / 100.
	//  · en servicio (FUN_004191f2): cada tick cobra 100 de finanzas y suma +2 de vida hasta la máxima; sin finanzas no avanza. Al terminar, si
	//    PUEDE MEJORARSE (vslot 0x90: no mejorada y su investigación hecha) empieza la mejora: pasos de producción/4 (mín. 10) ticks; luego
	//    queda MEJORADA (+0x30 |= 0x8000).
	public sealed class Servicio
	{
		public const int CostoPorTick = 100, CuraPorTick = 2, MejoraMinima = 10;
		int mejora = -1;

		public bool Reparando { get; private set; }

		public static bool NecesitaReparacion(int vida, int vidaMax, int umbral) => vida < vidaMax * umbral / 100;


		public enum Fin { Sigue, Termina, TerminaMejorada }

		// un tick dentro del edificio; escala = unidades de vida del motor por punto del exe. Devuelve cobro, cura y si el servicio acaba.
		public (int Cobro, int Cura, Fin Fin) Tick(int vida, int vidaMax, int? finanzas, bool puedeMejorarse, bool mejorada, int pasos, int escala = 1)
		{
			Reparando = vida < vidaMax;
			if (vida < vidaMax)
			{
				if (!finanzas.HasValue || finanzas.Value < CostoPorTick)
					return (0, 0, Fin.Sigue);
				return (CostoPorTick, Math.Min(CuraPorTick * escala, vidaMax - vida), Fin.Sigue);
			}

			if (mejora < 0 && puedeMejorarse)
				mejora = Math.Max(MejoraMinima, pasos / 4);
			if (mejora > 0)
			{
				mejora--;
				return (0, 0, Fin.Sigue);
			}

			var fin = mejora == 0 && !mejorada ? Fin.TerminaMejorada : Fin.Termina;
			Reiniciar();
			return (0, 0, fin);
		}

		public void Reiniciar()
		{
			Reparando = false;
			mejora = -1;
		}
	}
}
