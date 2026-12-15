namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Los valores de la configuración que cambian las acciones de opciones y lo que esas acciones hacen fuera de la presentación
/// (FRONTERA: el disco, la red y el audio del sistema).</summary>
public interface IOpcionesSonido
{
	/// <summary>DAT_004d35fd: la velocidad del juego (0–4).</summary>
	byte Velocidad { get; set; }
	/// <summary>DAT_004c835a: las opciones de la partida (0x80 = jugar con rangos).</summary>
	ushort OpcionesPartida { get; set; }
	/// <summary>DAT_004d35ff: banderas de sonido y vista.</summary>
	byte Sonido { get; set; }
	/// <summary>DAT_004d3601.</summary>
	byte Opciones3601 { get; set; }
	/// <summary>DAT_004d3602 / DAT_004d3603: volúmenes de las líneas 0 y 1 del mezclador de Windows.</summary>
	byte VolumenLinea0 { get; set; }
	byte VolumenLinea1 { get; set; }
	/// <summary>DAT_004d3646: el volumen de la música (la rocola).</summary>
	byte VolumenMusica { get; set; }
	/// <summary>~FUN_004599ac: graba la configuración en el disco.</summary>
	void Guardar();
	/// <summary>DAT_004d3649: el umbral de reparación (0, 0x19, 0x32, 0x4b).</summary>
	byte Reparacion { get; set; }
	/// <summary>DAT_004d673c: la vista en perspectiva.</summary>
	bool Perspectiva { get; set; }
	/// <summary>~FUN_00475c46: la versión bloquea la opción (FRONTERA: licencia).</summary>
	bool Bloqueado { get; }
	/// <summary>FUN_0044dab4: el comando 0x18 con la velocidad (DAT_004d35fd); su receptor es FUN_0044db1b.</summary>
	void EnviarVelocidad();
	/// <summary>FUN_0044db89: el comando 0x27 con los servicios a aliados (DAT_004d3601 &amp; 0x20); su receptor es FUN_0044dbad.</summary>
	void EnviarServicios();
	/// <summary>FUN_0044dc2e: el comando 0x25 con el campamento local y el umbral de reparación; su receptor es FUN_0044dc56.</summary>
	void EnviarReparacion();
	/// <summary>DAT_004ca494 = 0: el minimapa vuelve a pintarse desde la primera fila.</summary>
	void ReiniciarMinimapa();
	/// <summary>~FUN_00445d7e: el volumen de una línea del mezclador de Windows.</summary>
	void LineaWindows(byte linea, byte volumen);
	/// <summary>El volumen del canal de la rocola (DAT_004d4610, el noveno de FUN_0046b6f8, fuera de los ocho del mezclador).</summary>
	void VolumenRocola(int volumen);
	/// <summary>~FUN_0046adf1: detiene la rocola.</summary>
	void DetenerRocola();
}

/// <summary>Las acciones de los controles de opciones del HUD y del teclado de la partida.</summary>
public static class Opciones
{
	/// <summary>FUN_00474df5: la velocidad sube (hasta 4) o baja (hasta 0); si cambia, graba y la envía (FUN_0044dab4).</summary>
	public static void Velocidad(IOpcionesSonido d, bool subir)
	{
		if (subir) { if (d.Velocidad > 3) return; d.Velocidad++; }
		else { if (d.Velocidad == 0) return; d.Velocidad--; }
		d.Guardar();
		d.EnviarVelocidad();
	}

	/// <summary>FUN_00474e27: alterna el bit 1 de las banderas de sonido; el interruptor 0x1b de la carpeta 0x32 se hunde (0x60) si queda
	/// encendido o se levanta (0x64) si no; graba.</summary>
	public static void AlternarSonido(Interfaz ui, IOpcionesSonido d)
	{
		d.Sonido ^= 1;
		var w = ui.BuscarClave(0x32, 0x1b);
		if (w != null)
		{
			if ((d.Sonido & 1) == 0) w.Levantar(); else w.Hundir();
		}
		d.Guardar();
	}

