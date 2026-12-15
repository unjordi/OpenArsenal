using System.Collections.Generic;
using OpenArsenal.Motor.Infra;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Sala;

/// <summary>Texto de documento (FUN_00464d44, vtable 0x4b0cf4, nombre «WinObj»): Win 0xce en (0, 0) de <paramref name="ancho"/> × 0 con
/// su fuente (+0x40), color (+0x44) y el byte +0x41. Su texto (+0x48) sale del archivo «&lt;idioma&gt;&lt;nombre&gt;» con FUN_00464cfd (DocumentoAdf.Cargar)
/// (MaquetaDocumento): la carga y el dibujo quedan fuera de esta pieza.</summary>
public sealed class DocumentoWin : Win
{
	public readonly string Archivo;
	public byte FuenteTexto, B41;   // +0x40, +0x41
	public uint ColorTexto44;       // +0x44

	public DocumentoWin(Interfaz ui, string archivo, short ancho, byte fuente, uint color, byte b41)
		: base(ui, 0xce, 0, 0, ancho, 0, 0, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Archivo = archivo;
		FuenteTexto = fuente;
		ColorTexto44 = color;
		B41 = b41;
		Blup = ui.Blup;   // FUN_004647b0: el sonido del {blup} sale por la interfaz (su bolsa es la de la partida)
	}

	/// <summary>+0x48: el texto del documento (FUN_00464cfd lo carga; null = sin cargar).</summary>
	public string TextoDocumento;
	/// <summary>Lo que sustituye la maqueta en las imágenes (cinta, grado, nación…).</summary>
	public Logica.Puntuacion.MaquetaDocumento.Datos Datos = new();
	/// <summary>FUN_00464805: maqueta y pinta el texto en (x, y) con ese ancho; devuelve su alto y el de la última fuente (DAT_004c9109).
	/// Por omisión, <see cref="Logica.Puntuacion.MaquetaDocumento.Maquetar"/> con las medidas de <see cref="Interfaz.Fuentes"/>.</summary>
	public System.Func<IPintor, int, int, int, (int Alto, int AltoFuente)> Maquetar;
	/// <summary>~FUN_004647b0: el sonido {blup} al llegarle la máquina de escribir en un cuadro animado.</summary>
	public System.Action Blup;

	/// <summary>vslot 0x18 (FUN_00464e12): con texto y dentro del recorte en x (DAT_004c919c…DAT_004c91a4), con su fuente (+0x40), color
	/// (+0x44) y +0x41 maqueta el documento en (X0, Y0) a su ancho; la lista que lo lleva (+0x3c): sin escribir aún (DAT_004c43b8 &lt; 0)
	/// tope 0, si no el tope baja (solo baja) hasta alto de la lista − alto de la fuente − alto del texto + 1; y su vslot 0xb8 con 1.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (TextoDocumento == null || X1 < Ui.Recorte.X0 || Ui.Recorte.X1 < X0)
			return;
		Ui.Fuentes?.Poner(FuenteTexto, ColorTexto44, B41);
		var (alto, altoFuente) = (Maquetar ?? MaquetarConFuentes)(p, X0, Y0, X1 - X0 + 1);
		if (Padre is not ScrollPanel lista)
			return;
		if (Ui.CaracteresDocumento < 0)
			lista.Tope = 0;
		else
		{
			int t = (short)(lista.Y1 - lista.Y0 - altoFuente - alto + 1);
			if (lista.Tope <= t)
				return;
			lista.Tope = t;
		}
		lista.DireccionB8(1);
	}

	(int, int) MaquetarConFuentes(IPintor p, int x, int y, int ancho)
	{
		var r = Logica.Puntuacion.MaquetaDocumento.Maquetar(TextoDocumento, x, y, ancho, Ui.CaracteresDocumento < 0 ? 0 : Ui.CaracteresDocumento,
			new MedidasFuentes(Ui.Fuentes), Datos);
		foreach (var op in r.Ops)
			if (op.Tipo == Logica.Puntuacion.MaquetaDocumento.Tipo.Texto)
				p.Texto(op.X, op.Y, op.Texto, (byte)op.Fuente, ColorTexto44, B41);
			else if (op.Tipo == Logica.Puntuacion.MaquetaDocumento.Tipo.Imagen)
			{
				int banco = op.Paquete == Logica.Puntuacion.MaquetaDocumento.Paquete.Medallas ? 0 : op.Paquete == Logica.Puntuacion.MaquetaDocumento.Paquete.Retratos ? 1 : -1;
				if (banco < 0) p.Sprite(op.Frame, op.X, op.Y, 6);
				else if (op.Escala != 100)
				{
					// FUN_00464805 (retratos {ia}, {jail}, {ip}): el exe resta el punto caliente escalado antes de dibujar (x − hot·escala/100), así la esquina del retrato cae en (x, y)
					var (hx, hy) = p.PuntoCaliente(banco, op.Frame);
					p.SpriteEscalado(banco, op.Frame, (short)(op.X - hx * op.Escala / 100), (short)(op.Y - hy * op.Escala / 100), (byte)op.Escala, 6);
				}
				else p.SpritePaquete(banco, op.Frame, op.X, op.Y, 6);
			}
		// el final de FUN_00464805: la máquina de escribir (las marcas {pause} y {blup} cuentan solo con el contador ya en marcha, ≥ 0)
		var escribe = Ui.CaracteresDocumento >= 0;
		if (escribe && r.PideSonido && Ui.Animar)
			Blup?.Invoke();
		if (Ui.CaracteresDocumento < 0x7fff)
		{
			var m = new Logica.Puntuacion.MaquetaDocumento.Maquina { Visibles = Ui.CaracteresDocumento, Espera = Ui.EsperaDocumento };
			m.Tick(escribe && r.PidePausa, Ui.Animar);
			Ui.CaracteresDocumento = (short)m.Visibles;
			Ui.EsperaDocumento = m.Espera;
			if (Ui.Intermitencia5e && 0 < Ui.CaracteresDocumento)   // el cursor: una barra de 5 px tras lo escrito
				p.Rectangulo(r.CursorX + 1, r.CursorY, r.CursorX + 5, r.CursorY + r.CursorAlto, Ui.GrisOscuro);
		}
		return (r.Alto, r.CursorAlto);
	}
}

