using Godot;
using OpenArsenal.Presentacion.Sonido;

namespace OpenArsenal.Godot.Sonido;

/// <summary>La salida del mezclador del exe por el audio de Godot: un AudioStreamGenerator a 44 100 Hz estéreo (el búfer de DirectSound de
/// FUN_0046b829) que en cada cuadro pide un bloque (FUN_0046b661) del tamaño de lo que le falta. NOTA DEL REMAKE: el exe mezcla al tamaño del
/// búfer de DirectSound que se liberó; aquí, al de los marcos libres del generador (la espera de un canal cuenta bloques).</summary>
public partial class Altavoz : Node
{
	public readonly Mezclador Mezclador = new();
	AudioStreamGeneratorPlayback salida;

	/// <summary>Los volúmenes de voz (DAT_004d3647) y efectos (DAT_004d3648) de la configuración del jugador (arsenal2.cfg).</summary>
	public static void VolumenesDeLaConfiguracion(Mezclador m)
	{
		var c = Juego.ConfiguracionJuego.Actual;
		m.VolumenVoz = c.Bytes[0x87];
		m.VolumenEfectos = c.Bytes[0x88];
	}

	/// <summary>El arranque del exe (FUN_0046b7ac): los bancos menus.sbk, sound01.sbk y la voz speech.eng en el mezclador y los volúmenes de
	/// la configuración; devuelve el banco del juego (la partida le suma game.sbk).</summary>
	public BancoSonidos ArmarBancos(string v2)
	{
		var audio = System.IO.Path.Combine(v2, "audio", "source-audios");
		var banco = BancoSonidos.DelJuego();
		banco.Arrancar(Mezclador, n => { var r = n.StartsWith("speech.") ? Datos.Texto("speech") : System.IO.Path.Combine(audio, n); return System.IO.File.Exists(r) ? System.IO.File.ReadAllBytes(r) : null; }, Datos.Lengua);
		Mezclador.Sonido = banco.Sonido;
		VolumenesDeLaConfiguracion(Mezclador);
		return banco;
	}

	/// <summary>FUN_00445d7e: el volumen (0–100) de la línea del mezclador de Windows: 0 «Main» = el bus maestro de Godot, 1 «Wave» = el bus «Wave»
	/// por donde sale el mezclador del juego.</summary>
	public static void LineaWindows(byte linea, byte volumen)
	{
		var bus = linea == 0 ? 0 : BusWave();
		AudioServer.SetBusVolumeDb(bus, volumen == 0 ? -80 : Mathf.LinearToDb(volumen / 100f));
	}

	public static int BusWave()
	{
		var i = AudioServer.GetBusIndex("Wave");
		if (i >= 0)
			return i;
		AudioServer.AddBus();
		i = AudioServer.BusCount - 1;
		AudioServer.SetBusName(i, "Wave");
		return i;
	}

	public override void _Ready()
	{
		if (System.Environment.GetEnvironmentVariable("OPENARSENAL_LOG_SONIDO") == "1")
			Mezclador.Registro = (id, canal, vi, vd, banderas) =>
				GD.Print($"[sonido] u={Time.GetUnixTimeFromSystem():F3} id={id} canal={canal} vol={vi}/{vd} banderas=0x{banderas:x2}");
		if (System.Environment.GetEnvironmentVariable("OPENARSENAL_REF_SONIDO") is { Length: > 0 } carpetaRef)
			CallDeferred(MethodName.EscribirReferencias, carpetaRef);
		var cfg = Juego.ConfiguracionJuego.Actual.Bytes;   // FUN_00445ee0 (al arrancar): las líneas Main y Wave de arsenal2.cfg (+0x42, +0x43) a la mezcla del sistema
		LineaWindows(0, cfg[0x42]);
		LineaWindows(1, cfg[0x43]);
		var gen = new AudioStreamGenerator { MixRate = 44100, BufferLength = 0.1f };
		BusWave();
		if (System.Environment.GetEnvironmentVariable("OPENARSENAL_SOLO_MUSICA") == "1")   // verificación de audio: sin efectos ni voces, solo la rocola
			AudioServer.SetBusMute(BusWave(), true);
		var reproductor = new AudioStreamPlayer { Stream = gen, Bus = "Wave" };
		AddChild(reproductor);
		reproductor.Play();
		salida = (AudioStreamGeneratorPlayback)reproductor.GetStreamPlayback();
	}

	/// <summary>Verificación de audio: la forma de onda de cada sonido de los bancos tal como la mezcla el exe (un mezclador aparte, a volumen 0x80 en los dos lados), como PCM de 16 bits estéreo a 44 100 Hz en <paramref name="carpeta"/>/&lt;id&gt;.raw.</summary>
	void EscribirReferencias(string carpeta)
	{
		System.IO.Directory.CreateDirectory(carpeta);
		for (ushort id = 1; id < 600; id++)
		{
			SonidoSbk s;
			try { s = Mezclador.Sonido(id); } catch { continue; }
			if (s == null || s.Largo == 0) continue;
			var m = new Mezclador { Sonido = Mezclador.Sonido, VolumenVoz = 0x80, VolumenEfectos = 0x80 };
			if (!m.Reproducir(id, 0x80, 0x80, 0, (byte)((id >= 320 ? 0 : 0)))) continue;
			var buf = new short[2 * 44100 * 8];
			m.Mezclar(buf, buf.Length);
			int fin = buf.Length;
			while (fin > 0 && buf[fin - 1] == 0) fin--;
			var bytes = new byte[fin * 2];
			System.Buffer.BlockCopy(buf, 0, bytes, 0, bytes.Length);
			System.IO.File.WriteAllBytes(System.IO.Path.Combine(carpeta, id + ".raw"), bytes);
		}
		GD.Print($"[sonido] referencias en {carpeta}");
	}

	const double PasoDelExe = 0.04;   // DAT_004d4b64: 4 centésimas
	double pulso;

	public override void _Process(double delta)
	{
		pulso += delta;
		int marcos = salida?.GetFramesAvailable() ?? 0;
		if (marcos <= 0) return;
		var bloque = new short[2 * marcos];
		Mezclador.Pulso = pulso >= PasoDelExe;
		if (Mezclador.Pulso) pulso = System.Math.Min(pulso - PasoDelExe, PasoDelExe);
		Mezclador.Cuadro(bloque, bloque.Length, null, 0);
		var v = new Vector2[marcos];
		for (int i = 0; i < marcos; i++) v[i] = new Vector2(bloque[2 * i] / 32768f, bloque[2 * i + 1] / 32768f);
		salida.PushBuffer(v);
	}
}
