using System.Linq;
using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Sonido;

/// <summary>Un sonido de los bancos .sbk (entrada de DAT_004d44ac): prioridad (+0), largo en pares de muestras (+1) y datos (+0x1d): DPCM, o
/// PCM de 16 bits si se reproduce con la bandera 0x20.</summary>
public sealed class SonidoSbk
{
	public byte Prioridad;
	public int Largo;
	public byte[] Datos;
}

/// <summary>Un canal del mezclador (DAT_004d44b0 + 0x2c·c).</summary>
public sealed class Canal
{
	public ushort Id;              // +0
	public int VolI, VolD;         // +4, +8: volumen de cada lado
	public byte Prioridad;         // +0xc
	public byte Banderas;          // +0xd: 0x01 repetir siempre, 0x10 repetir una vez, 0x20 PCM de 16 bits
	public int Espera;             // +0x10: mezclas que espera antes de sonar
	public byte[] Datos;           // +0x14
	public uint Largo, Pos;        // +0x18, +0x1c: pares de muestras
	public int Indice, Valor;      // +0x20, +0x24: byte DPCM siguiente y valor vigente
	public byte Repite;            // +0x28: repeticiones pendientes del valor

	/// <summary>memset del canal (queda libre).</summary>
	public void Limpiar()
	{
		Id = 0; VolI = VolD = 0; Prioridad = Banderas = 0; Espera = 0; Datos = null; Largo = Pos = 0; Indice = Valor = 0; Repite = 0;
	}
}

/// <summary>El mezclador de sonido del exe: 8 canales (0–6 efectos, 7 voz), la elección de canal por prioridad y volumen, la cola de voces y la
/// mezcla a 16 bits estéreo con saturación (FUN_0046b013 … FUN_0046b54d, FUN_004435de, FUN_00443611, FUN_004437b7). El remake entrega la
/// salida al audio de la plataforma.</summary>
public sealed class Mezclador
{
	public readonly Canal[] Canales = new Canal[8];
	/// <summary>La novena entrada de DAT_004d44b0 (DAT_004d4610): no suena por la mezcla de efectos; su volumen es la ganancia de la música
	/// (FUN_0044b0ec) y el desvanecido y el silencio también la bajan.</summary>
	public readonly Canal CanalRocola = new();
	/// <summary>Diagnóstico del remake: ya pasó por <see cref="ReiniciarRocola"/>; hasta entonces el volumen de la música lo da la rocola.</summary>
	public bool RocolaIniciada;
	/// <summary>DAT_004d44ac: el sonido de cada id.</summary>
	public System.Func<ushort, SonidoSbk> Sonido;
	public bool Silencio;          // DAT_004d463e
	public bool Activo = true;     // DAT_004d463c
	public bool Editor;            // DAT_004d6678 &amp; 8
	public byte VolumenVoz;        // DAT_004d3647
	public byte VolumenEfectos;    // DAT_004d3648
	/// <summary>DAT_004d6740 / DAT_004d6744: el volumen de cada lado sin radio (el exe nunca los escribe: 0).</summary>
	public (byte Izq, byte Der) VolumenSinRadio;
	/// <summary>Diagnóstico: cuántos sonidos tomaron canal (FUN_0046b013) desde que se creó el mezclador.</summary>
	public int Asignados;
	/// <summary>DAT_004d4b6c en el bloque: el exe solo mezcla en los cuadros con animación (25 por segundo), y en cada uno bajan la espera de los canales
	/// y el desvanecido; la salida de Godot pide bloques más seguido y los demás van sin él.</summary>
	public bool Pulso = true;
	public bool Sono;              // DAT_004d463d: la última mezcla sacó algo distinto de 0
	/// <summary>~FUN_0044b0ec: la música (rocola) que se suma al acumulador antes de saturar.</summary>
	public System.Action<int[], int> Musica;
	/// <summary>Lo que vacía la cola de avisos (DAT_004ca3c0) junto con la pila de voces.</summary>
	public System.Action VaciarAvisos;
	/// <summary>La cola de voces (DAT_004ca3b0), en orden de llegada.</summary>
	public readonly List<ushort> Voces = new();

