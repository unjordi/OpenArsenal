using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Generador;

namespace OpenArsenal.Motor
{
	public sealed partial class Partida
	{
		/// <summary>Los registros del campamento que muestra el panel del editor (DAT_004c84b8 + 0x54·j + d): +1 CPU, +2 color, +3 nación, +4 comandante,
		/// +0x3c lealtad, +0x3d cautela, +0x3e altruismo, +0x3f umbral de reparación y +0x49 rango del jefe.</summary>
		public byte RegistroDe(int j, int d)
		{
			j &= 7;
			return d switch
			{
				1 => (byte)(cpu[j] ? 1 : 0), 2 => (byte)color[j], 3 => (byte)nacion[j], 4 => (byte)comandante[j], 0x3c => (byte)Diplo.Lealtad(j), 0x3d => (byte)Diplo.Cautela(j),
				0x3e => (byte)altruismo[j], 0x3f => (byte)umbralReparacion[j], 0x49 => (byte)rangoJefe[j], _ => (byte)0,
			};
		}

		/// <summary>El umbral de reparación del campamento (registro +0x3f; la orden de red 3 de FUN_0044dc2e lo lleva del local a la partida).</summary>
		public void FijarUmbralReparacion(int j, byte umbral) => umbralReparacion[j & 7] = umbral;

		/// <summary>FUN_0045ce30 (el comandante del campamento; el retrato del panel).</summary>
		public void FijarComandante(int j, int c) => comandante[j & 7] = (byte)c;

		/// <summary>DAT_004c84b9 (el byte +1: Auto Player): el campamento lo juega la CPU.</summary>
		public void FijarCpu(int j, bool cpuJuega) => cpu[j & 7] = cpuJuega;

		/// <summary>La vslot 0x2c0 del HQ (FUN_00461d69) con el campamento local como captor (Ctrl+C sobre el HQ de otro campamento).</summary>
		public void CambiarDuenoDelHq(Unidades.Edificio hq, int captor) => CambiarDuenoHQ(hq, captor);

		/// <summary>FUN_00475162 (el contador 0x6a del panel): el byte +0x49, el rango del jefe, también en la diplomacia de la CPU.</summary>
		public void FijarRangoJefe(int j, int r)
		{
			rangoJefe[j & 7] = (byte)r;
			Diplo.FijarRango(j, r);
		}

		/// <summary>El nombre de la ciudad del campamento (el campo «City Name» del panel; el escritor del exe guarda 18 caracteres).</summary>
		public string CiudadDeCampamento(int j) => ciudadJefe[j & 7] ?? "";

		public void FijarCiudad(int j, string nombre) => ciudadJefe[j & 7] = nombre.Length > 17 ? nombre[..17] : nombre;

		/// <summary>La pantalla del generador de campamentos (FUN_0043bbcb, «Make Camps»): corre <see cref="Canalizacion.ConCampamentos"/> sobre esta partida con el
		/// tamaño de los campamentos (DAT_004bbe70) y devuelve las líneas de progreso de su ventana de eco.</summary>
		public List<string> HacerCampamentos(int tamano, int hasta = int.MaxValue)
		{
			var p = new PasosEnPartida(this, tamano) { Limite = hasta };
			Canalizacion.ConCampamentos(p);
			return p.Lineas;
		}

		/// <summary>FUN_0043ba52 (el botón «Remake Camps»): <see cref="Canalizacion.RehacerCampamentos"/> sobre esta partida con el tamaño de los campamentos.</summary>
		public List<string> RehacerCampamentos(int tamano)
		{
			var p = new PasosEnPartida(this, tamano);
			Canalizacion.RehacerCampamentos(p);
			return p.Lineas;
		}

		/// <summary>FUN_0043be6a («Save 'mapsave.pcx'»): la banda de cada celda (FUN_004320b1) como imagen de 8 bits con la paleta de las bandas.</summary>
		public byte[] ImagenDeBandas()
		{
			var bandas = new byte[Mundo.Ancho * Mundo.Alto];
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
					bandas[y * Mundo.Ancho + x] = (byte)Logica.Terreno.TerrenoMutable.Banda(Mundo.Celda(x, y) & 0xff);
			return Pcx.Escribir(bandas, Mundo.Ancho, Mundo.Alto, Pcx.PaletaDeBandas());
		}

		/// <summary>FUN_0043bf8a (la parte del cargador de «mapload.pcx» que cambia la rejilla; FUN_0043b6e7(0, ancho, alto, 0x32, 1) la vuelve nueva): un escenario vacío del
		/// tamaño de la imagen con cada celda en el tile de su banda (valor % 8), sin edificios, unidades, plantas ni efectos y los campamentos sin ciudad.</summary>
		public Escenario EscenarioDeImagen(byte[] pcx)
		{
			var (ancho, alto, px) = Pcx.Leer(pcx);
			var e = EscenarioEnBlanco(ancho, alto, Mundo.Clima);
			e.Celda = px.Select(v => (ushort)Pcx.TileDeBanda[v % 8]).ToArray();
			return e;
		}

