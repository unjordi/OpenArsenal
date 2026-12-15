using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Generador;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	/// <summary>Una celda de las listas del generador (el exe las guarda como un u16 propio en la lista: DAT_004c9110, los sitios de playa).</summary>
	public sealed class CeldaRef
	{
		public ushort Valor;
		public CeldaRef(ushort valor) => Valor = valor;
	}

	public sealed partial class Partida
	{
		/// <summary>DAT_004c9110: las playas válidas que va guardando la validación de campamentos (lista con cursor DAT_004c9118).</summary>
		public readonly ListaCursor<CeldaRef> PlayasGeneradas = new();

		/// <summary>Los avisos que escribe la validación en la bitácora (FUN_00471f5a).</summary>
		public readonly List<string> AvisosGenerador = new();

		/// <summary>Las celdas de los sitios y los pares de muelles que valida el generador de cada campamento (DAT_004c83d0 + 0x20·jugador = <see cref="RutasNavalesDe"/>).</summary>
		public IReadOnlyList<(int A, int B)> RutasNavalesDe(int jugador) => rutasNavales[jugador & 7];

		/// <summary>Vacía la lista de pares de muelles del jugador (DAT_004c83d0 + 0x20·jugador = 0).</summary>
		public void LimpiarRutasNavales(int jugador) => rutasNavales[jugador & 7].Clear();

		public int PuntoMuelleDe(int jugador) => ciudadPos2[jugador & 7];
		public int EntradaHqDe(int jugador) => ciudadPos[jugador & 7];

		/// <summary>FUN_00433a53(jugador, sitios): valida el campamento de ese jugador contra la lista de celdas candidatas <paramref name="sitios"/> (de otro campamento). Con HQ (tipo 10),
		/// una fábrica (1) y un astillero (3) suyos (dueño original), guarda la entrada del HQ (0x4c83d4) y el punto de agua del primer astillero (0x4c83d6), saca de la lista de
		/// edificios activos de otras zonas los que están a ≤ 14 de otro de su zona, toma de <paramref name="sitios"/> las celdas de su territorio (a la lista de playas),
		/// quita las que ninguna fábrica o astillero alcanza y, con las que quedan, registra el par de muelles de menor costo hacia cada edificio de otra zona si no hay ya
		/// una ruta naval cerca (DAT_004c83d0). Devuelve falso, con su aviso, si no queda playa o ninguna se alcanza.</summary>
		public bool ValidarCampamento(int jugador, ListaCursor<CeldaRef> sitios)
		{
			jugador &= 0xff;
			var fabricas = new ListaCursor<Edificio>();    // local_5c: tipo 1
			var astilleros = new ListaCursor<Edificio>();  // local_4c: tipo 3
			Edificio hq = null;
			foreach (var e in Edificios.ToArray())
			{
				if (e.DuenoOriginal != jugador)
					continue;
				if (e.Tipo == 1) fabricas.AgregarTras(e);
				else if (e.Tipo == 3) astilleros.AgregarTras(e);
				else if (e.Tipo == 10) hq = e;
			}

			if (hq == null || fabricas.Count == 0 || astilleros.Count == 0)
				return true;
			var sitiosEd = new SitiosEdificio(Mundo, (x, y) => 0xff, new byte[Mundo.Ancho * Mundo.Alto]) { Edificios = Edificios };
			var entradaHq = hq.Entrada(Mundo);
			ciudadPos[jugador & 7] = entradaHq;
			astilleros.Primero();
			ciudadPos2[jugador & 7] = astilleros.Elementos[0].PuntoAgua(Mundo);
			var otros = new ListaCursor<Edificio>();       // local_2c
			foreach (var e in Edificios.ToArray())
			{
				if (e.Tipo > 10)
					continue;
				var pos = e.Entrada(Mundo);
				if (!Mundo.Zonas.Misma(pos & 0xff, pos >> 8, entradaHq & 0xff, entradaHq >> 8))
					otros.AgregarTras(e);
			}

			// cada edificio saca de la lista a los que están a ≤ 14 de su centro, en su zona y que no son HQ (con el cursor de la lista, como el exe)
			if (otros.Count != 0)
			{
				var nodo = 0;
				while (nodo != otros.Count)
				{
					var ei = otros.Elementos[nodo];
					var ci = ei.Centro(Mundo);
					otros.Cursor = -1;
					do
					{
						otros.Cursor++;
						while (true)
						{
							if (otros.Cursor == otros.Count) goto fin;
							var ej = otros.Elementos[otros.Cursor];
							var cj = ej.Centro(Mundo);
							if (ReferenceEquals(ej, ei) || ej.Tipo == 10 || !Mundo.Zonas.Misma(ci & 0xff, ci >> 8, cj & 0xff, cj >> 8)
								|| (byte)Mundo.Distancia(ci & 0xff, ci >> 8, cj & 0xff, cj >> 8) > 0xe)
								break;
							otros.Quitar();
						}
					} while (otros.Cursor != otros.Count);
				fin:
					nodo = otros.Elementos.IndexOf(ei) + 1;
					otros.Cursor = nodo;
					if (nodo == otros.Count) break;
				}
			}

			if (otros.Count == 0)
				return true;
			var propias = new ListaCursor<CeldaRef>();     // local_3c: las celdas del territorio del jugador
			sitios.Cursor = 0;
			if (sitios.Count != 0)
			{
				do
				{
					var c = sitios.Elementos[sitios.Cursor];
					if (jugador == (Territorio.Capa(c.Valor & 0xff, c.Valor >> 8) & 0xff))
					{
						propias.AgregarTras(c);
						PlayasGeneradas.Cursor = PlayasGeneradas.Count - 1;   // FUN_0041edd3: al final de la lista de playas
						PlayasGeneradas.AgregarTras(new CeldaRef(c.Valor));
					}

					if (sitios.Cursor != sitios.Count)
						sitios.Cursor++;
				} while (sitios.Cursor != sitios.Count);
			}

			if (propias.Count == 0)
				return AvisoGenerador(AvisoSinPlaya);
			propias.Cursor = 0;
			while (propias.Cursor != propias.Count)
			{
				var c = propias.Elementos[propias.Cursor].Valor;
				if (sitiosEd.AlgunoLlega(fabricas.Elementos, c)) propias.Cursor++;
				else { QuitarPlaya(c); propias.Quitar(); }
			}

			if (propias.Count == 0)
				return AvisoGenerador(AvisoNoLlegaFabrica);
			propias.Cursor = 0;
			while (propias.Cursor != propias.Count)
			{
				var c = propias.Elementos[propias.Cursor].Valor;
				var frente = sitiosEd.FrenteDeMuelle(c);
				if (sitiosEd.AlgunoLlega(astilleros.Elementos, frente)) propias.Cursor++;
				else { QuitarPlaya(c); propias.Quitar(); }
			}

			if (propias.Count == 0)
				return AvisoGenerador(AvisoNoLlegaAstillero);
			otros.Cursor = 0;
			while (otros.Cursor != otros.Count)
			{
				var e = otros.Elementos[otros.Cursor];
				var pos = e.Entrada(Mundo);
				if (sitiosEd.EntradaMasCercanaOtraZona(fabricas.Elementos, pos, out var cerca)
					&& sitiosEd.MejorParDeMuelles(cerca, pos, propias.Elementos.Select(r => (int)r.Valor).ToList(), sitios.Elementos.Select(r => (int)r.Valor).ToList(),
						out var interno, out var externo)
					&& !RutaNavalCerca(jugador, (ushort)interno, (ushort)externo))
					rutasNavales[jugador & 7].Add(((ushort)interno, (ushort)externo));
				otros.Cursor++;
			}

			return true;
		}

		const string AvisoSinPlaya = "Camp %i has no beach on its territory", AvisoNoLlegaFabrica = "Camp %i beaches cannot be reached from factories",
			AvisoNoLlegaAstillero = "Camp %i beaches cannot be reached from shipyards";   // DAT 0x4bbbb0, 0x4bbb7c, 0x4bbb48 (el %i es el campamento)

		bool AvisoGenerador(string texto)
		{
			AvisosGenerador.Add(texto);
			return false;
		}

		// FUN_0041edfe: quita de la lista de playas la celda (desde el primero; el cursor termina donde quedó)
		void QuitarPlaya(ushort celda)
		{
			PlayasGeneradas.Cursor = 0;
			while (PlayasGeneradas.Cursor != PlayasGeneradas.Count)
			{
				if (PlayasGeneradas.Elementos[PlayasGeneradas.Cursor].Valor == celda)
					PlayasGeneradas.Quitar();
				else
					PlayasGeneradas.Cursor++;
			}
		}
	}
}
