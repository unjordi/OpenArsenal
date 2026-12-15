using System.Collections.Generic;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>La lista de puntos de patrulla del mapa (DAT_004c9110, valores de 16 bits: celda x | y &lt;&lt; 8), que usa el generador de mapas.</summary>
	public sealed class PuntosDePatrulla
	{
		public readonly List<ushort> Puntos = new();

		/// <summary>FUN_0041edd3: el punto entra al final de la lista.</summary>
		public void Agregar(ushort punto) => Puntos.Add(punto);

		/// <summary>FUN_0041edfe: salen todos los puntos iguales al dado (recorre la lista entera quitando cada coincidencia).</summary>
		public void Quitar(ushort punto) => Puntos.RemoveAll(p => p == punto);
	}
}
