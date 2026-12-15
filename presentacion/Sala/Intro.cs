using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Sala;

/// <summary>Sprite de la intro ("IntroSpriteObj", vtable 0x49387c): SprWin 6 a pantalla completa (FUN_0047bf2a: oculto al ratón y a
/// Restaurar, +0x12 |= 0x10) con el sprite +0x40 del banco de la intro (DAT_004c7f6c, banco 2 de <see cref="IPintor.SpritePaquete"/>), la
/// escala +0x44 (en 32avos: 0x20 = tamaño natural), la espera +0x48 y la vida +0x4c (cuadros del pulso DAT_004d4b60).</summary>
public sealed class IntroSprite : SprWin
{
	public int Escala, Espera, Vida; // +0x44, +0x48, +0x4c
	/// <summary>DAT_004d4b60: el pulso del reloj (el mismo que avanza el arcoíris).</summary>
	public System.Func<bool> Pulso;

	public IntroSprite(Interfaz ui, ushort sprite, int escala, int espera, int vida)
		: base(ui, 6, 0, 0, ui.AnchoPantalla, ui.AltoPantalla, sprite)
	{
		Escala = escala; Espera = espera; Vida = vida;
		Pulso = () => Ui.Fuentes?.RelojArcoiris ?? false;
	}

	/// <summary>vslot 0x8 (FUN_00408fdc).</summary>
	public override string Nombre() { Traza(0x08); return "IntroSpriteObj"; }

	/// <summary>vslot 0x18 (FUN_00408fe2): con el pulso bajan la espera y la vida; tras la espera, sin vida se marca para quitarse
	/// (+0x12 |= 1); si no, el sprite centrado en la pantalla (escala hasta 0x20: sin escalar, modo 6; si no, PTR_FUN_004c4b78) y, en los
	/// cuadros que animan, la escala por encima de 0x20 baja a 15/16.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (Pulso())
		{
			if (Espera != 0) Espera--;
			if (Vida != 0) Vida--;
		}

		if (Espera != 0)
			return;
		if (Vida == 0)
		{
			Estado |= 1;
			return;
		}

		if (Escala < 0x21)
			p.SpritePaquete(2, Sprite, Ui.AnchoPantalla / 2, Ui.AltoPantalla / 2, 6);
		else
			p.SpriteZoom(2, Sprite, Ui.AnchoPantalla / 2, Ui.AltoPantalla / 2, Escala);
		if (Ui.Animar && 0x20 < Escala)
			Escala = Escala * 0xf >> 4;
	}
}

/// <summary>Imagen de la intro que aparece fundiéndose ("FadeJpegObj"): Win a pantalla
/// completa (estilo 0, +0x12 |= 0x10) con la imagen +0x40 de +0x44 × +0x46 (la carga del jpg es de la
/// plataforma: <see cref="IIntro.Jpg"/>), el nivel +0x48 (desde 0), la espera +0x4c y la vida +0x50.</summary>
public sealed class FadeJpeg : Win
{
	public readonly object Imagen;                 // +0x40
	public readonly short AnchoImagen, AltoImagen; // +0x44, +0x46
	public int Nivel, Espera, Vida;                // +0x48, +0x4c, +0x50
	/// <summary>DAT_004d4b60: el pulso del reloj.</summary>
	public System.Func<bool> Pulso;

	/// <summary>Constructor (FUN_00409098, vtable 0x4939b0); la carga del jpg es FUN_0045cd14 / FUN_0046eab1.</summary>
	public FadeJpeg(Interfaz ui, object imagen, short ancho, short alto, int espera, int vida)
		: base(ui, 6, 0, 0, ui.AnchoPantalla, ui.AltoPantalla, 0, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Imagen = imagen; AnchoImagen = ancho; AltoImagen = alto; Espera = espera; Vida = vida;
		Estado |= 0x10;
		Pulso = () => Ui.Fuentes?.RelojArcoiris ?? false;
	}

	/// <summary>vslot 0x8 (FUN_00409123).</summary>
	public override string Nombre() { Traza(0x08); return "FadeJpegObj"; }

	/// <summary>vslot 0x18 (FUN_00409129): con el pulso bajan la espera y la vida; tras la espera, sin vida se marca para quitarse; si
	/// no, en los cuadros que animan el nivel sube 4 hasta 0x100 y la imagen va centrada: fundida con ese nivel (PTR_FUN_004baad8) o, ya
	/// opaca, tal cual (FUN_0042096a).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (Pulso())
		{
			if (Espera != 0) Espera--;
			if (Vida != 0) Vida--;
		}

		if (Espera != 0)
			return;
		if (Vida == 0)
		{
			Estado |= 1;
			return;
		}

		if (Ui.Animar && Nivel < 0x100)
			Nivel += 4;
		int x = (Ui.AnchoPantalla - AnchoImagen) / 2, y = (Ui.AltoPantalla - AltoImagen) / 2;
		p.Imagen(Imagen, x, y, (ushort)AnchoImagen, AltoImagen, Nivel < 0x100 ? Nivel : 0x100);
	}
}

