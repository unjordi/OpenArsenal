using System.Collections.Generic;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	// QUITAR LO SELECCIONADO del editor (tecla 0x108 de FUN_0047a2c9 → FUN_004743e6): recorre la lista de la selección (DAT_004d6650) y llama a la
	// vslot 0x244(0) de cada objeto: sin explosión, sin fragmentos, sin cráter y sin aviso.
	public sealed partial class Partida
	{
		/// <summary>FUN_004743e6 sobre la selección dada, en su orden: la vslot 0x244(0) de cada objeto, con el mismo despacho por clase que el golpe:
		/// edificio (FUN_0040baae(0) sin explotar; campamento y grupos salen del juego), avión en vuelo (FUN_00407b4d: ignora el argumento y cae),
		/// defensa 39–43 (FUN_00416a1e(0)), sumergido 44 (FUN_00470a39(0): sin el efecto 0x24 ni el aviso) y el resto de las unidades
		/// (FUN_0042c17d(0): suelta su celda y su reserva y FUN_00418b98(0): sin explosión ni aviso, con la puntuación de la baja).</summary>
		public void QuitarSeleccion(IEnumerable<object> seleccion)
		{
			foreach (var o in seleccion)
				Quitar(o);
			ProcesarCola();   // el editor no corre el tick: la cola de bajas (FUN_004560c6) saca ahora a las quitadas de las listas
		}

		void Quitar(object o)
		{
			if ((o is Quieto { EsUnidad: false } q && EdificiosPorId.TryGetValue(q.Id, out var ed) ? ed : o as Edificio) is { } e)
			{
				DestruirSinExplotar(e);
				return;
			}

			if (o is Avion av)
			{
				av.Morir();
				return;
			}

			if (o is Quieto { EsUnidad: true } qu)
			{
				if ((qu.BanderasObjeto & 4) != 0 || CuerpoDe(qu) is not { } c)
					return;
				c.Movil.Banderas = (Movil.Estado)qu.BanderasObjeto;   // +0x30 es uno solo: el del Quieto
				if (qu.Tipo >= 45)
					Derribar(c);
				else if (qu.Tipo is >= 39 and <= 43)
					MuereArmaMontada(qu, false);
				else if (qu.Tipo == 44)
					MorirSumergido(c, false);
				else
					Morir(c, false);
				qu.BanderasObjeto |= (int)c.Movil.Banderas & 4;
				return;
			}

			if (UnidadDe(o) is not { } u || ((int)u.Movil.Banderas & 4) != 0)
				return;
			if (Unidad.Defensa(u.Tipo))
				MuereArmaMontada(u, false);
			else if (u.Tipo == 44)
				MorirSumergido(u, false);
			else
				Morir(u, false);
		}
	}
}
