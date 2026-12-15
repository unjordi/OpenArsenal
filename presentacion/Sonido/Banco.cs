namespace OpenArsenal.Presentacion.Sonido;

/// <summary>Un banco de sonidos (DAT_004d4488: capacidad +0x20, ranuras +0x24 = DAT_004d44ac). Cada ranura guarda una entrada de un .sbk tal
/// cual: prioridad (+0), largo en pares (+1), nombre (+5, 24 B) y datos (+0x1d).</summary>
public sealed class BancoSonidos
{
	public byte[][] Ranuras { get; private set; } = System.Array.Empty<byte[]>();

	/// <summary>El nombre del banco (+0, hasta 31 caracteres): lo pone <see cref="Dimensionar"/> y lo borra <see cref="Vaciar"/>.</summary>
	public string NombreBanco { get; private set; } = "";

	public BancoSonidos(int capacidad, string nombre = "") => Dimensionar(capacidad, nombre);

	/// <summary>FUN_0044385f: vacía el banco (FUN_0040991d), fija la capacidad (+0x20) y el nombre (+0, copiado con tope de 0x20 B con su cero) y
	/// pide la matriz de ranuras (+0x24), todas vacías.</summary>
	public void Dimensionar(int capacidad, string nombre)
	{
		Vaciar();
		NombreBanco = nombre.Length > 31 ? nombre[..31] : nombre;
		Ranuras = new byte[capacidad][];
	}

	/// <summary>FUN_0046f470 sobre los bytes del .sbk (u32 cuántos; por sonido u32 tamaño y la entrada): con <paramref name="esperados"/> y
	/// otra cuenta no carga nada (0); si no caben desde <paramref name="desde"/>, error fatal «Bank OVERFLOW» (FUN_00471e47); libera las
	/// ranuras y las llena en orden; devuelve cuántos.</summary>
	public int Cargar(byte[] sbk, string nombre, int desde, int? esperados)
	{
		int n = System.BitConverter.ToInt32(sbk, 0);
		if (esperados != null && n != esperados) return 0;
		if (Ranuras.Length < desde + n) throw new System.InvalidOperationException($"Bank OVERFLOW {nombre}");
		for (int i = desde; i < desde + n; i++) Ranuras[i] = null;
		int p = 4;
		for (int i = desde; i < desde + n; i++)
		{
			int tam = System.BitConverter.ToInt32(sbk, p);
			Ranuras[i] = sbk[(p + 4)..(p + 4 + tam)];
			p += 4 + tam;
		}
		return n;
	}

	/// <summary>FUN_0046b757: un banco del juego desde la ranura 0; si falta, error fatal «File missing».</summary>
	public int CargarJuego(byte[] sbk, string nombre)
	{
		if (sbk == null) throw new System.InvalidOperationException($"File missing {nombre}");
		return Cargar(sbk, nombre, 0, null);
	}

	/// <summary>FUN_0046b7ac sin la salida (FUN_0046b829, DirectSound, la da Godot), sobre el banco de <see cref="DelJuego"/>: primero
	/// vacía los canales del mezclador (memset de 0x2c × 9 desde DAT_004d44b0; NOTA DEL REMAKE: la novena entrada, DAT_004d4610, no se
	/// modela, como en <see cref="Mezclador.Desvanecer"/>), luego menus.sbk desde 0 (FUN_0046b757), sound01.sbk desde 0x44 y la voz
	/// speech.&lt;lengua&gt; desde 100 (FUN_0046b76f, la lengua de FUN_0045932c); cada uno con error fatal si falta o no cabe.
	/// <paramref name="leer"/> da los bytes de un archivo o null.</summary>
	public void Arrancar(Mezclador mezclador, System.Func<string, byte[]> leer, string sufijoLengua)
	{
		foreach (var c in mezclador.Canales) c.Limpiar();
		CargarJuego(leer("menus.sbk"), "menus.sbk");
		CargarObligatorio(leer, "sound01.sbk", 0x44);
		CargarObligatorio(leer, "speech." + sufijoLengua, 100);
	}

	/// <summary>FUN_004086ec (empezar una partida), la carga de sonidos: game.sbk desde la ranura 6 del banco (FUN_0046f470 con fatal: si falta,
	/// «File missing»); sustituye las de menus.sbk desde la 6 y deja las anteriores. Devuelve cuántos.</summary>
	public int CargarPartida(byte[] sbk) => Cargar(sbk ?? throw new System.InvalidOperationException("File missing game.sbk"), "game.sbk", 6, null);

	/// <summary>El banco del juego DAT_004d4488 como lo deja FUN_0044385f: 500 ranuras vacías.</summary>
	public static BancoSonidos DelJuego() => new BancoSonidos(500);

	void CargarObligatorio(System.Func<string, byte[]> leer, string nombre, int desde)
	{
		var sbk = leer(nombre);
		if (sbk == null) throw new System.InvalidOperationException($"File missing {nombre}");
		Cargar(sbk, nombre, desde, null);
	}

	/// <summary>FUN_0040991d: el nombre queda vacío (+0 = 0); libera las ranuras y la matriz y deja la capacidad (+0x20) y la matriz (+0x24) en 0:
	/// una carga posterior sin <see cref="Dimensionar"/> no cabe («Bank OVERFLOW»), como en el exe.</summary>
	public void Vaciar()
	{
		NombreBanco = "";
		Ranuras = System.Array.Empty<byte[]>();
	}

	/// <summary>El sonido de una ranura para el mezclador.</summary>
	public SonidoSbk Sonido(ushort id)
	{
		var e = Ranuras[id];
		return new SonidoSbk { Prioridad = e[0], Largo = System.BitConverter.ToInt32(e, 1), Datos = e[0x1d..] };
	}

	/// <summary>El nombre de una ranura (+5, hasta 24 B).</summary>
	public string Nombre(ushort id)
	{
		var e = Ranuras[id];
		int k = System.Array.IndexOf(e, (byte)0, 5, 24);
		return System.Text.Encoding.Latin1.GetString(e, 5, (k < 0 ? 29 : k) - 5);
	}
}
