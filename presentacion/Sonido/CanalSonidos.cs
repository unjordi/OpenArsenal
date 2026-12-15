using System.Collections.Generic;
using OpenArsenal.Motor;

namespace OpenArsenal.Presentacion.Sonido;

/// <summary>Lo que el Motor pide sonar (<see cref="Partida.SonidosDelTick"/>) llega al mezclador del exe en el orden y con los volúmenes del
/// exe: FUN_0047b19e (sonido en una celda: estéreo FUN_0047b05d al volumen de los efectos, FUN_0046b0c1 con sus banderas), FUN_0046b1ca (el
/// fuego de un edificio y la voz de una unidad, con el estéreo de su celda; la voz con el enfriamiento como espera) y FUN_0046b1e6 (el acuse
/// de orden: el volumen de los efectos en los dos lados). Enlaza además la cercanía de una celda a la vista (FUN_0047affc) y la aceptación
/// del mezclador, de la que depende el enfriamiento de las voces (DAT_004c8e7a). NOTA DEL REMAKE: el Motor no tiene vista ni mezclador; la
/// vista del jugador local la da <see cref="Vista"/>.</summary>
public sealed class CanalSonidos
{
	readonly Mezclador mezclador;
	/// <summary>El mezclador al que van los sonidos (y la cola de voces de los avisos).</summary>
	public Mezclador Mezclador => mezclador;
	readonly BancoSonidos banco;
	/// <summary>Los ids que el Motor pidió y el banco no tiene (el exe leería una entrada nula: no ocurre con sus bancos cargados).</summary>
	public readonly SortedSet<int> SinBanco = new();
	readonly Dictionary<string, ushort> idDeClip = new();
	Partida partida;
	int hechos;

	/// <summary>NOTA DEL REMAKE: los avisos que el exe calla por estar a la vista («Housing complete», «Truck available»…) se miden con las columnas de
	/// su pantalla de 640 px; con las de una ventana grande casi todo el mapa cuenta como a la vista y no se dirían nunca.</summary>
	public const int ColumnasAvisos = 640 / 0x18;

	/// <summary>Los globales de la cámara del exe (la vista del jugador local); el que maneja la partida los actualiza cada cuadro.</summary>
	public VistaSonido Vista = new();

	/// <summary>Los clips de speech.&lt;lengua&gt; por su nombre (+5 de la entrada del banco, sin el código de la lengua; desde la ranura
	/// 100): el Motor saca del conjunto de la unidad el nombre de speech.eng; con nombres repetidos manda la primera ranura.</summary>
	public CanalSonidos(Mezclador mezclador, BancoSonidos banco)
	{
		this.mezclador = mezclador;
		this.banco = banco;
		for (int i = 100; i < banco.Ranuras.Length; i++)
			if (banco.Ranuras[i] != null)
			{
				var n = banco.Nombre((ushort)i);
				idDeClip.TryAdd(n.Length > 3 && n[2] == ' ' ? n[3..] : n, (ushort)i);   // el nombre de la entrada lleva el código de la lengua: «en bull gen1»
			}
	}

	/// <summary>Cuántos sonidos pidió el Motor y cuántos aceptó el mezclador (para la QA en vivo), y lo mismo por clase de sonido
	/// (<see cref="Partida.Sonido.Clase"/>: 0 lugar, 1 voz, 2 acuse de orden, 3 fuego).</summary>
	public int Pedidos, Aceptados;
	public readonly int[] PedidosPorClase = new int[4], AceptadosPorClase = new int[4];

	/// <summary>FUN_0046b1e6(id, volumen, espera, banderas): el acuse de orden suena con el mismo volumen en los dos lados.</summary>
	public static bool Acuse(Mezclador m, ushort id, byte volumen, ushort espera, byte banderas) => m.Reproducir(id, volumen, volumen, espera, banderas);

	/// <summary>FUN_0046b1ca(id, izquierdo, derecho, espera, banderas): un sonido con sus dos volúmenes (el fuego de un edificio, la voz).</summary>
	public static bool Directo(Mezclador m, ushort id, byte izq, byte der, ushort espera, byte banderas) => m.Reproducir(id, izq, der, espera, banderas);

	/// <summary>FUN_0040b97c (vslot 0x2e0 del edificio, lo llama el menú de producción): el operario acusa SOLO al jugador local
	/// (Logica.Voz.Acuses.Edificio); un id al azar del conjunto suena a VolumenVoz (FUN_0046b234, rand() del CRT de la partida).
	/// Devuelve el id elegido o −1.</summary>
	public int AcuseDeEdificio(int dueno, int tipo, bool produciendo, int pagados, int pasos) =>
		dueno != partida.Local ? -1 : Conjunto(Logica.Voz.Acuses.Edificio(tipo, produciendo, pagados, pasos));