	/// <summary>FUN_00474f43: alterna el bit 0x20 de DAT_004d3601 (servicios a aliados), lo envía y graba.</summary>
	public static void Alternar3601(IOpcionesSonido d)
	{
		d.Opciones3601 ^= 0x20;
		d.EnviarServicios();
		d.Guardar();
	}

	/// <summary>FUN_00409648: jugar con rangos: enciende o apaga el bit 0x80 de DAT_004c835a y el 0x10 de DAT_004d3601, y graba.</summary>
	public static void Rangos(IOpcionesSonido d, bool encender)
	{
		if (!encender)
		{
			d.OpcionesPartida &= 0xff7f;
			d.Opciones3601 &= 0xef;
		}
		else
		{
			d.OpcionesPartida |= 0x80;
			d.Opciones3601 |= 0x10;
		}
		d.Guardar();
	}

	/// <summary>FUN_00474ddc: la velocidad del radio pulsado (su id − 0x4c); graba y la envía (FUN_0044dab4).</summary>
	public static void VelocidadDesdeRadio(IOpcionesSonido d, ushort idRadio)
	{
		d.Velocidad = (byte)(idRadio - 0x4c);
		d.Guardar();
		d.EnviarVelocidad();
	}

	/// <summary>FUN_00474e57: sin bloqueo de versión, la perspectiva se apaga (el exe la pone en 0 antes de mirarla), el interruptor 0x408 de la
	/// carpeta 0xc2 se levanta, se quita el bit 0x10 de las banderas, se graba y avisa con el texto 0x40e (FUN_0047583d).</summary>
	public static void Perspectiva(Interfaz ui, IOpcionesSonido d)
	{
		if (d.Bloqueado) return;
		d.Perspectiva = false;
		ui.BuscarClave(0xc2, 0x408)?.Levantar();
		d.Sonido &= 0xef;
		d.Guardar();
		OkPanel.Aviso(ui, System.Text.Encoding.Latin1.GetBytes(ui.Texto(0x40e)), null);
	}

	/// <summary>FUN_00474ecf: alterna el bit 2 de DAT_004d3601, hunde o levanta el interruptor 0x2ee de la carpeta 0x29, deja en la lista de
	/// mensajes y al historial de textos «texto 0x2ee ON» en verde u «OFF» en rojo (FUN_0047206e, FUN_00443064) y graba.</summary>
	public static void Alternar3601Bit2(Interfaz ui, IOpcionesSonido d, ushort sinCelda)
	{
		d.Opciones3601 ^= 2;
		var w = ui.BuscarClave(0x29, 0x2ee);
		bool on = (d.Opciones3601 & 2) != 0;
		if (w != null) { if (on) w.Hundir(); else w.Levantar(); }
		var texto = ui.Historial.Agregar($"{ui.Texto(0x2ee)} {(on ? "ON" : "OFF")}");
		Hud.AgregarMensaje(ui, texto, on ? ui.Verde : ui.Rojo, sinCelda);
		d.Guardar();
	}

	/// <summary>Lo que FUN_0044db1b (receptor del comando 0x18) hace en la interfaz, tras FUN_0044dad1 (la velocidad, en la partida): el
	/// aviso «texto 0x24b texto 0x24c + velocidad» en azul DAT_004d3cb8 (FUN_00471eea, FUN_00443064) y la vslot 0xec del radio
	/// 0x24c + DAT_004d35fd de la carpeta 0x33.</summary>
	public static void VelocidadRecibida(Interfaz ui, byte velocidad, byte velocidadConfig, ushort sinCelda)
	{
		Hud.AgregarMensaje(ui, $"{ui.Texto(0x24b)} {ui.Texto((ushort)(0x24c + velocidad))}", ui.Azul, sinCelda);
		ui.BuscarClave(0x33, (uint)(0x24c + velocidadConfig))?.Elegir();
	}

