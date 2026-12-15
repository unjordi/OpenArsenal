using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor;
using OpenArsenal.Motor.Unidades;
using Recuadro_ = OpenArsenal.Logica.Interfaz.Recuadro;

namespace OpenArsenal.Presentacion.SeleccionDelJugador
{
	/// <summary>Un objeto de la Partida visto por la selección y el cursor (ISeleccionable): su tipo, dueño y banderas salen del ocupante; la
	/// marca de selección y el grupo son de la presentación.</summary>
	public sealed class ObjetoPartida : ISeleccionable
	{
		// vslot 0x2c medida en el exe (CursorPorClaseTests): falso en barcos, aviones en vuelo y submarinos (unidades) y en los edificios 3, 5 y 11
		static readonly HashSet<int> NoEnTierraUnidad = new(Enumerable.Range(19, 10).Concat(new[] { 44 }).Concat(Enumerable.Range(45, 10)));
		static readonly HashSet<int> NoEnTierraEdificio = new() { 3, 5, 11 };

		public readonly IOcupante Ocupante;
		readonly Edificio edificio;
		readonly Unidad unidad;
		readonly Avion avion;
		readonly Partida partida;
		readonly System.Func<IOcupante, ObjetoPartida> de;

		/// <summary>Vslot 0x198: rearma el recuadro con lo suyo (lo pone quien aloja el menú).</summary>
		public System.Action AlRearmar;

		public ObjetoPartida(IOcupante o, Edificio e, Unidad u = null, Partida p = null, System.Func<IOcupante, ObjetoPartida> de = null)
		{
			partida = p;
			this.de = de;
			Ocupante = o;
			avion = o as Avion;
			edificio = e;
			unidad = u;
		}

		public Edificio Edificio => edificio;
		public Unidad Cuerpo => unidad;
		public int Id => Ocupante switch { Movil m => (int)m.IdObjeto, Avion a => (int)a.Id, Quieto q => (int)q.Id, _ => 0 };
		public uint Banderas30 => (uint)Ocupante.BanderasObjeto;
		/// <summary>Vslot 0x344 = FUN_004195cd: vida bajo el umbral de reparación del dueño (la celda «servicio» del menú de grupo).</summary>
		public bool NecesitaServicio => unidad?.NecesitaReparar() ?? (avion != null && partida != null && partida.NecesitaRepararAvion(avion));
		/// <summary>Edificio, vslot 0x1a4 = FUN_0040f354: ya tiene grupo de reunión (el del mismo dueño en su celda).</summary>
		public bool ConPuntoReunion => edificio != null && partida?.GrupoDeReunion(edificio) != null;
		/// <summary>Transporte (FUN_00419028 / FUN_00419040): los de la lista de adentro con el enlace 7 a él, en su orden.</summary>
		public IReadOnlyList<ISeleccionable> Pasajeros => unidad == null || partida == null || de == null
			? System.Array.Empty<ISeleccionable>()
			: partida.Adentro.Where(x => x.Trabajos.Enlace<object>(7) is { } e && (ReferenceEquals(e, unidad) || ReferenceEquals(e, unidad.Movil)))
				.Select(x => (ISeleccionable)de(x.Movil)).Where(x => x != null).ToList();
		/// <summary>FUN_00456b92 («Keep» del editor): +0x30 ^= 0x80000000.</summary>
		public void AlternarConservar() => partida?.AlternarBanderas(Ocupante, 0x80000000);
		/// <summary>+0x32: el tercer byte de +0x30 (la celda de patrulla mira su bit 4).</summary>
		public byte Banderas32 => (byte)(Banderas30 >> 16);
		/// <summary>+0x31 &amp; 0x20: guía de su grupo.</summary>
		public bool Guia => (Banderas30 & 0x2000) != 0;
		/// <summary>Vslot 0x50: puede patrullar (Motor.Datos.Vslots.UnidadPatrulla, medida en el exe: 4, 21, 29, 44 y 45).</summary>
		public int TrabajoActual => unidad?.Trabajos.Actual ?? edificio?.Trabajos.Actual ?? 0;
		public int? VariableSi(int n) => (unidad?.Trabajos ?? edificio?.Trabajos) is { } t && t.TryLeer(n, out var v) ? v : null;
		public bool PuedePatrullar => EsUnidad && Tipo < Motor.Datos.Vslots.UnidadPatrulla.Length && Motor.Datos.Vslots.UnidadPatrulla[Tipo] == 1;
		/// <summary>Vslot 0x8c: tiene vida (las unidades con cuerpo en el Motor).</summary>
		/// <summary>Vslot 0x40: «Destroy it!» en el recuadro de la unidad.</summary>
		/// <summary>Vslot 0xd0: el nombre propio de la unidad o el avión (+0x28 en la lista de nombres de la nacionalidad de su dueño).</summary>
		public string NombreUnidad => (unidad, avion) switch
		{
			({ } u, _) => partida?.NombrePropio(u.Dueno, u.Nombre) ?? "",
			(_, { } a) => partida?.NombrePropio(a.Dueno, a.Nombre) ?? "",
			_ => "",
		};
		/// <summary>+0x1e: su rango (la experiencia ofensiva).</summary>
		public byte Rango => (byte)(unidad != null ? unidad.Xp.NivelOf : avion != null ? avion.NivelOf : 0);
		public bool Destruible => EsUnidad && LineasRecuadro.Destruibles.Contains(Tipo);
		public bool TieneVida => (unidad != null || avion != null) && LineasRecuadro.ConVida.Contains(Tipo);
		public void Recuadro() => AlRearmar?.Invoke();

