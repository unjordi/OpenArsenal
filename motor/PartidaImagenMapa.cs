using System.Collections.Generic;

namespace OpenArsenal.Motor
{
	public sealed partial class Partida
	{
		/// <summary>FUN_0043bf8a (el cargador de «mapload.pcx») sobre los bytes del archivo: el escenario de la imagen (<see cref="EscenarioDeImagen"/>) y la canalización completa del
		/// generador sobre él, con las playas (FUN_0043b924(0, 1): el exe pasa el segundo argumento en 1). Devuelve la partida generada y las líneas de progreso; con <paramref name="pasos"/> corre solo esos pasos y anota los demás.</summary>
		public Partida CargarMapaDeImagen(byte[] pcx, out List<string> lineas, int pasos = int.MaxValue)
		{
			var q = new Partida(EscenarioDeImagen(pcx));
			lineas = q.GenerarMapaCompleto(true, pasos);
			return q;
		}
	}
}