	/// <summary>FUN_00461e5a (vslot 0x2e0 del HQ): al ordenar la investigación <paramref name="investigacion"/> acusa el científico, solo al
	/// jugador local (Logica.Voz.Acuses.Investigacion).</summary>
	public int AcuseDeInvestigacion(int dueno, int investigacion) =>
		dueno != partida.Local ? -1 : Conjunto(Logica.Voz.Acuses.Investigacion(investigacion));

	int Conjunto(int[] ids) => ids == null ? -1 : mezclador.ReproducirDeConjunto(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(ids, i => (ushort)i)), mezclador.VolumenVoz, partida.Crt);

	/// <summary>Si el clip del conjunto de una unidad existe en el banco de voces.</summary>
	public bool Conoce(string clip) => idDeClip.ContainsKey(clip);

	/// <summary>Enlaza la partida: cercanía a la vista, aceptación del mezclador y orden de los sonidos.</summary>
	public void Enlazar(Partida p)
	{
		partida = p;
		hechos = 0;
		p.CercaniaVista = celda => VozUnidad.Cercania(celda, Vista);
		p.CercaniaAvisos = celda => VozUnidad.Cercania(celda, Vista, ColumnasAvisos);
		p.AceptaSonido = s =>
		{
			var l = p.SonidosDelTick;
			while (hechos < l.Count - 1)   // lo pedido antes de esta voz suena antes: ocupa su canal
				Sonar(l[hechos++]);
			hechos = l.Count;
			return Sonar(s);
		};
		p.AntesDeLimpiarSonidos = Vaciar;   // los sonidos que pidió una orden entre dos ticks suenan antes de que el tick vacíe la lista
		var antes = p.AlEmpezarTick;
		p.AlEmpezarTick = () =>
		{
			hechos = 0;
			antes?.Invoke();
		};
	}

	/// <summary>Suena lo que el tick pidió y aún no sonó (los que no tienen respuesta para el Motor: el exe también los manda en su
	/// punto, y su canal cuenta para lo que venga después).</summary>
	public void Vaciar()
	{
		var l = partida.SonidosDelTick;
		while (hechos < l.Count)
			Sonar(l[hechos++]);
	}

	/// <summary>Una llamada del exe al mezclador; devuelve si lo aceptó.</summary>
	bool Sonar(Partida.Sonido s)
	{
		Pedidos++;
		PedidosPorClase[s.Clase & 3]++;
		var ok = Reproducir(s);
		if (ok)
		{
			Aceptados++;
			AceptadosPorClase[s.Clase & 3]++;
		}

		return ok;
	}

	public System.Action<string> Diagnostico;

	bool Reproducir(Partida.Sonido s)
	{
		if (s.Clase is 0 or 3 && (s.Id <= 0 || s.Id >= banco.Ranuras.Length || banco.Ranuras[s.Id] == null))
		{
			if (s.Id > 0) SinBanco.Add(s.Id);
			return false;
		}
		switch (s.Clase)
		{
			case 0:
			case 3:
				{
					var (izq, der) = Estereo(s.Lugar);
					return s.Clase == 3 ? Directo(mezclador, (ushort)s.Id, (byte)izq, (byte)der, 0, (byte)s.Extra)
						: mezclador.Reproducir((ushort)s.Id, (byte)izq, (byte)der, 0, (byte)s.Extra);
				}
			case 1:
				{
					if (!idDeClip.TryGetValue(s.Clip, out var id)) return false;
					var (izq, der) = Estereo(s.Lugar);
					return mezclador.Reproducir(id, (byte)izq, (byte)der, (ushort)s.Espera, 0);
				}
			default:
				{
					if (!idDeClip.TryGetValue(s.Clip, out var id)) { Diagnostico?.Invoke($"acuse «{s.Clip}»: sin id en el banco"); return false; }
					var okAcuse = Acuse(mezclador, id, mezclador.VolumenEfectos, (ushort)s.Espera, 0);
					Diagnostico?.Invoke($"acuse «{s.Clip}» id {id} vol {mezclador.VolumenEfectos} espera {s.Espera}: {(okAcuse ? "aceptado" : "rechazado por el mezclador")}; canales {string.Join(",", System.Linq.Enumerable.Select(mezclador.Canales, c => c.Id + "/" + c.Prioridad))}");
					return okAcuse;
				}
		}
	}

	(int Izq, int Der) Estereo(int lugar)
	{
		var v = Vista;
		return Presentacion.Vista.Estereo.Volumen(lugar, mezclador.VolumenEfectos, v.Ancho, v.Alto, v.Fila0, v.Columna0, v.Columna1, v.Filas, v.Tercio,
			v.Radio2, v.PorDefecto);
	}
}
