using System.Text;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Sala;

/// <summary>La carga con barra de progreso del exe: lo hecho (DAT_004c7b94) sobre el total (DAT_004b71a0), el modo (DAT_004c7b50: 1 = corre
/// un cuadro del programa en cada avance, 2 = muestra la caja), el texto (DAT_004c7b54, char[0x40]), los puntos animados (DAT_004b71a4,
/// DAT_004c7c1c) y la caja (DAT_004c7e74).</summary>
public sealed class Carga
{
	public readonly Interfaz Ui;
	public int Hecho;              // DAT_004c7b94
	public int Total = 1;          // DAT_004b71a0 (1 en los datos del exe)
	public byte Modo;              // DAT_004c7b50
	public string Texto = "";      // DAT_004c7b54
	public int EsperaPuntos = 2;   // DAT_004b71a4 (2 en los datos del exe)
	public string Puntos = "";     // DAT_004c7c1c
	public ProgressBox Caja;       // DAT_004c7e74
	/// <summary>FUN_0040988a(0): una vuelta del programa (la llama cada avance con el modo 1).</summary>
	public System.Action CuadroPrograma;

	public Carga(Interfaz ui) => Ui = ui;

	/// <summary>FUN_00401508: empieza en 0 de <paramref name="total"/> con ese modo (FUN_004027fe) y texto (hasta 63 caracteres); con el
	/// modo 2 muestra la caja.</summary>
	public void Iniciar(string texto, int total, byte modo)
	{
		Hecho = 0;
		Total = total;
		Modo = modo;
		Texto = texto.Length > 0x3f ? texto[..0x3f] : texto;
		if ((Modo & 2) != 0)
			Mostrar();
	}

	/// <summary>FUN_00401543: suma <paramref name="n"/>; con el modo 1 corre un cuadro del programa; al llegar al total se queda en él y
	/// apaga el modo 2.</summary>
	public void Avanzar(int n)
	{
		Hecho += n;
		if ((Modo & 1) != 0)
			CuadroPrograma?.Invoke();
		if (Total <= Hecho)
		{
			Modo &= 0xfd;
			Hecho = Total;
		}
	}

	/// <summary>FUN_004014de: el porcentaje (100 sin total); lo lee la sala de red (FUN_004523b2): sin llamador hasta que entre la red; con un total de más de 0x10000, los dos se dividen entre 1024 antes.</summary>
	public int Porcentaje()
	{
		int h = Hecho, t = Total;
		if (0x10000 < Total)
		{
			h = Hecho >> 10;
			t = Total >> 10;
		}

		return 0 < t ? h * 100 / t : 100;
	}

	/// <summary>FUN_0040128c: si ya hay caja la vuelve a mostrar (FUN_0040132f); si no, la crea.</summary>
	public void Mostrar()
	{
		if (Caja != null)
			Caja.Reactivar();
		else
			Caja = new ProgressBox(this);
	}

	/// <summary>FUN_0040102a: el texto (hasta 199) con los puntos que crecen: cada vez que la espera llega a 0 se agrega un «.» y vuelve
	/// a 2 (si no, baja 1 en los cuadros que animan); si los puntos pasan de <paramref name="tope"/> (máximo 199) se vacían.</summary>
	public string ConPuntos(string texto, short tope)
	{
		if (EsperaPuntos == 0)
		{
			EsperaPuntos = 2;
			Puntos += ".";
			if (199 < tope)
				tope = 199;
			if ((uint)tope < (uint)Puntos.Length)
				Puntos = "";
		}
		else if (Ui.Animar)
			EsperaPuntos--;
		return (texto.Length > 199 ? texto[..199] : texto) + Puntos;
	}
}

/// <summary>Caja de la carga ("ProgressBoxObj", vtable 0x49323c): Win 0xa5 de 200 × 0x32 centrado en la pantalla,
/// estilo 0x50, fuente 7, fondo granate, bordes rojo oscuro y rojo claro.</summary>
public sealed class ProgressBox : Win
{
	readonly Carga carga;
	public byte Espera;   // +0x40: cuadros que sigue visible al terminar

	// FUN_004012bc: constructor de ProgressBox
	public ProgressBox(Carga c)
		: base(c.Ui, 0xa5, (short)((c.Ui.AnchoPantalla - 200) / 2), (short)((c.Ui.AltoPantalla - 0x32) / 2), 200, 0x32, 0x50, 0, 7,
			c.Ui.Granate, c.Ui.RojoOscuro, c.Ui.RojoClaro, c.Ui.Negro, c.Ui.Blanco, c.Ui.Verde)
	{
		carga = c;
		Reactivar();
	}

	/// <summary>vslot 0x8 (FUN_00401329).</summary>
	public override string Nombre() { Traza(0x08); return "ProgressBoxObj"; }

	/// <summary>FUN_0040132f: quita la marca de terminada (+8 &amp; 8), espera 6, se da de alta en su capa (0x14) y pone el cursor 2.</summary>
	public void Reactivar()
	{
		Banderas &= 0xf7;
		Espera = 6;
		Alta();
		Ui.Raton.PonerCursor(2);
	}

	/// <summary>FUN_00401404: el largo de la barra para <paramref name="ancho"/> px (con un total de más de 10000 los dos se dividen entre
	/// 64; sin total, entre 1); terminada, la espera baja en los cuadros que animan y en 0 se marca terminada (+8 |= 8) con la barra entera.</summary>
	public uint Largo(uint ancho)
	{
		if ((uint)carga.Hecho < (uint)carga.Total)
		{
			uint h = (uint)carga.Hecho, t = (uint)carga.Total;
			if (10000 < t)
			{
				h >>= 6;
				t >>= 6;
			}

			return h * ancho / t;
		}

		if (Espera == 0)
			Banderas |= 8;
		else if (Ui.Animar)
			Espera--;
		return ancho;
	}

	/// <summary>vslot 0x18 (FUN_00401345): fondo y borde, el texto con puntos (tope 6) en blanco con sombra negra en (x0 + 0x14, y0 + 0x14),
	/// modo 9, con su fuente; un bisel hundido de (x0 + 0x13, y0 + 0x1d) a (x0 + 0xb4, y0 + 0x21), la barra negra de 0xa0 × 3 en
	/// (x0 + 0x14, y0 + 0x1e) y encima lo hecho en verde.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarFondo(p);
		p.TextoSombra(X0 + 0x14, Y0 + 0x14, carga.ConPuntos(carga.Texto, 6), Ui.Blanco, 9, Fuente, Ui.Negro);
		Bisel(p, (short)(X0 + 0x13), (short)(Y0 + 0x1d), (short)(X0 + 0xb4), (short)(Y0 + 0x21), ColorBorde, ColorBordeAlt);
		int x = (short)(X0 + 0x14), y = (short)(Y0 + 0x1e);
		p.Rectangulo(x, y, x + 0x9f, y + 2, Ui.Negro);
		var n = Largo(0xa0);
		if (n != 0)
			p.Rectangulo(x, y, x - 1 + (int)n, y + 2, Ui.Verde);
	}

	/// <summary>Destructor FUN_00401475 (vslot 0x0 = FUN_00401459, que lo llama y libera la caja): deja de ser la caja de la carga y, si el
	/// cursor es el 2, vuelve al 1.</summary>
	protected override void Liberar()
	{
		if (carga.Caja == this)
			carga.Caja = null;
		if (Ui.Raton.Cursor == 2)
			Ui.Raton.PonerCursor(1);
		base.Liberar();
	}
}