		/// <summary>FUN_004185c7 (+0x30 &amp; 1): los campos del DeviceFocus de la unidad seleccionada (FUN_00418798): pantalla (+0xa, +0xc), vida +0x26,
		/// combustible +0x52, máximos de la tabla (0x4b91ee, 0x4b91ea), dueño +0x1c, rango +0x1e y marcas +0x51; sin cuerpo en el Motor, nada.</summary>
		public Vista.Enfoque? Enfoque()
		{
			if (unidad != null)
				return new Vista.Enfoque(unidad.Movil.Px, unidad.Movil.Py, unidad.Vida, unidad.Movil.Combustible, unidad.VidaMax,
					Motor.Datos.Unidades.CostoCombustible[unidad.Tipo], unidad.Dueno, unidad.Xp.NivelOf, unidad.Xp.NivelDef);
			if (avion != null)
				return new Vista.Enfoque(avion.Px, avion.Py, avion.Vida, avion.Combustible, Motor.Datos.Unidades.VidaMax[avion.Tipo],
					Motor.Datos.Unidades.CostoCombustible[avion.Tipo], avion.Dueno, avion.NivelOf, avion.NivelDef);
			return null;
		}

		/// <summary>Quien dibuja el cuadro del alcance (x, y en px, arma): la presentación de Godot (vslot 0x304 → FUN_0041844f).</summary>
		public static System.Action<int, int, int> AlMostrarAlcance;

		/// <summary>Vslot 0x304 (FUN_00418593 en las unidades, que el recuadro llama en su renglón de armas): con arma (0xb0) y su 0x8c verdadera, el cuadro del alcance
		/// en su punto (+0x10, +0x12).</summary>
		public void MostrarAlcance()
		{
			if (!EsUnidad || Tipo < 0 || Tipo >= Motor.Datos.Unidades.Arma.Length)
				return;
			var arma = Motor.Datos.Unidades.Arma[Tipo];
			if (unidad != null && Motor.Unidades.Unidad.Estacionado(Tipo))   // vslot 0x304 del avión posado = FUN_004038d8, desde la base de su 0x4ac
			{
				// la base portaaviones del exe da una dirección de memoria como punto (Vista.Alcance.BasePortaaviones): sin cuadro
				if (unidad.BaseDelPosado() is Edificio b && partida != null
				    && Vista.Alcance.DePosado(arma, new Vista.Alcance.BaseEdificio(b.X, b.Y, b.Huella), partida.Mundo.Ancho * 24, partida.Mundo.Alto * 24) is { } q)
					AlMostrarAlcance?.Invoke(q.X, q.Y, q.Arma);
				return;
			}

			var (px, py) = Ocupante switch { Movil m => (m.Px, m.Py), Avion a => ((int)a.Px, (int)a.Py), _ => (0, 0) };
			var muestra = Tipo < Motor.Datos.Vslots.UnidadMuestraAlcance.Length && Motor.Datos.Vslots.UnidadMuestraAlcance[Tipo] != 0;
			if (Vista.Alcance.DeUnidad(arma, muestra, px, py) is { } p)
				AlMostrarAlcance?.Invoke(p.X, p.Y, arma);
		}
		public bool Constructor => Constructores.De(EsUnidad, Tipo);

