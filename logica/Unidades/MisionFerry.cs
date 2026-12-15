using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Unidades
{
	// MISIÓN DE FERRY (docs/diseno-juego.md §IA fase 8; FUN_00426528 asigna, FUN_0046736c da la misión: 0x2f "SetFerry1" = ir a recoger ·
	// 0x30 "SetFerry2" = ir a dejar). Estados: libre → recogiendo (zarpa cuando subieron todos los esperados, con 4 a bordo o a los 750
	// ticks) → llevando (hasta la costa del blanco) → descargando (los desembarcados atacan al blanco). T = identidad de la unidad.
	public sealed class MisionFerry<T> where T : class
	{
		public const int Capacidad = 4, EsperaMax = 750;


		// NECESITA TRANSPORTE (FUN_0042d4aa; tras fallar la ruta terrestre): +0x33 |= 8 y el destino es la var 5 (si se pide) o la 6; si
		// tampoco hay ruta por transporte hacia él (vslot 0x464(3, celda)) → además +0x33 |= 2 (no llega ni así). Devuelve los bits a
		// poner en +0x33.
		public enum Estado { Libre, Recogiendo, Llevando, Descargando }
		public enum Accion { Nada, IrARecoger, Zarpar, Descargar, AtacarYSoltar, Soltar }

		readonly List<T> esperados = new List<T>();
		readonly List<T> llevados = new List<T>();
		int espera;

		public Estado Actual { get; private set; }
		public T Blanco { get; private set; }

		// devuelve IrARecoger si el ferry estaba libre (hay que mandarlo a la costa junto a la unidad)
		public Accion Asignar(T unidad, T blanco)
		{
			var accion = Accion.Nada;
			if (Actual == Estado.Libre)
			{
				Blanco = blanco;
				espera = EsperaMax;
				Actual = Estado.Recogiendo;
				accion = Accion.IrARecoger;
			}

			if (!esperados.Contains(unidad))
				esperados.Add(unidad);
			return accion;
		}

		// un tick: pasajeros a bordo, si el ferry está ocioso, qué esperados siguen vivos y si el blanco sigue vivo
		public Accion Tick(IReadOnlyCollection<T> pasajeros, bool ocioso, System.Func<T, bool> vivo, bool blancoVivo)
		{
			if (Actual == Estado.Libre)
				return Accion.Nada;
			esperados.RemoveAll(u => !vivo(u));
			if (!blancoVivo)
			{
				if (pasajeros.Count > 0 && ocioso)
					Actual = Estado.Llevando;
				else if (pasajeros.Count == 0)
				{
					Soltar();
					return Accion.Soltar;
				}
			}

			switch (Actual)
			{
				case Estado.Recogiendo:
					if (--espera <= 0 || (esperados.Count > 0 && esperados.All(pasajeros.Contains)) || pasajeros.Count >= Capacidad)
					{
						if (pasajeros.Count == 0)
						{
							Soltar();
							return Accion.Soltar;
						}

						llevados.Clear();
						llevados.AddRange(pasajeros);
						Actual = Estado.Llevando;
						return Accion.Zarpar;
					}

					break;

				case Estado.Llevando:
					if (ocioso)
					{
						Actual = Estado.Descargando;
						return Accion.Descargar;
					}

					break;

				case Estado.Descargando:
					if (pasajeros.Count == 0 && ocioso)
						return Accion.AtacarYSoltar;
					break;
			}

			return Accion.Nada;
		}

		public void Soltar()
		{
			Actual = Estado.Libre;
			Blanco = null;
			esperados.Clear();
			llevados.Clear();
		}
	}
}