	/// <summary>Observador opcional de cada sonido que toma un canal (id, canal, volumen izquierdo y derecho, banderas); no cambia la mezcla.</summary>
	public System.Action<ushort, byte, byte, byte, byte> Registro;

	public Mezclador()
	{
		for (int c = 0; c < Canales.Length; c++) Canales[c] = new Canal();
	}

	/// <summary>FUN_0046b013: el canal toma el sonido (sin silencio, con sonido, id, datos y algún lado por encima de 4, fuera del editor).</summary>
	void Asignar(ushort id, byte canal, byte volI, byte volD, byte prioridad, byte banderas, int espera, byte[] datos, int largo)
	{
		if (Silencio || !Activo || id == 0 || largo == 0 || (volI <= 4 && volD <= 4) || Editor) return;
		Asignados++;
		Registro?.Invoke(id, canal, volI, volD, banderas);
		var c = Canales[canal];
		c.Id = id; c.VolI = volI; c.VolD = volD; c.Prioridad = prioridad; c.Banderas = banderas; c.Espera = espera;
		c.Datos = datos; c.Largo = (uint)largo; c.Pos = 0; c.Indice = 0; c.Valor = 0; c.Repite = 0;
	}

	/// <summary>FUN_0046b0c1: si el sonido ya suena, su canal sube al volumen mayor y toma las banderas (falso); si no, toma el canal 0–6 de
	/// menor prioridad (a igual prioridad, el de menos volumen, y solo si suena más bajo que éste) y devuelve si hubo canal.</summary>
	public bool Reproducir(ushort id, byte volI, byte volD, ushort espera, byte banderas)
	{
		if (Silencio || !Activo || id == 0 || (volI <= 4 && volD <= 4)) return false;
		var s = Sonido(id);
		int elegido = 0xff;
		uint fuerza = (uint)volD * volI;
		byte prioridad = s.Prioridad;
		for (int c = 0; c < 7; c++)
		{
			var ch = Canales[c];
			if (ch.Id == id)
			{
				if (ch.VolI < volI) ch.VolI = volI;
				if (ch.VolD < volD) ch.VolD = volD;
				ch.Banderas = banderas;
				return false;
			}
			byte b = ch.Prioridad;
			if (b > prioridad) continue;
			uint f = (uint)ch.VolD * (uint)ch.VolI;
			if (b < prioridad) prioridad = b;
			else if ((int)fuerza <= (int)f) continue;
			elegido = c;
			fuerza = f;
		}
		if (elegido == 0xff) return false;
		Asignar(id, (byte)elegido, volI, volD, s.Prioridad, banderas, espera, s.Datos, s.Largo);
		return true;
	}

	/// <summary>FUN_0046b202: a volumen 0x80 en los dos lados.</summary>
	public void Reproducir(ushort id) => Reproducir(id, 0x80, 0x80, 0, 0);
	/// <summary>FUN_0046b1e6: el mismo volumen en los dos lados.</summary>
	public void ReproducirMono(ushort id, byte volumen, ushort espera, byte banderas) => Reproducir(id, volumen, volumen, espera, banderas);
	/// <summary>FUN_0046b234: un id al azar del conjunto (FUN_00454340 con 1: rand() de la CRT, FUN_00471bd9) al volumen dado en los dos
	/// lados (FUN_0046b1e6); sin conjunto o vacío (FUN_004542d8) no suena ni sortea. Devuelve el id elegido o −1.</summary>
	public int ReproducirDeConjunto(IReadOnlyList<ushort> ids, byte volumen, OpenArsenal.Logica.IAzar azar)
	{
		if (ids == null || ids.Count == 0) return -1;
		ushort id = ids[azar.Siguiente(ids.Count)];
		ReproducirMono(id, volumen, 0, 0);
		return id;
	}