		/// <summary>FUN_0043b6e7(semilla, ancho, alto, …) sobre un escenario nuevo: del tamaño dado, con la rejilla a cero, sin edificios, unidades, plantas ni efectos y los
		/// campamentos sin ciudad (los jugadores y la diplomacia son los de esta partida). La cabecera queda como la deja FUN_0043b6e7: la semilla (+0), el ancho y el alto, el
		/// byte +0xc (campamentos) a cero y el byte +0xe (DAT_004ca11e) el dado; el clima (+0xd) es el de la partida nueva, y el resto (textos) el de esta.</summary>
		public Escenario EscenarioEnBlanco(int ancho, int alto, int clima, uint semilla = 0, byte byte11e = 0x32)
		{
			var e = ComoEscenario();
			(e.Ancho, e.Alto, e.Clima) = (ancho, alto, clima);
			e.Bytes24[0] = 0;
			e.Bytes24[1] = (byte)clima;
			e.Bytes24[2] = byte11e;
			e.PunteroRejilla = semilla;
			e.Celda = new ushort[ancho * alto];
			e.Edificios.Clear();
			e.Unidades.Clear();
			e.Arboles.Clear();
			e.Efectos = System.Array.Empty<byte[]>();
			e.Misiles = System.Array.Empty<byte[]>();
			e.IdsObjeto = new uint[ancho * alto];
			foreach (var j in e.Jugadores)
			{
				j.CiudadPos = j.CiudadPos2 = 0xffff;
				j.Plan.Clear();
				j.Lista2.Clear();
			}

			return e;
		}

		/// <summary>FUN_0043b924(desdeAlturas, playas) con el relieve que dejaron sus caminantes (FUN_00434cd5 lo pasa a tiles).</summary>
		public List<string> GenerarMapaCompleto(bool desdeAlturas, bool playas, Relieve relieve)
		{
			var p = new PasosEnPartida(this, 2, relieve);
			Canalizacion.Mapa(p, desdeAlturas, playas);
			return p.Lineas;
		}

		/// <summary>FUN_0043b924(0, playas) sobre esta partida: el generador de mapas completo desde la rejilla (tilear, ríos, minas, plataformas, montañas, llanuras, rocas y
		/// bosque); devuelve sus líneas de progreso; con <paramref name="pasos"/> corre solo esos pasos y anota los demás (las pruebas diferenciales de las líneas de progreso).</summary>
		public List<string> GenerarMapaCompleto(bool playas, int pasos = int.MaxValue)
		{
			var p = new PasosEnPartida(this, 2) { Limite = pasos };
			Canalizacion.Mapa(p, false, playas);
			return p.Lineas;
		}

		/// <summary>Quien ejecuta los pasos de la canalización del generador sobre una Partida: cada dirección del exe es su método. La pantalla (ratón, captura) no
		/// aplica.</summary>
		sealed class PasosEnPartida : IPasosGenerador
		{
			readonly Partida p;
			readonly int tamano;
			readonly Relieve relieve;
			public readonly List<string> Lineas = new();
			public PasosEnPartida(Partida p, int tamano, Relieve relieve = null) => (this.p, this.tamano, this.relieve) = (p, tamano, relieve);

			/// <summary>Pruebas diferenciales: cuántos pasos corre (sin contar el ratón, 0x44696f y 0x446959); el resto no hace nada.</summary>
			public int Limite = int.MaxValue;
			int corridos;

			public int Llamar(uint f, params int[] a)
			{
				if (f is not (0x0044696f or 0x00446959) && corridos++ >= Limite)
					return 0;
				switch (f)
				{
					case 0x00434cd5: relieve.AlturasATiles(); break;
					case 0x0043597f: p.LimpiarGenerador(); break;
					case 0x00434ffc: p.TilearGenerado(); break;
					case 0x004320d1: p.ReTilear(a[0] != 0, a[1] != 0); break;
					case 0x00431ced: p.Mundo.RecalcularZonas(); break;
					case 0x0043d5f3: p.RestaurarMapa(); break;
					case 0x0043cca5: p.CrearRio(); break;
					case 0x0043d05d: p.TrazarRios(true); break;
					case 0x004373b0: p.ConvertirCostas(); break;
					case 0x0046115e: p.InvestigarTodo(); break;
					case 0x00435ecd: p.MinasDelGenerador(); break;
					case 0x00436118: p.HundirPlataformas(); break;
					case 0x0043e4ac: p.AgregarRecursos(); break;
					case 0x0043e295: p.AplanarLlanuras(); break;
					case 0x0043e5aa: p.SembrarRocas(); break;
					case 0x00472a3f: p.PlantarBosque(); break;
					case 0x0043d8bb: p.DibujarMuelles(); break;
					case 0x004393f4: return p.GenerarCampamentosDelGenerador(tamano, 24, new[] { 0xffff, 0xffff, 0xffff, 0xffff, 0xffff, 0xffff, 0xffff, 0xffff });
					case 0x0043a722: p.OptimizarCampamentosDelGenerador(24); break;
				}

				return 0;   // 0x44696f / 0x446959: el ratón de la pantalla
			}

			public void Eco(string texto)
			{
				if (texto != null)
					Lineas.Add(texto);
			}

			public void Captura(int archivo, byte[] bandas, int ancho, int alto) { }
		}

		/// <summary>FUN_0043a722: optimiza los edificios de los ocho campamentos (<see cref="PlanificadorCampamento.OptimizarCampamentos"/>) con lo que la partida ya tiene.</summary>
		public void OptimizarCampamentosDelGenerador(int radio, bool transiciones = true)
		{
			var n = Mundo.Ancho * Mundo.Alto;
			var sitios = new SitiosEdificio(Mundo, (x, y) => Territorio.Capa(x, y) & 0xff, new byte[n]) { Coste2 = new sbyte[n] };
			sitios.UsarLista(ListaGlobal);
			for (var k = 0; k < 8; k++)
			{
				sitios.PuntosCampamento[k] = 0xffff;
				sitios.EntradaBase[k] = -1;
			}

			PlanificadorCampamento.OptimizarCampamentos(Mundo, sitios, radio, transiciones ? TransicionesDeRelieve : () => { }, pp =>
			{
				pp.ActivarSinId = ActivarSinId;
				pp.DesmontarEdificio = DesmontarEdificio;
			}, DesmontarEdificio, ActivarSinId, RepartirTerritorio);
		}
	}
}
