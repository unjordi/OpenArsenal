using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// EL CABLEADO DE UNA UNIDAD AL NACER y los cruces de ruta por tierra y mar.
	public sealed partial class Partida
	{
		/// <summary>Los ganchos que una unidad necesita de la partida (barrido y disparo de la torreta), para las que se restauran.</summary>
		internal void Cablear(Unidad u)
		{
			u.Reportar = ReporteAtaque;
			u.Rearmar = o => RearmarObjeto(o);
			u.Movil.EdificioDeSalida = () => u.Trabajos.Enlace<Unidades.Edificio>(7);   // FUN_0042db96: el edificio del enlace 7; sin él, 0x244(1)
			u.Movil.MorirSinEdificio = () => Morir(u);
			ArmarFinSalida(u);   // al terminar de salir (FUN_0042db96) también la unidad del archivo que sale de un edificio
			CablearFerry(u);
			u.Barrer = Barrer;
			(u.ATiro, u.RumboA, u.Disparar) = (ATiro, RumboA, u.Tipo == 5 ? DispararDca : u.Tipo is 20 or 3 ? DispararBombero
				: u.Tipo == 13 ? (x, _) => DispararRafaga(x, Logica.Unidades.Rafaga.RocketLauncher, x.Torreta) : DispararTorreta);   // 0x330 del 13 = FUN_0047132e (la ráfaga 0x340 con el rumbo de la torreta +0x70)   // 0x330 del Fire Boat y del Fire Engine = FUN_004732ea
			(u.DispararFija, u.BarrerArtilleria) = (DispararFija, BarrerArtilleria);
			u.UmbralReparacion = () => u.Dueno < 8 ? umbralReparacion[u.Dueno] : 0;
			u.Investigado = t => ((IPartidaFabrica)this).Investigado(u.Dueno, t);
			u.AFrontera = c =>
			{
				if (c == 0x248)
					SalirDelJuego(u);   // el Cart 18 que entra al edificio (FUN_0042da50, tipo 0x12): sale del juego
				else
				{
					fronteraCombate++;
					Infra.Contadores.SubeDe(nameof(FronteraCombate), $"vslot 0x{c:x}");
				}
			};
			u.MismaZona = (a, b) => Mundo.Zonas.Misma(a & 0xff, a >> 8, b & 0xff, b >> 8);
			u.GrupoDe = b => GrupoDe(u.Dueno, b);
			u.CeldaDe = CeldaDe;
			u.AvisoMisil = b => Avisar(0x318, ((IPartidaFabrica)this).DuenoDe(b), 0x14, CeldaDe(b), 0);
			u.PuntuarEvento = (x, cat) => PuntuarObjeto(x.Dueno, x.Movil.Px, x.Movil.Py, cat);
			u.ArmadoDe = o => EsUnidad(o) && Unidad.Armada(Tipo(o));   // 0x8c
			u.CentroDe = CentroObjeto;   // 0xbc: el centro del edificio (también por su Quieto) o la celda
			u.BarrerEstacionado = BarrerEstacionado;
			u.Lanzar = Lanzar;
			u.AvisoObra = AvisarCerca;
			u.HuellaAjena = HuellaAjena;
			u.OcupanteDe = c => Ocupacion.En(c);
			u.Var2De = o => o is Camion cv ? cv.Trabajos.Leer(2) : UnidadDe(o) is { } uv ? uv.Trabajos.Leer(2)
				: o is Quieto qv && VariablesQuietos.TryGetValue(qv.Id, out var vq) && vq.TryGetValue(2, out var v2q) ? v2q   // la plaza que le dio el aeródromo
				: o is Quieto qa && archivoQuietos.TryGetValue(qa.Id, out var av) ? av.Variables.FirstOrDefault(x => x.Clave == 2).Valor : 0;
			u.CeldaObjeto = CeldaDe;
			u.AvisoEnLugar = (id, dueno, vida, lugar) => Avisar(id, dueno, vida, lugar, 0);   // FUN_00442f75: se vea o no la unidad
			u.AcuseOrden = AcuseDe;
			u.SonidoEn = SonarEn;
			u.Voz = (umbral, conjunto) => Decir(u.Dueno, u.Movil.Celda, umbral, conjunto);
			u.TipoObjeto = Tipo;
			u.RumboCeldas = (a, b) => Logica.Unidades.Rumbo.DesdeDelta(DeltaPx(a & 0xff, b & 0xff, Mundo.Ancho), DeltaPx(a >> 8, b >> 8, Mundo.Alto));
			u.VaciarSiNoEsUnidad = c => { if (Ocupacion.En(c) is { } o && !EsUnidad(o)) Ocupacion.Vaciar(c); };
			u.TerrestreDe = o => !EsUnidad(o) || Tipo(o) < 44;          // 0x28
			u.BuscarEdificio = BuscarEdificio;
			u.RutaHasta = (a, b) => Mundo.Zonas.Misma(a & 0xff, a >> 8, b & 0xff, b >> 8) && Mundo.CostoRuta(u.Tipo, a, b, 0xff, out _);   // FUN_0045c3f7
			u.DejarGrupo = () => u.Movil.Banderas = (Movil.Estado)SalirDelGrupo(u.Trabajos, u.Id, (int)u.Movil.Banderas, u.Movil, u);   // 0x25c
			u.IrAReunion = () => IrAReunion(u);
			u.EntrarAlEdificio = b => OpenArsenal.Motor.Unidades.Fabrica.Entrar(u, b, this);
			u.MorirPorSi = Morir;   // 0x244(1) del PT Boat que embiste (PtBoat.cs)
			u.AceptaEnlace5 = (o, radio) => PuedeAtacar(u, o) && Mundo.ATiroPorRuta(u.Tipo, u.Movil.Celda, CeldaDe(o), Datos.Armas.Alcance[u.ArmaActual], radio);
			u.EsCpu = () => u.Dueno < 8 && cpu[u.Dueno];
			u.PuntoDeBase = tierra => u.DuenoOriginal < 8 ? (tierra ? ciudadPos[u.DuenoOriginal] : ciudadPos2[u.DuenoOriginal]) : 0;
			u.MejorCruce = (desde, hasta) => MejorCruce(u.Tipo, u.DuenoOriginal, desde, hasta);
			u.BarrerSuperTank = BarrerSuperTank;
			u.ATiroConArma = ATiroConArma;
			u.DisparoFrontal33c = DisparoFrontal33c;
			u.DispararRafaga = DispararRafaga;
			u.DispararFlak = DispararFlak;
			u.CargarLanzador = CargarLanzador;
			u.UnidadDeEnlace = UnidadDe;
			u.CombustibleDelCampamento = () => u.Dueno < 8 ? Combustible[u.Dueno] : 0;   // 0x118(2)
			u.FinanzasDelCampamento = () => u.Dueno < 8 ? Finanzas[u.Dueno] : 0;   // 0x118(0)
			u.EdificioArdeAliado = o =>   // FUN_004733a2: edificio (0x60), aliado (0xd8 = FUN_004119d2, bit 0 de la diplomacia), +0x32 & 0x180, misma zona
				(o is Quieto { EsUnidad: false } q && EdificiosPorId.TryGetValue(q.Id, out var ed) ? ed : o as Unidades.Edificio) is { } e
				&& u.Dueno < 8 && e.Dueno < 8 && (diplomacia[u.Dueno * 8 + e.Dueno] & 1) != 0 && (e.Banderas >> 16 & 0x180) != 0
				&& Mundo.Zonas.Misma(u.Movil.Celda & 0xff, u.Movil.Celda >> 8, e.X, e.Y);
			if (u.Tipo is 2 or 19)
				u.Movil.PasoReparte = () => PasoReabastecer(u, u);   // FUN_0042df4e: 0x54 → 0x438(sí misma)
			u.CargarTanquero = CargarTanquero;
			u.DescargarTanquero = DescargarTanquero;
			u.PasoReabastecer = PasoReabastecer;
			u.AceptaReabastecer = AceptaReabastecer;
			u.PonerPalabra = PonerPalabra;
			u.Danado = Danado;
			u.ObjetoDe = ObjetoDeRejilla;
			u.BuscarRefineria = BuscarRefineria;
			u.IrARefineria = IrARefineria;
			u.RepostarEnRefineria = RepostarEnRefineria;
			u.EnEspiral = (a, i) =>
			{
				var (cx, cy) = Mundo.Envolver((a.Movil.Celda & 0xff) + Logica.Terreno.Espiral.Celdas[i].X, (a.Movil.Celda >> 8) + Logica.Terreno.Espiral.Celdas[i].Y);
				return Ocupacion.En(cx | cy << 8) is IOcupante o ? o : null;   // FUN_00455e57 (envuelve); 0 o −1 = nada
			};
			u.Enemigo = o => o is IOcupante oc && EnGuerra(u.Dueno, oc.Dueno);   // 0xe0
			u.Avistar = o => AvistarObjeto(u.Dueno, o);
			u.Azar = Azar;
			u.DispararCrucero = (a, b) => { if (a.Tipo == 22) DispararDestructor(a, b); else DispararCrucero(a, b); };
			u.Sonar = Sonar;
			u.BajarTerreno = BajarTerreno;
			u.SalirDeLaSeleccion = a => Sale(a.Id, a);
			u.MarcarTerreno = (x, y, bits) =>   // FUN_00430e46
			{
				var (cx, cy) = Mundo.Envolver(x, y);
				Mundo.PonerCelda(cx, cy, Mundo.Celda(cx, cy) | bits);
			};
			u.CostoRuta = (t, a, b, tope) => Mundo.CostoRuta(t, a, b, tope, out _);
			u.Sumergido = o => EsUnidad(o) && Tipo(o) == 44;   // vslot 0x3c
			u.DispararPopa = (a, b) =>
			{
				DispararDesde(a, b, TorretaPopa, Datos.Barcos.PopaAcorazado[a.Movil.Rumbo]);
				SonidoArma(TorretaPopa, a.Movil.Celda);
			};
			u.MisilAAlcance = (a, b) => (byte)Mundo.Distancia(a.Movil.Celda & 0xff, a.Movil.Celda >> 8, CeldaDe(b) & 0xff, CeldaDe(b) >> 8)
				<= Datos.Armas.Alcance[5];   // 0x498 = FUN_00467c12
			u.BuscarMisil = a => BuscarEnVuelo(a, Datos.Armas.Alcance[5]);
			u.BuscarAire = BuscarEnVuelo;
			u.Lanzamiento = LanzamientoPortaaviones;
			u.DispararMisil = DispararMisilBarco;
			u.SoltarCarga = SoltarCarga;
			if (u.Tipo == 27)
				u.ATiro = ATiroPtBoat;   // 0x168 del PT Boat = FUN_00467723 (PtBoat.cs)
			if (u.Tipo is 21 or 44)   // el submarino: su 0x168 (FUN_004700c4), su torpedo, su barrido y su búsqueda
			{
				u.ATiro = ATiroSubmarino;
				u.DispararTorpedo = DispararTorpedo;
				u.BarrerSubmarino = BarrerSubmarino;
				u.AceptaEnlace5Submarino = (a, o, radio) => EsBarco(o) && Mundo.ATiroPorRuta(0x2c, a.Movil.Celda, CeldaDe(o), Datos.Armas.Alcance[ArmaTorpedo], radio);
				u.SumergidoEn = SumergidoEn;
				u.CambiarSubmarino = CambiarSubmarino;
				u.EnTierra = c => (Ocupacion.Libre(c), Ocupacion.En(c));
			}   // 0x4ac = FUN_00468809 (crucero) / FUN_0046804b (destructor)
			u.CobrarFinanzas = k => ((IPartidaFabrica)this).Cobrar(u.Dueno, Logica.Economia.Recurso.Finanzas, k);
			u.AbonarFinanzas = k => Abonar(u.Dueno, Logica.Economia.Recurso.Finanzas, k);
			u.EfectosObra = EfectosGlobales;
			u.TerritorioAliado = (x, y) => TerritorioAliado(u.Dueno, x, y);
			u.CrearEdificio = CrearEdificio;
			u.PlanCandidatas = c => PlanCandidatas(u.Dueno, c, Finanzas[u.Dueno & 7]);
			u.FuerzaEnemiga = (celda, r) => FuerzaEnemiga(u, celda, r);
			u.HQAsaltable = c => HQAsaltable(u, c);
			u.MorirObra = Morir;
			u.CapturarHQ = (hq, captor) => CambiarDuenoHQ(hq, captor.Dueno);   // 0x2c0 del HQ = FUN_00461d69
			u.EnGuerraCon = d => EnGuerra(u.Dueno, d);
			u.VaciarCelda = Ocupacion.Vaciar;
			u.PonerEnCelda = (c, e) => Ocupacion.Poner(c, e.Objeto);
		}

		// FUN_0040fcd6(dueño, x, y): el dueño de la celda en la rejilla de territorio (DAT_004ca1c8 & 0xff) es otro < 8 y aliado
		// (FUN_004119d2: bit 0 de la matriz de diplomacia)
		bool TerritorioAliado(int dueno, int x, int y)
		{
			if (dueno > 7)
				return false;
			var t = Territorio.Capa(x, y) & 0xff;
			return t != dueno && t < 8 && (diplomacia[dueno * 8 + t] & 1) != 0;
		}

		readonly int[] umbralReparacion = new int[8];

		readonly int[] ciudadPos = new int[8], ciudadPos2 = new int[8];

		readonly List<(int A, int B)>[] rutasNavales = Enumerable.Range(0, 8).Select(_ => new List<(int A, int B)>()).ToArray();

		/// <summary>FUN_0042d4f1: el mejor cruce por mar de una unidad (locomoción <paramref name="tipo"/>) entre las rutas navales del
		/// campamento <paramref name="dueno"/> → (A, B) de la ruta elegida y si se sube por A; los tramos de tierra y de mar se miden con
		/// FUN_0045c3f7 (misma zona y costo &lt; 255; el de mar con la locomoción 0x19 entre los frentes de los muelles, FUN_00467005).</summary>
		public (int A, int B, bool Sentido)? MejorCruce(int tipo, int dueno, int desde, int hasta)
		{
			if (dueno >= 8)
				return null;
			int? Costo(int t, int a, int b) => Mundo.CostoRuta(t, a, b, 0xff, out var c) ? c : null;
			var c = OpenArsenal.Logica.Unidades.Cruce.Mejor(rutasNavales[dueno], desde, hasta,
				(a, b) => Mundo.Zonas.Misma(a & 0xff, a >> 8, b & 0xff, b >> 8),
				(a, b) => Costo(tipo, a, b), (a, b) => Costo(0x19, Muelle(a), Muelle(b)));
			if (c is not { } r)
				return null;
			return r.Sentido ? (r.Subida, r.Bajada, true) : (r.Bajada, r.Subida, false);   // A y B de la ruta, sin importar el sentido
		}

		/// <summary>FUN_00467005: la celda de agua frente a un muelle (envuelta en el mundo); si no es muelle, la misma.</summary>
		int Muelle(int celda)
		{
			int x = celda & 0xff, y = celda >> 8;
			var (fx, fy) = OpenArsenal.Logica.Terreno.Muelle.Frente(Mundo.Celda(x, y) & 0x1ff, x, y);
			(fx, fy) = Mundo.Envolver(fx, fy);
			return fx | fy << 8;
		}
	}
}
