using System;
using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Logica.Puntuacion;

namespace OpenArsenal.Motor
{
	/// <summary>Fin de partida: el conteo de cada campamento, la carrera del local, el libro de récords y el perfil.</summary>
	public sealed partial class Partida
	{
		/// <summary>0x4c835a &amp; 0x40: al terminar se sale del juego; topa el total de la carrera en 49999.</summary>
		public bool SalirAlTerminar;

		/// <summary>Los eventos del registro de j (DAT_004d4200 + j·0x10) con sus puntos (FUN_00462683 escalado por su nivel, FUN_004627d4).</summary>
		public IEnumerable<ConteoFin.Entrada> EntradasFin(int j) =>
			EventosPuntos[j].Select(e => new ConteoFin.Entrada(e.Cat, e.Sub, e.Victima, Tablas.Escalar(e.Nivel, PuntosBase(e.Cat, e.Sub)), e.Nivel));

		/// <summary>El conteo de la pantalla de fin para j (Logica.Puntuacion.ConteoFin): sus eventos ordenados (subtipo de unidad
		/// FUN_0041830c) y el bono que decide quien lo muestra.</summary>
		public ConteoFin Conteo(int j, Func<int> bono) => new(ConteoFin.Ordenar(EntradasFin(j), j), j, bono);

		/// <summary>Lo que el cuaderno del fin lee del registro de j (DAT_004c84b8 + j·0x54 y DAT_004c8758 + j·0x68): presente (+0), nación (+3),
		/// comandante (+4), nombre (+0x15), rango del jefe (+0x49), ideología (+0x4a), nivel de la partida, territorio (contador DAT_004c876c),
		/// puntos (+0x18), color (+2), la ciudad, si cayó (FUN_00410f89: +0x4c &amp; 4) y si ganó (FUN_00410fbf: todos los activos son sus aliados).</summary>
		public readonly record struct RegistroFin(bool Presente, int Nacion, int Comandante, string Nombre, int Rango, int Ideologia, int Nivel,
			int Territorio, int Total, int Color, string Ciudad, bool Derrotado, bool Gano);

		public RegistroFin RegistroDeFin(int j) => new(presente[j], nacion[j], comandante[j], nombreJefe[j], rangoJefe[j], Diplo.Ideologia(j), Nivel[j],
			Territorio.Cuenta(j), Puntos[j], color[j], ciudadJefe[j], (Registro504[j] >> 2 & 1) != 0, TodosAliados(j));

		/// <summary>FUN_0046399c: ¿j cuenta como ganador? Todos los activos son sus aliados (FUN_00410fbf) y no es el local en una partida reanudada
		/// (DAT_004c835b &amp; 2).</summary>
		public bool CuentaComoGanador(int j) => PantallaFin.CuentaComoGanador(TodosAliados(j), j == JugadorLocalEfectivo, PartidaReanudada);

		/// <summary>FUN_00463ad6 (al abrir el cuaderno, por cada presente): su nivel pasa a ser el medio de la partida (7 el local con la opción de nivel) y sus
		/// puntos, la suma de sus eventos; al local que no cuenta como ganador se le quita el pendiente y a quien sí, se le suma su territorio por el nivel.</summary>
		public void ResumenDelFin(int j)
		{
			var local = j == JugadorLocalEfectivo;
			Nivel[j] = ConteoFin.NivelMedio(EntradasFin(j), local && OpcionNivelLocal);
			var total = EntradasFin(j).Sum(e => (short)e.Puntos);
			if (CuentaComoGanador(j))
				total += BonoDelFin(j);
			else if (local)
				total -= PuntosPendientes;
			Puntos[j] = total;
		}

		/// <summary>FUN_00463f16, fase 2 del conteo: a quien cuenta como ganador, su territorio por el nivel (FUN_004627d4); al local que no, menos el pendiente.</summary>
		public int BonoDelFin(int j) => CuentaComoGanador(j) ? Tablas.Escalar(Nivel[j], Territorio.Cuenta(j)) : j == JugadorLocalEfectivo ? -PuntosPendientes : 0;

		/// <summary>FUN_004631be: ícono, mini-marca y rótulo de una fila del conteo (cat, subtipo).</summary>
		public static (int Icono, int Marca, int Texto) PiezaDeFila(int cat, int sub) => ConteoFin.Pieza(cat, sub);

		/// <summary>FUN_0041830c: subtipo de unidad con que se agrupa la fila.</summary>
		public static int SubtipoDeFila(int sub) => ConteoFin.SubUnidad(sub);