	/// <summary>FUN_0046b265: uno al azar de los <paramref name="n"/> ids desde <paramref name="primero"/> a volumen 0x80; la pila se llena
	/// del último al primero (el elemento k es primero + n − 1 − k).</summary>
	public int ReproducirDeRango(short primero, byte n, OpenArsenal.Logica.IAzar azar)
	{
		var ids = new ushort[n];
		for (int k = 0; k < n; k++) ids[k] = (ushort)(primero + n - 1 - k);
		return ReproducirDeConjunto(ids, 0x80, azar);
	}

	/// <summary>FUN_0046b21a: al volumen de los efectos.</summary>
	public void ReproducirEfecto(ushort id) => Reproducir(id, VolumenEfectos, VolumenEfectos, 0, 0);

	/// <summary>FUN_0047b12d(x, volumen): sin radio (radio² &lt; 1, DAT_004c9190) los volúmenes de <see cref="VolumenSinRadio"/>; si no, cada
	/// lado = volumen − d²·volumen / radio² (mínimo 0), d = |x − tercio| a la izquierda y |x − (ancho − tercio)| a la derecha (tercio =
	/// DAT_004c9160).</summary>
	public static (int Izq, int Der) Paneo(int x, int volumen, int ancho, int radio2, int tercio, (int Izq, int Der) sinRadio)
	{
		if (radio2 < 1) return sinRadio;
		int d = System.Math.Abs(x - tercio);
		int izq = volumen - d * d * volumen / radio2;
		d = System.Math.Abs(tercio - ancho + x);
		int der = volumen - d * d * volumen / radio2;
		return (izq < 0 ? 0 : izq, der < 0 ? 0 : der);
	}

	/// <summary>FUN_0047b1c4(id, x): un sonido de la interfaz en la x de la pantalla, recortada a [ancho/4, ancho − ancho/4]
	/// (FUN_00471e06), con el volumen de los efectos repartido por <see cref="Paneo"/> (FUN_0046b0c1, sin espera ni banderas).</summary>
	public void ReproducirEnPantalla(ushort id, int x, int ancho, int radio2, int tercio)
	{
		int hi = ancho - (ancho >> 2);
		if (hi < x) x = hi;
		else if (x < ancho >> 2) x = ancho >> 2;
		var (izq, der) = Paneo(x, VolumenEfectos, ancho, radio2, tercio, (VolumenSinRadio.Izq, VolumenSinRadio.Der));
		Reproducir(id, (byte)izq, (byte)der, 0, 0);
	}

	/// <summary>FUN_0047b1c4 con el radio y el tercio que el exe saca del ancho de la pantalla al poner el modo de video: (ancho/2)² y
	/// ancho/3.</summary>
	public void ReproducirEnPantalla(ushort id, int x, int ancho) => ReproducirEnPantalla(id, x, ancho, ancho / 2 * (ancho / 2), ancho / 3);

	/// <summary>FUN_0046b2b1: la voz en el canal 7, al volumen de las voces.</summary>
	public void Voz(ushort id)
	{
		var s = Sonido(id);
		Asignar(id, 7, VolumenVoz, VolumenVoz, s.Prioridad, 0, 0, s.Datos, s.Largo);
	}

	/// <summary>FUN_0046b2ee: el id de la voz que suena (0 = ninguna).</summary>
	public ushort VozSonando => Canales[7].Id;

	/// <summary>FUN_0046b6f8: sin silencio, los canales de <paramref name="desde"/> a <paramref name="hasta"/> (el 8 es el de la rocola) toman
	/// ese volumen.</summary>
	public void Volumen(byte desde, byte hasta, int volumen)
	{
		if (Silencio || desde > hasta) return;
		for (int c = desde; c <= hasta && c <= 8; c++)
		{
			var ch = c < 8 ? Canales[c] : CanalRocola;
			ch.VolI = volumen;
			ch.VolD = volumen;
		}
	}

	/// <summary>FUN_0046b6b1 (thunk FUN_0046b6ec): el canal de la rocola vuelve a sonar con el volumen de la música (DAT_004d3646).</summary>
	public void ReiniciarRocola(byte volumenMusica)
	{
		RocolaIniciada = true;
		CanalRocola.Id = 0xffff;
		CanalRocola.VolI = volumenMusica;
		CanalRocola.VolD = volumenMusica;
	}

