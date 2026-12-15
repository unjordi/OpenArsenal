using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Generador;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	public sealed partial class Partida
	{
		/// <summary>FUN_004347d6: coloca los campamentos del generador sobre las playas halladas (FUN_00433986). Sin playas, el aviso «There are no beaches» y 0; si no,
		/// vacía el plan de construcción y las rutas navales de los 8 campamentos (FUN_00410e4b), recalcula las zonas (FUN_00431ced), limpia las orillas de los muelles (FUN_00433e8f), reparte el
		/// territorio (FUN_0040a9d0, 6 anillos) y valida campamentos (FUN_00433a53) uno tras otro, hasta 8, mientras la validación acepte. Al final vacía la lista de sitios
		/// y reparte el territorio otra vez. Devuelve cuántos campamentos válidos quedaron.</summary>
		public int ColocarCampamentos()
		{
			var centros = BuscarRegiones();
			if (centros.Count == 0)
			{
				AvisosGenerador.Add("There are no beaches");
				return 0;
			}

			var sitios = new ListaCursor<CeldaRef>();
			foreach (var (x, y) in centros)
				sitios.AgregarTras(new CeldaRef((ushort)(x | (y << 8))));
			for (var j = 0; j < 8; j++)   // FUN_00410e4b: FUN_00410e01 (el plan de construcción) y FUN_00410e26 (las rutas navales) de cada jugador
			{
				planes[j]?.Clear();
				LimpiarRutasNavales(j);
			}
			Mundo.RecalcularZonas();
			LimpiarOrillasDeMuelles();
			RepartirTerritorio(6);
			var n = 0;
			do
			{
				if (!ValidarCampamento(n, sitios))
					break;
				n++;
			} while (n < 8);
			sitios.Elementos.Clear();
			RepartirTerritorio(6);
			return n;
		}

		/// <summary>Las capas de costes del generador (DAT_004ca1cc y DAT_004ca1d0) que deja FUN_004392c3 en FUN_00434869.</summary>
		public byte[] CosteGenerador { get; private set; }
		public sbyte[] Coste2Generador { get; private set; }

		/// <summary>FUN_00434869: coloca los campamentos (FUN_004347d6); con los 8 (más de 7) aplica las transiciones de relieve (FUN_0043dc09), calcula las capas de
		/// costes (FUN_004392c3), pasa los campamentos a objetos (FUN_00434567) y devuelve 0xff; si no, devuelve cuántos válidos hubo.</summary>
		public int GenerarCampamentos()
		{
			var n = ColocarCampamentos();
			if (n <= 7)
				return n;
			TransicionesDeRelieve();
			CalcularCostesGenerador();
			CampamentosAObjetos();
			return 0xff;
		}

		/// <summary>FUN_004392c3: deja las capas de costes del generador.</summary>
		public void CalcularCostesGenerador()
		{
			Capas.CalcularCostes(Mundo, out var coste, out var coste2);
			(CosteGenerador, Coste2Generador) = (coste, coste2);
		}

		/// <summary>El plan de construcción del jugador (DAT_004c83cc + 0x20·jugador), en orden de alta.</summary>
		public IReadOnlyList<(byte Tipo, byte Variante, ushort Pos)> PlanDe(int jugador) => planes[jugador & 7] ?? new();

		/// <summary>FUN_004108b4(jugador, tipo, variante, celda): agrega al final del plan de construcción del campamento.</summary>
		public void AgregarAlPlan(int jugador, int tipo, int variante, int celda)
		{
			planes[jugador & 7] ??= new();
			planes[jugador & 7].Add(((byte)tipo, (byte)variante, (ushort)celda));
		}

		/// <summary>FUN_00434567: de los campamentos del generador a objetos. Por cada jugador 0–7: sin edificios activos (FUN_00435e52), su registro queda ausente, de CPU y sin
		/// banderas (+0x4b = 0); con ellos, se ordenan por vecindad y por la plantilla de base (FUN_00434230, FUN_0043441a «QHFHEHHUSHHFUEHH»), se vacía lo investigado, el
		/// registro se reinicia (presente, CPU salvo el local, 20000 de finanzas, metal y combustible, sin contactos, sin la bandera 0x10) y cada edificio pasa a su plan
		/// (FUN_004108b4: búnker y rotonda con el tipo de su arma montada o 0x27/0x2a, que además se mata; el resto con variante 0); el HQ crea el campamento y dos unidades de regalo
		/// (tipos 0 y 4) y aplana su área (FUN_00432c2a, Alisado.AplanarArea); los demás edificios se destruyen sin explotar. Al final cola de bajas, plantas y diplomacia.</summary>
		public void CampamentosAObjetos()
		{
			var sitios = new SitiosEdificio(Mundo, (x, y) => 0xff, CosteGenerador ?? new byte[Mundo.Ancho * Mundo.Alto]) { Edificios = Edificios };
			if (Coste2Generador != null)
				sitios.Coste2 = Coste2Generador;
			var local = Humano < 0 ? 0xff : Humano;
			for (var j = 0; j < 8; j++)
			{
				var lista = new ListaCursor<Edificio>();
				if (sitios.RecolectarActivos(lista, j) == 0)
				{
					presente[j] = false;
					cpu[j] = true;
					continue;
				}

				sitios.OrdenarPorVecino(lista);
				sitios.OrdenarPorPlantilla(lista, System.Text.Encoding.ASCII.GetBytes("QHFHEHHUSHHFUEHH\0"));
				System.Array.Clear(investigado, j, 1);
				Registro504[j] &= ~0x10u;
				presente[j] = true;
				Finanzas[j] = Metal[j] = Combustible[j] = 20000;
				cpu[j] = j != local;
				System.Array.Clear(Contacto, j * 8, 8);
				foreach (var e in lista.Elementos.ToArray())
				{
					var celda = e.X | e.Y << 8;
					if (e.Tipo is 6 or 8)
					{
						var variante = e.Encargo;
						var esq = Mundo.Envolver(e.X, e.Y);
						if (Ocupacion.En(esq.X | esq.Y << 8) is IOcupante { EsUnidad: true } arma)
						{
							variante = arma is Quieto qa ? qa.Tipo : UnidadDe(arma)?.Tipo ?? 0xff;
							if ((arma.BanderasObjeto & 0x80000000) == 0)
								MuereArmaMontada(arma, false);
							else
								e.Banderas |= 0x80000000;
						}

						if ((variante & 0xff) == 0xff)
							variante = e.Tipo == 8 ? 0x2a : 0x27;
						AgregarAlPlan(j, e.Tipo, variante, celda);
					}
					else if (e.Tipo != 10)
						AgregarAlPlan(j, e.Tipo, 0, celda);
					else
					{
						e.Banderas |= 0x80000000;
						var ent = e.Entrada(Mundo);
						CrearEdificio(13, j, j, ent & 0xff, ent >> 8);
						RegaloEn(e, 0, e.X + 1, e.Y + 4, 0xc);
						RegaloEn(e, 4, e.X + 2, e.Y + 4, 0xc);
					}

					if ((e.Banderas & 0x80000000) == 0)
						DestruirSinExplotar(e);
					else
					{
						terreno ??= new Logica.Terreno.TerrenoMutable(new MapaMundo(Mundo));
						var c = e.Centro(Mundo);
						Logica.Terreno.Alisado.AplanarArea(terreno, c & 0xff, c >> 8, e.Huella + 4);
					}
				}
			}

			ProcesarCola();
			TickPlantas();
			ReiniciarDiplomacia();
		}

		/// <summary>FUN_0047519f: aplicar en el editor el mapa generado = FUN_00434ffc (tilear lo generado), FUN_004320d1(1, 1) (re-tilear con plantas y muelles) y FUN_0043d5f3 (restaurar el mapa); la bandera DAT_004d6686 es del editor.</summary>
		public void AplicarMapaGenerado()
		{
			TilearGenerado();
			ReTilear(true, true);
			RestaurarMapa();
		}

		/// <summary>Las funciones del Motor que el editor llama por dirección del exe (el delegado Fuera de AccionesEditor); una dirección que no es del generador no hace nada.</summary>
		public int LlamadaDelEditor(uint funcion, int[] args)
		{
			switch (funcion)
			{
				case 0x0047519f: AplicarMapaGenerado(); break;
				case 0x00434ffc: TilearGenerado(); break;
				case 0x004320d1: ReTilear(args.Length > 0 && args[0] != 0, args.Length > 1 && args[1] != 0); break;
				case 0x0043d5f3: RestaurarMapa(); break;
			}

			return 0;
		}
	}
}