		/// <summary>FUN_004655e1 → FUN_00465523 → FUN_004654a5: la carrera del local al terminar, con sus puntos (registro +0x18) y los segundos
		/// de juego (FUN_0046260c): anula la partida con más de 100 puntos por segundo (FUN_0045d75b), reputación, total, grado
		/// (FUN_004625b9) y estrellas (FUN_004625d0), citación (FUN_0045d667) o reproche (FUN_0045d6c5), degradación (FUN_00465185),
		/// rango (FUN_00462588) y prisión (FUN_004651b3). Devuelve los documentos que se muestran en orden y los puntos que valen para la
		/// carrera (de ellos el grado y las estrellas de los documentos). El título moral (FUN_004625a2) lo fija quien graba el perfil
		/// (<see cref="Carrera.Titulo"/> de la reputación final).</summary>
		public List<string> CerrarCarrera(Carrera.Estado perfil, string nombre, DateTime ahoraLocal, out int puntosFinales) =>
			Carrera.FinDePartida(perfil, Puntos[JugadorLocalEfectivo], SegundosDeJuego, nombre, SalirAlTerminar, out puntosFinales, ahoraLocal);

		/// <summary>FUN_0046523b del local con la plantilla de su rango (tabla 0x4c3b4c ya expandida, FUN_004653ba) y el nombre nuevo de su base
		/// de nombres (~FUN_0044331a).</summary>
		public List<(int Tipo, int NivelOf, int NivelDef, int Nombre)> VeteranosDelLocal(int rango)
		{
			var r = Math.Clamp(rango, 0, Datos.EjercitoRango.Tipos.Length - 1);
			var b = baseNombres[JugadorLocalEfectivo & 7];
			return GuardarVeteranos(rango, Datos.EjercitoRango.NivelDef[r], Datos.EjercitoRango.NivelOf[r],
				Datos.EjercitoRango.Tipos[r].Select(t => ((int)t, 1)), Nombres?.Total(b) ?? 0, () => Nombres?.Sacar(b, Azar) ?? 0);
		}

		/// <summary>FUN_0045d777 (al cargar el perfil): quita las citaciones con más de 100 puntos por segundo, resta su suma (u32) del total
		/// y recalcula el rango; devuelve si hay que grabar el perfil (FUN_0045cfe8) y las quitadas (las líneas de removed.txt).</summary>
		public static (bool Grabar, List<(int Puntos, int Segundos, string Ciudad)> Quitadas) PurgarPerfil(Carrera.Estado perfil)
		{
			var q = perfil.Purgar(Tablas.RangoDe);
			return (Carrera.Estado.Graba(q), q);
		}

		/// <summary>FUN_0045cfe8: el .apf que se escribe.</summary>
		public static byte[] EscribirPerfil(PerfilApf perfil) => perfil.Escribir();

		/// <summary>FUN_0045d2a1: nombre del perfil nuevo: el jugador truncado a 23, "%s%02u.apf" con la cuenta de "&lt;jugador&gt;??.apf"
		/// (más de 99: 0).</summary>
		public static string NombrePerfilNuevo(string jugador, Func<string, int> cuantos) => PerfilApf.NombreNuevo(jugador, cuantos);

		/// <summary>FUN_0046523b (FUN_0045cf51 vacía la lista, FUN_004651f3 la apila): los veteranos del local al salir: por cada par (tipo,
		/// cantidad) de la plantilla de su rango (tabla 0x4c3b4c), entre sus unidades de la lista de tierra en orden, la de mayor nivel
		/// ofensivo + defensivo sobre los mínimos (se retira, 0x240); su nombre, o uno nuevo (~FUN_0044331a) si no hay o no es de la nación.</summary>
		public List<(int Tipo, int NivelOf, int NivelDef, int Nombre)> GuardarVeteranos(int rango, int nivelDef, int nivelOf,
			IEnumerable<(int Tipo, int Cantidad)> pares, int totalNombres, Func<int> nombreNuevo)
		{
			var local = JugadorLocalEfectivo;
			var vivos = Tierra.Select(o => o is Motor.Unidades.Quieto { EsUnidad: true } q ? CuerpoDe(q) : UnidadDe(o)).Where(u => u != null && u.Dueno == local).ToList();
			return Logica.Unidades.EjercitoInicial.GuardarVeteranos(rango, pares, nivelDef, nivelOf, vivos, u => u.Tipo, u => u.Xp.NivelOf,
				u => u.Xp.NivelDef, u => u.Nombre, totalNombres, nombreNuevo);
		}

		readonly Logica.Interfaz.BolsaSonidos bolsaBlup = new();   // DAT_004d4280

		/// <summary>FUN_004647b0 (el {blup} de los documentos): el sonido 0x16–0x1d de la bolsa sin repetición (se rellena al vaciarse),
		/// sacado con el rand() del CRT (~FUN_00411515 con ~FUN_00471bd9; ~FUN_0040f723 lo quita). Lo toca la presentación (~FUN_0046b202).</summary>
		public int SonidoBlup() => bolsaBlup.Siguiente(Crt);

		/// <summary>FUN_0045dffe: el formato de la fecha de los documentos según el idioma (DAT_004d3600).</summary>
		public static string FormatoFecha(int idioma) => Carrera.FormatoFecha((Carrera.Idioma)idioma);