	IEnumerable<Canal> ConLaRocola => Canales.Append(CanalRocola);

	/// <summary>FUN_004435de: sin voz sonando, la voz entra al final de la cola.</summary>
	public void Encolar(ushort id)
	{
		if (VozSonando == 0) Voces.Add(id);
	}

	/// <summary>FUN_00443611: sin voz sonando, suena la primera de la cola (falso si no hay); con voz sonando, verdadero.</summary>
	public bool Siguiente()
	{
		if (VozSonando != 0) return true;
		if (Voces.Count == 0) return false;
		ushort id = Voces[0];
		Voces.RemoveAt(0);
		Voz(id);
		return true;
	}

	/// <summary>FUN_004437b7: vacía la cola de voces y la de avisos.</summary>
	public void VaciarColas()
	{
		Voces.Clear();
		VaciarAvisos?.Invoke();
	}

	/// <summary>FUN_0046b54d: mezcla <paramref name="n"/> valores (estéreo intercalado) de los canales en uso y la música, y los pasa a 16
	/// bits (÷256, saturados); anota si salió algo.</summary>
	public void Mezclar(short[] salida, int n)
	{
		if (salida == null) return;
		var acc = new int[n];
		foreach (var c in Canales)
		{
			if (c.Id == 0 || (c.Espera != 0 && !Pulso)) continue;
			if ((c.Banderas & 0x20) == 0) MezclarDpcm(acc, (uint)n, c);
			else MezclarPcm(acc, (uint)n, c);
		}
		Musica?.Invoke(acc, n);
		for (int i = 0; i < n; i++)
		{
			int v = acc[i] >> 8;
			if (v != 0)
			{
				Sono = true;
				if (v >= 0x8000) v = 0x7fff;
				else if (v < -0x8000) v = -0x8000;
			}
			salida[i] = (short)v;
		}
	}

	/// <summary>FUN_0046b661: un bloque del búfer de salida, en una o dos regiones (la segunda cuando el búfer circular da la vuelta): sin
	/// sonido anotado, mezcla cada región (la espera de un canal cuenta cada una) y luego el desvanecido (FUN_0046b5f9).</summary>
	public void Bloque(short[] region1, int n1, short[] region2, int n2)
	{
		Sono = false;
		Mezclar(region1, n1);
		Mezclar(region2, n2);
		if (Pulso) Desvanecer();
	}

	/// <summary>FUN_0046b7a2, una vez por cuadro: suena la siguiente voz de la cola (FUN_00443611) y, con el sonido activo (DAT_004d463c),
	/// mezcla el bloque que pide la salida (FUN_0046b965 → FUN_0046b661). NOTA DEL REMAKE: el exe mezcla además solo en los cuadros con
	/// animación (DAT_004d4b6c) lo que DirectSound liberó; aquí la salida pide lo que le falta en cada cuadro.</summary>
	public void Cuadro(short[] region1, int n1, short[] region2, int n2)
	{
		Siguiente();
		if (Activo) Bloque(region1, n1, region2, n2);
	}

	/// <summary>FUN_0046b6cc: todo se apaga poco a poco: silencio (DAT_004d463e) y cada canal con la bandera 4 (bajar) y sin 0x01/0x10 (no
	/// se repite). La novena entrada es el canal de la rocola.</summary>
	public void DesvanecerTodo()
	{
		Silencio = true;
		foreach (var c in ConLaRocola)
			c.Banderas = (byte)(c.Banderas & 0xee | 4);
	}

	/// <summary>FUN_0046b5f9: cada canal con volumen y la bandera 4 baja 8 (1 con la 8) por lado; un lado por debajo de 5 queda en 0 y sin
	/// volumen en los dos lados el canal queda libre. La novena entrada es
	/// el canal de la rocola (DAT_004d4610…).</summary>
	public void Desvanecer()
	{
		foreach (var c in ConLaRocola)
		{
			if (c.VolI == 0 && c.VolD == 0) continue;
			if ((c.Banderas & 4) != 0)
			{
				int paso = (c.Banderas & 8) == 0 ? 8 : 1;
				c.VolD -= paso;
				c.VolI -= paso;
			}
			if (c.VolI < 5) c.VolI = 0;
			if (c.VolD < 5) c.VolD = 0;
			if (c.VolI == 0 && c.VolD == 0) c.Limpiar();
		}
	}