		// vslots 0x7c (produce), 0x80 (cantidades) y 0x84 (punto de reunión) por tipo de edificio, de las vtables del exe
		public bool Produce => VslotEdificio(Motor.Datos.Vslots.EdificioProduce);
		public bool ConCantidad => VslotEdificio(Motor.Datos.Vslots.EdificioCantidades);
		public bool ConReunion => VslotEdificio(Motor.Datos.Vslots.EdificioRepara);
		bool VslotEdificio(int[] tabla) => edificio != null && edificio.Tipo < tabla.Length && tabla[edificio.Tipo] == 1;
		public byte Encargo => edificio == null ? (byte)0xff : (byte)edificio.Encargo;
		/// <summary>+0x49: la cantidad elegida de un edificio que produce y los civiles de una casa.</summary>
		public byte Cantidad => edificio == null ? (byte)0
			: edificio.Tipo == 0 && partida?.Casas.Find(c => c.Id == edificio.Id) is { } casa ? (byte)casa.Productor.Civiles   // en el Motor los civiles viven en el productor de la casa
			: (byte)edificio.Cantidad;
		/// <summary>Vslot 0x1d4: la variable n de la unidad o del edificio (edificio: 9 = pasos que faltan, 10 = total de la producción;
		/// unidad: 0x1d = la espera del jeep antes de patrullar).</summary>
		public int Variable(int n) => (unidad?.Trabajos ?? edificio?.Trabajos)?.Leer(n) ?? 0;
		public bool PuedeProducir(int tipo) => edificio != null && partida != null && partida.PuedeFabricarTipo(edificio.Dueno, tipo);
		/// <summary>Vslot 0x19c = FUN_00456a7c: en un edificio (vslot 0x24 falsa), el tipo que ya produce se manda como 0xff (cancelar); el
		/// comando 2 se ejecuta en el acto con su receptor (FUN_00456abf).</summary>
		public void Encargar(int tipo)
		{
			if (edificio == null)
				return;
			if ((byte)tipo == (byte)edificio.Encargo)
				tipo = 0xff;
			partida.OrdenEncargo(edificio, tipo);
		}
		public void PonerCantidad(int n)
		{
			if (edificio != null)
				partida.OrdenCantidad(edificio, n);
		}

		/// <summary>Los renglones del recuadro (vslots 0x358 blindaje, 0x360 experiencia, 0x364 impactos, 0x368/0x36c/0x370 armas) sobre las piezas
		/// medidas de Logica.Interfaz.Recuadro; sin cuerpo de unidad en el Motor, nada.</summary>
		public string Linea(int vslot)
		{
			Logica.Unidades.Experiencia xp = unidad?.Xp ?? avion?.Xp;
			var vida = unidad?.Vida ?? avion?.Vida ?? 0;
			var vidaMax = unidad != null ? unidad.VidaMax : avion != null ? Motor.Datos.Unidades.VidaMax[avion.Tipo] : 0;
			var tipo = Tipo;
			var posado = Ocupante is Quieto { EsUnidad: true } && tipo is >= 29 and <= 38;
			if (xp == null && !posado)
				return null;
			switch (vslot)
			{
				case 0x360 when xp != null: /* FUN_004199e9 */ return Recuadro_.Info(xp.XpDef, xp.UmbralDef, 0, 0)[0];
				case 0x358 when xp != null: /* FUN_00419ba4 */ return Recuadro_.Info(0, 0, xp.Blindaje, xp.BonoBlindaje)[1];
				case 0x364 when xp != null && TieneVida: /* FUN_00419a57 */ return Recuadro_.LineaImpactos(true, xp.XpOf, xp.Fuerza, xp.NivelOf);
			}

			if (vslot is not (0x368 or 0x36c or 0x370))
				return null;
			if (LineasRecuadro.Arma(vslot, tipo, (int)Banderas30, avion != null ? avion.Carga : 0) is not var (etiqueta, arma))
				return null;
			var r = Motor.Datos.Armas.Registro[arma];
			var danio = r[8] | r[9] << 8;
			// FUN_00419c9d (la etiqueta de tierra y mar) y FUN_00419c33 (daño y bono)
			return Recuadro_.LineaArma(etiqueta, danio, xp?.BonoOfensivo(danio) ?? 0);
		}