/// <summary>Las medidas de la maqueta con las fuentes del exe: ancho de una palabra (Σ avances), alto (DAT_004c9109) y espacio (DAT_004c9108).</summary>
public sealed class MedidasFuentes : Logica.Puntuacion.MaquetaDocumento.IMedidas
{
	readonly Fuentes f;
	public MedidasFuentes(Fuentes fuentes) => f = fuentes;
	public int Ancho(int fuente, string palabra) { f.Elegir((byte)fuente); return f.Ancho(System.Text.Encoding.Latin1.GetBytes(palabra)); }
	public int Alto(int fuente) { f.Elegir((byte)fuente); return f.Alto; }
	public int Espacio(int fuente) { f.Elegir((byte)fuente); return f.Espacio; }
}

/// <summary>Tarjeta de una campaña (vtable 0x4ab160): panel 0x35 en (x, 0x47) de 0x143 × 0x180, estilo 0x400. Sin campaña se
/// oculta; con ella lleva la lista vertical 0x15 (0x21, 0x1c; 0x104 × 0x9b, oculta) con el documento de su nombre, y sus flechas 0xb y
/// 0xc en x = 0x125 (y 0x4b y 0x91, 0x1e × 0x1e, sprites 0x65 y 0x67).</summary>
public sealed class TarjetaCampana : Panel
{
	public readonly Campana Campana;   // +0x50
	public readonly ScrollPanel Texto;

	// FUN_00440ddf: constructor de TarjetaCampana
	public TarjetaCampana(Interfaz ui, short x, Campana campana, uint colorDocumento)
		: base(ui, 0x35, x, 0x47, 0x143, 0x180, 0x400, ui.Negro, ui.Gris, ui.Blanco, 6)
	{
		Campana = campana;
		if (campana == null)
		{
			Ocultar();
			return;
		}

		Texto = new ScrollPanel(ui, 0x15, 0x21, 0x1c, 0x104, 0x9b, 0, 0, true);
		Agregar(Texto);
		Agregar(new ScrollBtn(ui, Texto, 0xb, 0x125, 0x4b, 0x1e, 0x1e, 0x65));
		Agregar(new ScrollBtn(ui, Texto, 0xc, 0x125, 0x91, 0x1e, 0x1e, 0x67));
		Texto.Agregar(new DocumentoWin(ui, campana.Nombre, 0x104, 9, colorDocumento, 5));
		Texto.Estado |= 0x10;
	}

	/// <summary>DAT_004d40ac: el rango del perfil.</summary>
	public byte RangoPerfil;
	/// <summary>Con rango suficiente: el primer escenario (+0x20) va a DAT_004d408a (FUN_00471a41, 0x1e) y la transición 0x40 lleva a
	/// ~FUN_0044109e (Flujo.Programar).</summary>
	public System.Action<string> AlElegir;