		/// <summary>FUN_0045d8e5: frame del banco de medallas del galón del rango.</summary>
		public static int GalonDe(int rango) => MaquetaDocumento.Galon(rango);

		// ── flujo del fin y de la salida (los pasos que agenda cada función; códigos en Logica.Puntuacion.FlujoFin) ──

		/// <summary>FUN_00465757: con algún campamento con puntos abre el cuaderno (1); si no, sigue a la salida (2).</summary>
		public int[] InicioDelFin() => FlujoFin.Inicio(Puntos);

		/// <summary>FUN_0046542b (entradas intermedias FUN_00465444, FUN_0046545c, FUN_0046545e, FUN_00465471, FUN_00465473, FUN_00465484,
		/// cuerpo común FUN_00465490): veteranos con la salida marcada, suma los segundos de juego al perfil (0x4d40c4) y lo graba, destino
		/// (salir · sala · campaña · menú) o, con puesto en el libro, el libro antes.</summary>
		public int[] SalidaDelFin(PerfilApf perfil, bool saliendo, bool partidaDeRed, bool campania, int puestoLibro)
		{
			if (perfil != null)
				perfil.Acumulado += (uint)SegundosDeJuego;
			return FlujoFin.Salida(saliendo, SalirAlTerminar, partidaDeRed, campania, puestoLibro);
		}

		/// <summary>FUN_0040872d (entradas FUN_00408732, FUN_0040873c, FUN_00408742, FUN_0040874c): si el local no ganó (~FUN_00410fbf), la
		/// fecha de prisión no lo impide (~FUN_0045cf95) y el escenario tiene nombre, "Restart this game?"; si no, el menú principal.</summary>
		// medido igual al exe (docs/diferenciales.tsv): FUN_00408756, FUN_0040875d, FUN_00408762, FUN_00408767, FUN_0040876d (entradas del menú del fin)
		public static int[] MenuDelFin(bool gano, bool fechaLoImpide, bool escenarioConNombre) => FlujoFin.Menu(gano, fechaLoImpide, escenarioConNombre);

		/// <summary>FUN_004410fc: fin de una partida de campaña.</summary>
		public int[] CampaniaDelFin(bool gano, int bitsCampania, bool sinSiguiente, bool hayAgf, bool hayAsf) =>
			FlujoFin.Campania(gano, SalirAlTerminar, bitsCampania, sinSiguiente, hayAgf, hayAsf);

		/// <summary>FUN_004410d8 (entradas FUN_004410d1, FUN_004410df): empezar el escenario de campaña cargado.</summary>
		// medido igual al exe (docs/diferenciales.tsv): FUN_004410e9, FUN_004410ee (sus entradas)
		public static int[] EmpezarDeCampania(bool documentoPendiente) => FlujoFin.EmpezarDeCampania(documentoPendiente);

		/// <summary>FUN_00408713 (interior: FUN_00408718 carga con ~FUN_00433008, FUN_0040871d, FUN_00408727): recargar y empezar.</summary>
		public static int[] CargarYEmpezar(bool cargo) => FlujoFin.CargarYEmpezar(cargo);

		/// <summary>FUN_004084a0: carga la partida elegida en el selector; si no cargó, error fatal (28); si cargó, arranca.</summary>
		public static int[] CargarPartidaElegida(bool cargo) => FlujoFin.CargarPartidaElegida(cargo);

		/// <summary>FUN_00465714: el cuaderno terminó; ya saltado sigue a FUN_004656fd, si no lo salta y espera una tecla.</summary>
		public static int[] CuadernoTerminado(bool saltado) => FlujoFin.CuadernoTerminado(saltado);

		/// <summary>FUN_00408709: arranca la partida y pone la pantalla de partida sin agendarla (campaña nueva).</summary>
		public static int[] EmpezarYa() => FlujoFin.EmpezarYa();

		/// <summary>FUN_0045d869 (al arrancar): el perfil en curso en blanco, «New Player» / «AMERICAN».</summary>
		public static PerfilApf PerfilInicial() => PerfilApf.Inicial();

		/// <summary>FUN_00475822: "¿salir del juego?" (24).</summary>
		public static int[] PreguntarSalir() => FlujoFin.PreguntarSalir();

		/// <summary>FUN_004414aa: los créditos (25).</summary>
		public static int[] Creditos() => FlujoFin.Creditos();

		/// <summary>FUN_004414b6 (entradas FUN_004414bd, FUN_004414c2, FUN_004414cd y FUN_004414dd): tecla de los diálogos del menú.</summary>
		// medido igual al exe (docs/diferenciales.tsv): FUN_004414e4 (entrada de la tecla)
		public static int[] TeclaDialogo(int estado, bool hayBoton, int banderas) => FlujoFin.Tecla(estado, hayBoton, banderas);
	}
}