/// <summary>Línea de avance del arranque ("InitBarObj", vtable 0x493200, la crea FUN_004011fe por cada paso):
/// posición (+0xa, +0xc) y copia del texto (+0x10); al crearse vacía los puntos de la carga (DAT_004c7c1c) y entra en su capa.</summary>
public sealed class InitBar : Show
{
	readonly Carga carga;
	public readonly string Texto;   // +0x10

	// FUN_004010b0: constructor de InitBar
	public InitBar(Carga carga, short x, short y, string texto) : base(carga.Ui)
	{
		this.carga = carga;
		A = (ushort)x; B = (ushort)y; Texto = texto;
		carga.Puntos = "";
		AltaDirecta();
	}

	/// <summary>vslot 0x8 (FUN_004010f1).</summary>
	public override string Nombre() { Traza(0x08); return "InitBarObj"; }

	/// <summary>vslot 0x18 (FUN_0040113d): un rectángulo negro de 300 × 10 y el texto con sus puntos (FUN_0040102a, hasta 100) en
	/// (x + 0x14, y + 5), blanco con sombra negra, modo 0xd, fuente 6.</summary>
	public void Dibujar(IPintor p)
	{
		Traza(0x18);
		short x = (short)A, y = (short)B;
		p.Rectangulo(x, y, x + 300, y + 10, Ui.Negro);
		p.TextoSombra(x + 0x14, y + 5, carga.ConPuntos(Texto, 100), Ui.Blanco, 0xd, 6, Ui.Negro);
	}

	/// <summary>vslot 0x1c (FUN_0040119d): deja en su lugar el texto del paso (Text en (x + 0x14, y + 5), verde si salió bien y rojo si
	/// no, alineación 0xd, fuente 6, capa 7) y se destruye (FUN_004010f7 → FUN_00401113: suelta su texto y sale de su capa).</summary>
	public Text Cerrar(bool bien)
	{
		Traza(0x1c);
		var t = new Text(Ui, (short)((short)A + 0x14), (short)((short)B + 5), Texto, bien ? Ui.Verde : Ui.Rojo, 0xd, 6, 7);
		Destruir();
		return t;
	}
}

/// <summary>Un sonido diferido de la intro ("SfxObj", vtable 0x493ae4): Win vacío con el id +0x40, los volúmenes +0x42/+0x44
/// y la espera +0x48 en pulsos.</summary>
public sealed class SfxObj : Win
{
	public ushort Id40;       // +0x40
	public byte VolI, VolD;   // +0x42, +0x44
	public int Espera;        // +0x48

	/// <summary>DAT_004d4b60: el pulso del reloj.</summary>
	public System.Func<bool> Pulso;

	// FUN_00409214: constructor de SfxObj
	public SfxObj(Interfaz ui, ushort id, byte volI, byte volD, int espera)
		: base(ui, 6, 0, 0, 0, 0, 0, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Id40 = id; VolI = volI; VolD = volD; Espera = espera;
		Pulso = () => Ui.Fuentes?.RelojArcoiris ?? false;
	}

	/// <summary>vslot 0x8 (FUN_00409273).</summary>
	public override string Nombre() { Traza(0x08); return "SfxObj"; }

	/// <summary>vslot 0x18 (FUN_00409279): con el pulso baja la espera; a 0 suena (FUN_0046b0c1) y se borra.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (Pulso() && Espera != 0) Espera--;
		if (Espera == 0)
		{
			Ui.Mezclador?.Reproducir(Id40, VolI, VolD, 0, 0);
			Estado |= 1;
		}
	}
}

/// <summary>Texto de una capa con sombra negra ("ShadowTextObj", vtable 0x493220 = la de TextObj con FUN_00401e18 y FUN_00469070).</summary>
public sealed class TextoConSombra : Text
{
	public TextoConSombra(Interfaz ui, short x, short y, string texto, uint color, byte alineacion, byte fuente, byte capa)
		: base(ui, x, y, texto, color, alineacion, fuente, capa) { }

	/// <summary>vslot 0x8 (FUN_00401e18).</summary>
	public override string Nombre() { Traza(0x08); return "ShadowTextObj"; }

	/// <summary>vslot 0x18 (FUN_00469070): el texto con su sombra negra (FUN_0041dcfb).</summary>
	public override void Dibujar(IPintor p) { Traza(0x18); p.TextoSombra(X, Y, Cadena, Color, Alineacion, Fuente, Ui.Negro); }
}

