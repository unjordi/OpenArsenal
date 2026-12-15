namespace OpenArsenal.Presentacion.Widgets;

/// <summary>El objeto que el editor tiene elegido (DAT_004d6674) con lo que las teclas le piden.</summary>
public interface IObjetoDelEditor
{
	/// <summary>vslot 0x60.</summary>
	bool Valido();
	/// <summary>vslot 0xa8: el tipo (10 = el HQ).</summary>
	int Tipo();
	/// <summary>+0x1c.</summary>
	int Dueno { get; }
	/// <summary>vslot 0x2c0 con el campamento local.</summary>
	void Vslot2c0(int local);
	/// <summary>vslot 0x188.</summary>
	void Vslot188(int arg);
}

/// <summary>Lo que el teclado del editor lee y llama.</summary>
public interface IEditorTeclas
{
	/// <summary>DAT_004d6678: bit 3 = modo editor, bit 5 = ocupado.</summary>
	byte Opciones { get; }
	/// <summary>DAT_004bb36c: la tecla pendiente.</summary>
	int Tecla { get; }
	/// <summary>DAT_004c93f8: las banderas de modificadoras.</summary>
	byte Banderas { get; }
	/// <summary>DAT_004c4f04: el tile del pincel (un byte).</summary>
	byte Pincel { get; set; }
	/// <summary>DAT_004d6674.</summary>
	IObjetoDelEditor Elegido { get; }
	/// <summary>DAT_004c835c.</summary>
	int Local { get; }
	/// <summary>Una función fuera de la interfaz (direcciones de 8 dígitos: menciones), con sus argumentos.</summary>
	void Llamar(uint funcion, params int[] argumentos);
}

/// <summary>El teclado del editor de escenarios (FUN_0047a06d, la «TeclaEditor» de la entrada de la partida).</summary>
public static class TeclasEditor
{
	/// <summary>FUN_0047a06d: con el modo editor y sin estar ocupado, 0–9 con control o mayúsculas llaman ~FUN_00411274(local, dígito); +/− cambian el pincel (~FUN_00475003);
	/// A, B, E, F, H, M, O, P, Q, R, S, T y U (también en minúscula) eligen herramienta (~FUN_004751bc); C pone la base o la lleva al campamento local; K llama ~FUN_00411215;
	/// F con control suelta la selección (vslot 0x188); 0x108 ~FUN_004743e6. Verdadero si tomó la tecla.</summary>
	public static bool Tecla(IEditorTeclas d)
	{
		if ((d.Opciones & 8) == 0 || (d.Opciones & 0x20) != 0)
			return false;
		int k = d.Tecla;
		bool control = (d.Banderas & 0xc) != 0;
		if (k > 0x2f && k < 0x3a && control)
			d.Llamar(0x00411274, d.Local, k - 0x30);
		switch (k)
		{
			case 0x2b: d.Pincel++; d.Llamar(0x00475003, d.Pincel); return true;
			case 0x2d: d.Pincel--; d.Llamar(0x00475003, d.Pincel); return true;
			case 0x108: d.Llamar(0x004743e6); return true;
			case 0x4b: case 0x6b:
				if (control) d.Llamar(0x00411215);
				return true;
			case 0x43: case 0x63:
			{
				var o = d.Elegido;
				if (o == null || !o.Valido() || o.Tipo() != 10 || o.Dueno == d.Local)
					d.Llamar(control ? 0x00475177u : 0x0047519fu);
				else
					o.Vslot2c0(d.Local);
				return true;
			}
			case 0x46: case 0x66:
				if (control)
				{
					var o = d.Elegido;
					if (o != null && o.Valido())
						o.Vslot188(0);
					return true;
				}

				d.Llamar(0x004751bc, 1);
				return true;
		}

		int herramienta = k switch
		{
			0x55 or 0x75 => 2, 0x41 or 0x61 => 4, 0x42 or 0x62 => 6, 0x45 or 0x65 => 5, 0x48 or 0x68 => 0, 0x4d or 0x6d => 0xc, 0x4f or 0x6f => 8,
			0x50 or 0x70 => 0xb, 0x51 or 0x71 => 10, 0x52 or 0x72 => 7, 0x53 or 0x73 => 3, 0x54 or 0x74 => 9, _ => -1,
		};
		if (herramienta < 0)
			return false;
		d.Llamar(0x004751bc, herramienta);
		return true;
	}
}