		public int Tipo => Ocupante switch { Movil m => m.Tipo, Avion a => a.Tipo, Quieto q => q.Tipo, _ => -1 };
		byte grupoSinPartida = GruposDeControl.Ninguno;
		/// <summary>+0x50: el grupo de control, que vive en la Partida (<see cref="Partida.GrupoDeControl"/>) para que lo guarde y lo cargue.</summary>
		public byte Grupo
		{
			get => partida == null ? grupoSinPartida : partida.GrupoDeControl.TryGetValue((uint)Id, out var g) ? g : GruposDeControl.Ninguno;
			set
			{
				if (partida == null) grupoSinPartida = value;
				else if (value == GruposDeControl.Ninguno) partida.GrupoDeControl.Remove((uint)Id);
				else partida.GrupoDeControl[(uint)Id] = value;
			}
		}
		public bool Marcada { get; set; }
		public byte Dueno => (byte)Ocupante.Dueno;
		public bool EsUnidad => Ocupante.EsUnidad;
		public bool EsEdificio => !Ocupante.EsUnidad;
		/// <summary>+0x32 &amp; 8.</summary>
		public bool Disparando => (Ocupante.BanderasObjeto >> 16 & 8) != 0;
		public bool EnTierra => EsUnidad ? !NoEnTierraUnidad.Contains(Tipo) : !NoEnTierraEdificio.Contains(Tipo);
		/// <summary>Vslot 0x16c(1): en edificios FUN_0040bd21 (vida +0x26 menor que la máxima de la tabla); en lo demás FUN_004288ce (falso).</summary>
		public bool NecesitaReparar => edificio != null && edificio.Vida < Motor.Datos.Edificios.VidaMax[edificio.Tipo];
	}

	/// <summary>Lo que el cursor del mapa lee de la Partida (IMapaCursor) y del jugador (IContextoCursor).</summary>
	public sealed class CursorPartida : IMapaCursor, IContextoCursor
	{
		readonly Partida partida;
		readonly Dictionary<IOcupante, ObjetoPartida> objetos = new();
		/// <summary>El edificio de un objeto quieto, también de los creados después de abrir la partida (la obra del bulldozer).</summary>
		Edificio EdificioDe(Quieto q) => partida.EdificiosPorId.TryGetValue(q.Id, out var e) && e.Objeto == q ? e : null;

		public bool Shift { get; set; }

		/// <summary>Vslot 0x198 de un objeto del jugador: quien aloja el recuadro lo abre.</summary>
		public System.Action<ObjetoPartida> Rearmar;

		public CursorPartida(Partida p)
		{
			partida = p;
		}

		public byte Local => (byte)(partida.JugadorLocal == -2 ? partida.Humano : partida.JugadorLocal);

		public bool Guerra(int dueno) => partida.EnGuerra(dueno, Local);

		static int IdDe(IOcupante o) => o switch { Movil m => (int)m.IdObjeto, Avion a => (int)a.Id, Quieto q => (int)q.Id, _ => 0 };

		/// <summary>El objeto de un id del Motor (unidad o edificio), o nada si ya no existe.</summary>
		public ObjetoPartida PorId(uint id) =>
			partida.Objetos.TryGetValue(id, out var o) ? De(o) : null;

		/// <summary>El objeto del Motor que salió (Unidad, Avion, Quieto o Edificio) como lo ve la selección.</summary>
		public ObjetoPartida DeObjeto(object o) => o switch
		{
			Unidad u => De(u.Movil),
			Edificio e => e.Objeto == null ? null : De(e.Objeto),
			IOcupante c => De(c),
			_ => null,
		};

		public ObjetoPartida De(IOcupante o)
		{
			if (o == null)
				return null;
			if (!objetos.TryGetValue(o, out var w))
				objetos[o] = w = new ObjetoPartida(o, o is Quieto q ? EdificioDe(q) : null,
					o.EsUnidad ? partida.Cuerpo((uint)IdDe(o)) : null, partida, De);
			var objeto = w;
			w.AlRearmar ??= () => Rearmar?.Invoke(objeto);
			return w;
		}

		int IMapaCursor.Palabra(int x, int y) => partida.Mundo.Celda(x, y);

		public ISeleccionable Ocupante(int x, int y) => De(partida.Ocupacion.En(x | y << 8) as IOcupante);

		/// <summary>Conjunto 0x4c8d18: el paso del sumergido (tipo 44).</summary>
		public bool AguaProfunda(int tile) => partida.Mundo.PasableTile(44, tile);

		public ISeleccionable Sumergido(int x, int y) => De(partida.Sumergidos.OfType<Movil>().FirstOrDefault(m => m.Celda == (x | y << 8)));

		public int PuntoReunion(ISeleccionable o) => partida.Edificios.FirstOrDefault(e => e.Objeto == ((ObjetoPartida)o).Ocupante)?.PuntoSalida(partida.Mundo) ?? 0;

		public bool MismaZona(int a, int b) => (byte)partida.Mundo.Zonas.Cruda(a & 0xff, a >> 8) == (byte)partida.Mundo.Zonas.Cruda(b & 0xff, b >> 8);

		public void SobreObjeto(ISeleccionable o, ref byte cursor, ulong posibles, ref ulong elegidas) =>
			CursorPorClase.SobreObjeto(o, this, ref cursor, posibles, ref elegidas);
	}
}