	/// <summary>vslot 0x18 (FUN_00440f61): con campaña, el marco (sprite 0x114) y su imagen (0x11e + índice) en el centro y el panel con sus
	/// hijos (FUN_0047c28a); encima, siempre, el sprite 0x112.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		int cx = CentroX(), cy = CentroY();
		if (Campana != null)
		{
			p.Sprite(0x114, cx, cy, 6);
			p.Sprite(0x11e + Campana.Indice, cx, cy, 6);
			DibujarFondo(p);
			DibujarHijos(p);
		}
		p.Sprite(0x112, cx, cy, 6);
	}

	/// <summary>vslot 0xf4 (FUN_00440f07): con el rango del perfil por debajo del que pide la campaña (byte +1), el aviso (FUN_0047583d) con el
	/// texto 0x2ef y el título de ese rango (FUN_0045d8b1) en su «%s» (FUN_00471eea); si no, <see cref="AlElegir"/> con su escenario.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		if (RangoPerfil < Campana.Progreso)
		{
			var f = Ui.Texto(0x2ef);
			int i = f.IndexOf("%s", System.StringComparison.Ordinal);
			var t = i < 0 ? f : f[..i] + Widgets.PapersObj.TituloRango(Ui, Campana.Progreso) + f[(i + 2)..];
			OkPanel.Aviso(Ui, System.Text.Encoding.Latin1.GetBytes(t), null);
			return;
		}
		AlElegir?.Invoke(Campana.Escenario);
	}
}

/// <summary>Selector de campaña ("FilePanel", vtable 0x4ab004, FUN_00440c0f): panel deslizante 0x40 que entra desde abajo (y = −0x1e0,
/// desplazamiento 0x1e0, fondo 0x111) con la lista horizontal 0x49 (0x280 × 0x1d1), el fondo SprWin 0x84 (sprite 0x113), las flechas 0x17
/// y 0x18 (botones de 0x30 × 0x30 en (0x19, 0x168) y (0x234, 0x168), sprites 0x115 y 0x116: la vslot 0x154 de la lista con −500 y +500)
/// y una tarjeta por campaña (FUN_00440a8b) cada 500 px desde x = 0x292; el tope de la lista es 0x292 − x final. Al final se activa.</summary>
public sealed class FilePanel : SlidePanel
{
	public readonly ScrollPanel Lista;   // +0x60

	public FilePanel(Interfaz ui, IEnumerable<Campana> campanas, uint colorDocumento = 0)
		: base(ui, 0x40, 0, -0x1e0, 0x280, 0x1e0, 0, 0x1e0, 0x111)
	{
		Lista = new ScrollPanel(ui, 0x49, 0, 0, 0x280, 0x1d1, 0, 0, false);
		Agregar(Lista);
		Agregar(new SprWin(ui, 0x84, 0, 0, 0x280, 0x1e0, 0x113));
		Agregar(Flecha(0x17, 0x19, 0x115));
		Agregar(Flecha(0x18, 0x234, 0x116));
		short x = 0x292;
		foreach (var c in campanas)
		{
			Lista.Agregar(new TarjetaCampana(ui, x, c, colorDocumento));
			x += 500;
		}

		Lista.Tope = 0x292 - x;
		ActivarWin();
	}

	// FUN_00440b70: la acción de las flechas, la vslot 0x154 de la lista con −500 y +500
	Button Flecha(ushort id, short x, ushort sprite) =>
		new(Ui, id, x, 0x168, 0x30, 0x30, b => Lista.ArrastrarA(b.Id == 0x17 ? -500 : 500), 0, 0, sprite, 6, 0, false,
			Ui.Negro, Ui.Gris, Ui.Blanco, Ui.Negro, Ui.Blanco, Ui.Verde);

	/// <summary>vslot 0x18 (FUN_0044103d): mientras entra o sale (estado 0x40/0x80) o la lista corre (+0x64), los documentos de las tarjetas
	/// vuelven a escribirse desde el principio (DAT_004c43b8 = −1); luego se dibuja como panel deslizante.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if ((Estado & 0xc0) != 0 || Lista.Velocidad != 0)
			Ui.CaracteresDocumento = -1;
		DibujarDeslizante(p);
	}

	/// <summary>vslot 0x80 (FUN_0044102c): al llegar, la lista se arrastra a 500 (la vslot 0x154).</summary>
	public override void AlLlegarActivo()
	{
		Traza(0x80);
		Lista.ArrastrarA(500);
	}

	public override string Nombre() { Traza(0x08); return "FilePanelObj"; }
}