	/// <summary>Lo que FUN_0044dbad (receptor del comando 0x27) hace en la interfaz, tras poner DAT_004c835a &amp; 0x800 (servicios a aliados,
	/// en la partida): el interruptor 0x406 de la carpeta 0x29 se hunde (0x60) si quedan encendidos o se levanta (0x64), y el aviso
	/// «texto 0x406 ON» en verde DAT_004d39ac u «OFF» en rojo DAT_004d3fc8 va a la lista de mensajes y al historial (FUN_0047206e,
	/// FUN_00443064).</summary>
	public static void ServiciosRecibidos(Interfaz ui, bool encendidos, ushort sinCelda)
	{
		var w = ui.BuscarClave(0x29, 0x406);
		if (w != null) { if (encendidos) w.Hundir(); else w.Levantar(); }
		var texto = ui.Historial.Agregar($"{ui.Texto(0x406)} {(encendidos ? "ON" : "OFF")}");
		Hud.AgregarMensaje(ui, texto, encendidos ? ui.Verde : ui.Rojo, sinCelda);
	}

	/// <summary>FUN_00474fab: sin bloqueo de versión, el umbral de reparación del radio pulsado (0x3f5 → 0, 0x3f6 → 0x19, 0x3f8 → 0x32,
	/// 0x3f9 → 0x4b, otro lo deja), lo envía (FUN_0044dc2e) y graba.</summary>
	public static void Reparacion(IOpcionesSonido d, ushort idRadio)
	{
		if (d.Bloqueado) return;
		switch (idRadio)
		{
			case 0x3f5: d.Reparacion = 0; break;
			case 0x3f6: d.Reparacion = 0x19; break;
			case 0x3f8: d.Reparacion = 0x32; break;
			case 0x3f9: d.Reparacion = 0x4b; break;
		}
		d.EnviarReparacion();
		d.Guardar();
	}

	/// <summary>FUN_0047522b: el volumen de los efectos (DAT_004d3648), el sonido 0x3a de prueba (FUN_0046b21a) y el de los canales 0–6.</summary>
	public static void VolumenEfectos(Sonido.Mezclador m, int v)
	{
		m.VolumenEfectos = (byte)v;
		m.ReproducirEfecto(0x3a);
		m.Volumen(0, 6, v);
	}

	/// <summary>FUN_00443fa6 / FUN_00443fba: alterna el bit 2 o el 8 de las banderas de la vista del minimapa, lo repinta desde la primera
	/// fila y graba.</summary>
	public static void AlternarMinimapa(IOpcionesSonido d, byte bit)
	{
		d.Sonido ^= bit;
		d.ReiniciarMinimapa();
		d.Guardar();
	}

	/// <summary>FUN_004751f5: el volumen de la línea 0 del mezclador de Windows.</summary>
	public static void VolumenLinea0(IOpcionesSonido d, byte v)
	{
		d.LineaWindows(0, v);
		d.VolumenLinea0 = v;
	}

	/// <summary>FUN_0047520c: el volumen de la línea 1 del mezclador de Windows y el sonido 7 de prueba.</summary>
	public static void VolumenLinea1(Interfaz ui, IOpcionesSonido d, byte v)
	{
		d.LineaWindows(1, v);
		d.VolumenLinea1 = v;
		ui.Mezclador?.Reproducir(7);
	}

	/// <summary>FUN_0047524c: el volumen de la música y, sin silencio (FUN_0046b6f8), el de la rocola; a 0 la rocola se detiene.</summary>
	public static void VolumenMusica(Sonido.Mezclador m, IOpcionesSonido d, int v)
	{
		d.VolumenMusica = (byte)v;
		m.Volumen(8, 8, v);   // FUN_0046b6f8(8, 8, v): el canal de la rocola
		if (!m.Silencio) d.VolumenRocola(v);
		if (v == 0) d.DetenerRocola();
	}

	/// <summary>FUN_0047526f: el volumen de la voz (DAT_004d3647), el del canal 7 y la voz 0x1e0 de prueba a la cola.</summary>
	public static void VolumenVoz(Sonido.Mezclador m, int v)
	{
		m.VolumenVoz = (byte)v;
		m.Volumen(7, 7, v);
		m.Encolar(0x1e0);
	}
}
