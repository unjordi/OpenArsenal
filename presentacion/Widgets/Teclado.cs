namespace OpenArsenal.Presentacion.Widgets;

/// <summary>El teclado del exe: cola circular de 64 teclas del juego (DAT_004c9378, escritura DAT_004c93fa, lectura DAT_004c93fb) y
/// banderas de modificadores (DAT_004c93f8: 1/2 mayúsculas izq./der., 4/8 control, 0x10/0x20 alt, 0x40 bloq mayús, 0x80 bloq num,
/// 0x100 bloq despl). Godot traduce sus teclas a las virtuales de Windows y llama a <see cref="Pulsar"/> y <see cref="Soltar"/>.</summary>
public sealed class Teclado
{
	public readonly ushort[] Cola = new ushort[64];
	public byte Escrito, Leido;
	public ushort Banderas;
	readonly Interfaz ui;

	/// <summary>Sonidos pedidos al tomar una tecla (el sonido de interfaz del exe) y capturas de pantalla pedidas (Ctrl + 0x111, la captura de pantalla del exe).</summary>
	public readonly System.Collections.Generic.List<ushort> Sonidos = new();
	public int Capturas;

	public Teclado(Interfaz ui) => this.ui = ui;

	/// <summary>¿Mayúsculas? (shift distinto de bloq mayús). FUN_0042baaf es su negación (minúsculas).</summary>
	public bool Mayusculas => ((Banderas & 3) != 0) != ((Banderas & 0x40) != 0);

	/// <summary>FUN_0042bae1: una tecla virtual pulsada: un modificador enciende su bandera; lo demás se traduce (TablaTeclas, del exe)
	/// y entra a la cola si cabe.</summary>
	public void Pulsar(int vk)
	{
		var t = TablaTeclas.Tabla[vk & 0xff];
		int codigo = Mayusculas ? t.CodigoMayus : t.Codigo;
		if (codigo < 0)
		{
			Banderas |= (ushort)t.Banderas;
			return;
		}
		if (codigo != 0x100)
			Encolar((ushort)codigo);
	}

	/// <summary>El final de FUN_0042bae1: la tecla entra a la cola si cabe.</summary>
	public void Encolar(ushort codigo)
	{
		byte sig = (byte)(Escrito + 1);
		if (sig == 0x40) sig = 0;
		if (sig != Leido)
		{
			Escrito = sig;
			Cola[sig] = codigo;
		}
	}

	/// <summary>FUN_0042bf1a: una tecla virtual soltada: apaga su modificador; los bloqueos alternan.</summary>
	public void Soltar(int vk)
	{
		switch (vk & 0xffff)
		{
			case 0xa0: Banderas &= 0xfffe; break;
			case 0x10: Banderas &= 0xfffc; break;
			case 0x11: Banderas &= 0xfff3; break;
			case 0x12: Banderas &= 0xffcf; break;
			case 0x14: Banderas ^= 0x40; break;
			case 0x90: Banderas ^= 0x80; break;
			case 0x91: Banderas ^= 0x100; break;
			case 0xa1: Banderas &= 0xfffd; break;
			case 0xa2: Banderas &= 0xfffb; break;
			case 0xa3: Banderas &= 0xfff7; break;
			case 0xa4: Banderas &= 0xffef; break;
			case 0xa5: Banderas &= 0xffdf; break;
		}
	}

	/// <summary>FUN_0042bacf → FUN_0042c038 → FUN_0042bfcf: reinicia las banderas con los bloqueos del sistema y sin modificadores.</summary>
	public void Reiniciar(bool bloqMayus, bool bloqNum, bool bloqDespl)
	{
		Banderas = 0;
		if (bloqMayus) Banderas |= 0x40;
		if (bloqNum) Banderas |= 0x80;
		if (bloqDespl) Banderas |= 0x100;
		Banderas &= 0xffc0;
	}

	/// <summary>FUN_0042ba4f, una vez por cuadro: la siguiente tecla de la cola pasa a ser la del cuadro (con su sonido 2); sin teclas,
	/// 0x100. Control + 0x111 pide una captura de pantalla.</summary>
	public void Tomar()
	{
		if (Leido == Escrito)
			ui.Tecla = 0x100;
		else
		{
			Leido++;
			if (Leido == 0x40) Leido = 0;
			ui.Tecla = Cola[Leido];
			Sonidos.Add(2);
			ui.Mezclador?.Reproducir(2);   // FUN_0046b202
		}
		if (ui.Tecla > 0x100 && ui.Tecla == 0x111 && (Banderas & 0xc) != 0)
			Capturas++;
	}
}