/// <summary>Lo que la intro pide fuera de la presentación.</summary>
public interface IIntro
{
	/// <summary>~FUN_0045cd14: el JPG cargado y su tamaño (FRONTERA: el disco).</summary>
	(object Imagen, short Ancho, short Alto) Jpg(string nombre);
	/// <summary>DAT_004d35c0: el perfil de la configuración (vacío = no hay).</summary>
	bool HayPerfil { get; }
	/// <summary>Lo que sigue a la intro: el menú principal (FUN_00441e30) o la pantalla de perfiles (FUN_004603c2).</summary>
	System.Action Menu { get; }
	System.Action Perfiles { get; }
	/// <summary>~FUN_0040991d(DAT_004c7f48), ~FUN_004027fe(0), ~FUN_004427d3: soltar el banco de la intro, la carga y el fondo del menú.</summary>
	void AlSalir();
	/// <summary>~FUN_00446959: enciende el ratón (Raton.Encender), tras el cursor.</summary>
	void AyudaUnaVez();
	/// <summary>El azar del sonido de salida: FUN_0046b265 → FUN_00454340(…, 1) sortea con FUN_00471bd9, el rand() de la CRT (Logica.RandCrt).</summary>
	Logica.RandCrt Azar { get; }
}

/// <summary>La intro (FUN_00408885) y su manejador (FUN_00408820).</summary>
public static class Intro
{
	// (cuadro, zoom, espera, vida) de los 18 sprites, en el orden del exe
	static readonly (ushort Cuadro, int Zoom, int Espera, int Vida)[] Sprites =
	{
		(0, 0x500, 0x1e, 0xaa), (1, 0x500, 0x28, 0xaa), (5, 0x500, 0x50, 0x140), (6, 0x500, 0x52, 0x140), (7, 0x500, 0x54, 0x140),
		(8, 0x500, 0x56, 0x140), (9, 0x500, 0x58, 0x140), (10, 0x500, 0x5a, 0x140), (0xb, 0x500, 0x5c, 0x140), (0xc, 0x500, 0x5e, 0x140),
		(0xd, 0x500, 0x60, 0x140), (0xe, 0x500, 0x62, 0x140), (0xf, 0x500, 100, 0x140), (0x10, 0x500, 0x66, 0x140), (0x11, 0x500, 0x68, 0x140),
		(2, 0x280, 0x96, 0x140), (3, 0x280, 0xa0, 0x140), (4, 0x280, 0xaa, 0x140),
	};

	// (id, izquierdo, derecho, espera) de los 11 sonidos
	static readonly (ushort Id, byte I, byte D, int Espera)[] Sonidos =
	{
		(0x12, 0x80, 0x80, 0x28), (0x11, 0x80, 0, 0x32), (9, 0x80, 0x80, 0x46), (0xf, 0, 0x80, 100), (0xe, 0x80, 0x80, 0x82),
		(0x10, 0x80, 0, 0x8c), (10, 0, 0x80, 0xa0), (5, 0x60, 0, 0xb4), (0xc, 0x80, 0x40, 0xbe), (5, 0, 0x80, 0xd2), (0xd, 0x40, 0x80, 0xd7),
	};

	/// <summary>FUN_00408885: intro00.jpg (espera 0x14, vida 0x140), los 18 sprites, intro01.jpg (200, 0x140) y los 11 sonidos, en ese orden,
	/// a la raíz; el manejador pasa a <see cref="Esperar"/>.</summary>
	public static void Armar(Interfaz ui, IIntro d)
	{
		var r = (Panel)ui.Raiz;
		Jpg(r, ui, d, "intro00.jpg", 0x14, 0x140);
		foreach (var (c, z, e, v) in Sprites) r.Agregar(new IntroSprite(ui, c, z, e, v));
		Jpg(r, ui, d, "intro01.jpg", 200, 0x140);
		foreach (var (id, i, dd, e) in Sonidos) r.Agregar(new SfxObj(ui, id, i, dd, e));
		ui.Manejador = () => Esperar(ui, d);
	}

	static void Jpg(Panel r, Interfaz ui, IIntro d, string nombre, int espera, int vida)
	{
		var (img, w, h) = d.Jpg(nombre);
		r.Agregar(new FadeJpeg(ui, img, w, h, espera, vida));
	}

	/// <summary>FUN_004092b3: el texto 0x297 con sombra en (0x140, 0xf0), alineación 0xf y fuente 0xd, en la capa 7.</summary>
	public static TextoConSombra Texto(Interfaz ui) => new(ui, 0x140, 0xf0, ui.Texto(0x297), ui.Blanco, 0xf, 0xd, 7);

	/// <summary>FUN_00408820: cuando la raíz se queda sin hijos o hay una tecla (estado ≠ 0x100): suelta la intro, cursor 1, la ayuda una
	/// vez, un sonido al azar de 0x1c4–0x1c7 y sigue con el menú o, sin perfil, con la pantalla de perfiles.</summary>
	public static void Esperar(Interfaz ui, IIntro d)
	{
		if (((Panel)ui.Raiz).Hijos.Cuenta != 0 && ui.Tecla == 0x100) return;
		d.AlSalir();
		ui.Raton.PonerCursor(1);
		d.AyudaUnaVez();
		ui.Mezclador?.ReproducirDeRango(0x1c4, 4, d.Azar);
		ui.Manejador = d.HayPerfil ? d.Menu : d.Perfiles;
	}
}
