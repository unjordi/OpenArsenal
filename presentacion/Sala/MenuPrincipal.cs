using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Sala;

/// <summary>Lo que el menú principal pinta fuera de <see cref="IPintor"/>: la imagen de fondo (FUN_0042096a) y el fundido desde la pantalla
/// previa (PTR_FUN_004baad8).</summary>
public interface IFondoMenu
{
	/// <summary>FUN_0042096a: la imagen de fondo en (x, y) con su tamaño.</summary>
	void Imagen(int x, int y, int ancho, int alto);
	/// <summary>PTR_FUN_004baad8: la copia de la pantalla previa encima, de (0, 0) al tamaño de la pantalla, con ese nivel (256 = opaca).</summary>
	void Fundido(int ancho, int alto, int nivel);
}

/// <summary>Menú principal "MenuPanelObj" (vtable 0x4abb9c; lo crea FUN_004427d3 con un fond*.jpg al azar del
/// .adf, FUN_00442771): panel 0x2a a pantalla completa, estilo 0, fuente 6, con la imagen centrada y el fundido desde la pantalla anterior
/// (+0x5c = 0x100, temporizador +0x60). Al entrar al menú ~FUN_00442a4e pone la pantalla en 640 × 480, carga menus.sbk y menupal.pcx
/// (plataforma) y lo crea. NOTA DEL REMAKE: la línea de licencia del exe (tercer texto del dibujo) no se pinta.</summary>
public sealed class MenuPrincipal : Panel
{
	public readonly short AnchoImagen, AltoImagen; // +0x58, +0x5a
	public short Nivel = 0x100;                   // +0x5c
	public int Temporizador;                      // +0x60 (FUN_0047174e con 0; lo baja la lista de temporizadores)
	public bool TemporizadorActivo = true;        // en la lista de temporizadores (FUN_0047177c lo da de baja sin tocar su valor)
	public bool Previa = true;                    // +0x50: la copia de la pantalla al crearse (FUN_00420ace)
	public System.Func<string> Fecha;             // FUN_0045e091: la fecha de hoy (FUN_0045dffe)
	public readonly string Version;               // FUN_00408477: "v" + VersionActual desde el carácter 7
	public IFondoMenu Fondo;
	public override bool Persiste => true;

	// FUN_004427fc: constructor de MenuPrincipal
	public MenuPrincipal(Interfaz ui, short anchoImagen, short altoImagen, string version)
		: base(ui, 0x2a, 0, 0, ui.AnchoPantalla, ui.AltoPantalla, 0, ui.Negro, ui.Gris, ui.Blanco, 6)
	{
		AnchoImagen = anchoImagen;
		AltoImagen = altoImagen;
		Version = version;
		ui.Raton.Apagar();     // FUN_0044696f antes de copiar la pantalla
		ui.Raton.Encender();   // FUN_00446959: el menú deja el ratón encendido (también al volver de una partida, sin intro)
	}

	/// <summary>vslot 0x8 (FUN_004428ac).</summary>
	public override string Nombre() { Traza(0x08); return "MenuPanelObj"; }

	/// <summary>Destructor FUN_00442a18 (vslot 0x0 = FUN_004429fc, que además libera): suelta la imagen (+0x54) y la copia de la pantalla
	/// (+0x50), da de baja el temporizador (+0x60, FUN_0047177c) y sigue como Panel.</summary>
	protected override void Liberar()
	{
		Previa = false;
		TemporizadorActivo = false;
		base.Liberar();
	}

	/// <summary>vslot 0x18 (FUN_004428b2): la imagen centrada en la pantalla, la fecha en la esquina de arriba a la derecha (blanco, modo 6,
	/// fuente 6) y la versión en la de abajo (DAT_004d3998, modo 10, fuente 1), el panel (FUN_0047c28a) y, mientras haya copia previa,
	/// el fundido: con el temporizador en 0 baja el nivel 4 y lo pone en 2; con nivel &lt; 1 suelta la copia y da de baja el temporizador.</summary>
	public override void Dibujar(IPintor p)
	{
		Fondo?.Imagen((short)((Ui.AnchoPantalla - AnchoImagen) / 2), (short)((Ui.AltoPantalla - AltoImagen) / 2), AnchoImagen, AltoImagen);
		p.TextoBoton(X1, Y0, Fecha?.Invoke() ?? "", Ui.Blanco, 6, 6);
		p.TextoBoton(X1, Y1, Version, Ui.Granate, 10, 1);
		base.Dibujar(p);
		if (!Previa)
			return;
		if (Temporizador == 0)
		{
			Nivel -= 4;
			Temporizador = 2;
		}

		if (Nivel < 1)
		{
			Previa = false;
			TemporizadorActivo = false;
		}
		else
			Fondo?.Fundido(Ui.AnchoPantalla, Ui.AltoPantalla, Nivel);
	}
}