	/// <summary>FUN_0046b2f5: con espera, la descuenta; si no, cada byte DPCM ≥ 0x80 es un delta (tabla 0x4c4a1c, negativo con 0x40) que da dos
	/// pares (la mitad del delta y el resto), y uno &lt; 0x80 repite b + 1 veces el valor (dos pares cada vez); al acabar, con 0x10 o 0x01
	/// vuelve a empezar (0x10 una sola vez) y si no el canal queda libre.</summary>
	static void MezclarDpcm(int[] acc, uint n, Canal ch)
	{
		if (ch.Espera != 0) { ch.Espera--; return; }
		if (n <= 3) return;
		var d = ch.Datos;
		uint largo = ch.Largo;
		int idx = ch.Indice, val = ch.Valor, vi = ch.VolI, vd = ch.VolD, o = 0;
		uint u;
		byte b, r;
	otraVez:
		u = largo - ch.Pos;
		if (n >> 2 < u) u = n >> 2;
		n -= u * 4;
		ch.Pos += u;
		b = ch.Repite;
		if (b == 0) goto leer;
		ch.Repite = 0;
	repetir:
		r = b;
		if ((int)u < b) { r = (byte)u; ch.Repite = (byte)(b - r); }
		u -= r;
		for (int k = 0; k < r; k++)
		{
			acc[o] += val * vi; acc[o + 1] += val * vd; acc[o + 2] += val * vi; acc[o + 3] += val * vd;
			o += 4;
		}
	comprobar:
		if (u == 0)
		{
			if (largo <= ch.Pos)
			{
				if ((ch.Banderas & 0x11) == 0) { ch.Limpiar(); return; }
				ch.Banderas &= 0xef;
				ch.Pos = 0; idx = 0; val = 0;
				if (n > 3) goto otraVez;
			}
			ch.Indice = idx; ch.Valor = val;
			return;
		}
	leer:
		b = d[idx];
		if ((b & 0x80) != 0)
		{
			int delta = TablaDpcm.Deltas[b & 0x3f];
			if ((b & 0x40) != 0) delta = -delta;
			int v1 = val + (delta >> 1);
			acc[o] += v1 * vi;
			val = v1 + (delta - (delta >> 1));
			acc[o + 1] += v1 * vd;
			acc[o + 2] += val * vi;
			acc[o + 3] += val * vd;
			o += 4;
			u--; idx++;
			goto comprobar;
		}
		b = (byte)(b + 1);
		idx++;
		goto repetir;
	}

	/// <summary>FUN_0046b483: con espera, la descuenta; si no, cada muestra de 16 bits da dos pares; al acabar, con 0x10 o 0x01 vuelve a empezar
	/// (0x10 una sola vez) y si no el canal queda libre.</summary>
	static void MezclarPcm(int[] acc, uint n, Canal ch)
	{
		if (ch.Espera != 0) { ch.Espera--; return; }
		if (n <= 3) return;
		int vi = ch.VolI, vd = ch.VolD, o = 0;
		do
		{
			uint pos = ch.Pos;
			uint u = ch.Largo - pos;
			if (n >> 2 < u) u = n >> 2;
			ch.Pos = pos + u;
			n -= u * 4;
			for (uint k = 0; k < u; k++)
			{
				int s = (short)(ch.Datos[2 * (pos + k)] | ch.Datos[2 * (pos + k) + 1] << 8);
				int sd = s * vd, si = s * vi;
				acc[o] += si; acc[o + 1] += sd; acc[o + 2] += si; acc[o + 3] += sd;
				o += 4;
			}
			if (ch.Pos < ch.Largo) return;
			if ((ch.Banderas & 0x11) == 0) { ch.Limpiar(); return; }
			ch.Pos = 0;
			ch.Banderas &= 0xef;
		} while (n > 3);
	}
}
