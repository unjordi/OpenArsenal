namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Lo que guardar la partida toca fuera de la interfaz.</summary>
public interface IGuardarPartida
{
	/// <summary>DAT_004d6688: el nombre de la partida abierta ("" = sin nombre).</summary>
	string Nombre { get; }
	/// <summary>DAT_004d6678: 8 editor · 0x20 sin archivo propio.</summary>
	byte Modo { get; }
	/// <summary>DAT_004d342a: los jugadores de la sesión de red.</summary>
	byte JugadoresRed { get; }
	/// <summary>~FUN_00475c10: los bloqueos de versión (avisa ella misma).</summary>
	bool Bloqueado();
	/// <summary>~FUN_0044d0df(1) + ~FUN_0044d189: pedir el guardado a la red (0.4).</summary>
	void PedirGuardadoRed();
	/// <summary>~FUN_00432e95(ruta, editor): el escritor de partida.</summary>
	void Escribir(string ruta, bool editor);
	/// <summary>~FUN_00402e67(ruta, «arsenal2.far»): lo integra al .far.</summary>
	void IntegrarAlFar(string ruta, string far);
	/// <summary>DAT_004d6688 = el nombre de la ficha (FUN_0043f768).</summary>
	void PonerNombre(string nombre);
	/// <summary>DAT_004c8364: el número del mapa del editor, que abre el nombre de la ficha en el editor.</summary>
	uint MapaEditor { get; }
	/// <summary>~FUN_004086ec: reinicia el sistema tras guardar.</summary>
	void Reiniciar();
	/// <summary>DAT_004ca15d: la descripción de la partida que se edita al nombrarla (0x1d caracteres).</summary>
	byte[] Descripcion { get; }
	/// <summary>DAT_004c8ec8: los caracteres permitidos en el nombre.</summary>
	Set256 Permitidos { get; }
	/// <summary>La función del exe en esa dirección (direcciones de 8 dígitos: menciones).</summary>
	System.Action Pantalla(uint funcion);
	/// <summary>PTR_FUN_004bc1a0 / 198 / 19c = la función en esa dirección.</summary>
	void PonerPuntero(uint puntero, uint funcion);
}

/// <summary>Guardar la partida desde la carpeta del juego del HUD (botones 0x2d «Guardar» y 0xdd «Guardar como»).</summary>
public static class Guardar
{
	/// <summary>FUN_00475a6a: con nombre y sin el modo 0x20 del editor, «nombre.gam» (o «nombre.map» en el editor); si no, null.</summary>
	public static string Ruta(IGuardarPartida d) => Ruta(d.Nombre, d.Modo);

	/// <summary>FUN_00475a6a sobre el nombre de la partida (DAT_004d6688) y las opciones (DAT_004d6678).</summary>
	public static string Ruta(string nombre, int modo)
	{
		if (string.IsNullOrEmpty(nombre) || (modo & 8) != 0 && (modo & 0x20) != 0)
			return null;
		return $"{nombre}.{((modo & 8) != 0 ? "map" : "gam")}";
	}

	/// <summary>FUN_00475c69: si la partida abierta tiene ruta (FUN_00475a6a), la escribe (~FUN_00432e95, con el bit del editor) y la
	/// integra al .far (~FUN_00402e67).</summary>
	public static void EscribirAbierta(IGuardarPartida d)
	{
		if (Ruta(d) is not { } ruta)
			return;
		d.Escribir(ruta, (d.Modo & 8) != 0);
		d.IntegrarAlFar(ruta, "arsenal2.far");
	}

	/// <summary>FUN_0043f768(nombre, n): «%u_%02u» con el mapa y el número en el editor (modo &amp; 8), «%02usaved» si no; el número (short) pasa a
	/// 32 bits con signo y se imprime sin él.</summary>
	public static string NombreDeFicha(byte modo, uint mapaEditor, short n) => (modo & 8) != 0 ? $"{mapaEditor}_{(uint)(int)n:00}" : $"{(uint)(int)n:00}saved";

	/// <summary>FUN_0043f857: el nombre de la ficha elegida <paramref name="n"/> (DAT_004bc1a4, FUN_0043f768), escribe la partida abierta
	/// (FUN_00475c69) y reinicia (~FUN_004086ec).</summary>
	public static void GuardarEnFicha(IGuardarPartida d, short n)
	{
		d.PonerNombre(NombreDeFicha(d.Modo, d.MapaEditor, n));
		EscribirAbierta(d);
		d.Reiniciar();
	}

	/// <summary>FUN_00475d26 (Guardar): sin bloqueo de versión; con más de un jugador en red se pide a la red; con nombre se escribe la
	/// abierta (FUN_00475d44: FUN_00475c69 = FUN_00432e95 + FUN_00402e67 al arsenal2.far); si no, se pide el nombre como «Guardar como» (FUN_004756b8).</summary>
	public static void Rapido(Interfaz ui, IGuardarPartida d, ISalidaConFundido s)
	{
		if (d.Bloqueado())
			return;
		if (d.JugadoresRed > 1)
		{
			d.PedirGuardadoRed();
			return;
		}
		if (!string.IsNullOrEmpty(d.Nombre))
		{
			EscribirAbierta(d);
			return;
		}
		Como(ui, d, s);
	}

	/// <summary>FUN_00475cf9 (Guardar como): sin bloqueo de versión, pide la descripción (FUN_004756b8: texto 0x390, id 0x11e, hasta 0x1d)
	/// y al aceptar sigue a <see cref="AlNombrar"/>.</summary>
	public static void Como(Interfaz ui, IGuardarPartida d, ISalidaConFundido s)
	{
		if (d.Bloqueado())
			return;
		Sala.CuadroEntrada.Pedir(ui, d.Descripcion, 0x1d, () => AlNombrar(ui, d, s), 0x390, d.Permitidos, 0x11e);
	}

	/// <summary>FUN_00475ce1: el selector para guardar (~FUN_00440a5d), al elegir escribir la abierta (FUN_00475c69) y al volver
	/// ~FUN_004086ec (FUN_00475cb4).</summary>
	public static void AlNombrar(Interfaz ui, IGuardarPartida d, ISalidaConFundido s) => Programar(ui, d, s, 0x00440a5d, 0x00475c69, 0x004086ec);

	/// <summary>FUN_00475cb4: PTR_FUN_004bc1a0/198/19c = las tres y sale con fundido (FUN_0044144f) hacia ~FUN_00475c99 (el menú con ellas,
	/// ~FUN_00442a4e) dibujando con el tick de la partida (~FUN_0041f223).</summary>
	public static void Programar(Interfaz ui, IGuardarPartida d, ISalidaConFundido s, uint pantalla, uint alElegir, uint alVolver)
	{
		d.PonerPuntero(0x4bc1a0, pantalla);
		d.PonerPuntero(0x4bc198, alElegir);
		d.PonerPuntero(0x4bc19c, alVolver);
		Flujo.SalirConFundido(ui, s, d.Pantalla(0x00475c99), d.Pantalla(0x0041f223));
	}
}
