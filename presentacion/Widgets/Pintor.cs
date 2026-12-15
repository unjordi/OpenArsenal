namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Primitivas de dibujo de la interfaz del exe (punteros PTR_FUN_004baab8/bc/c0/c4 y el texto centrado del exe).
/// Coordenadas de pantalla inclusivas; el color es el valor de paleta que trae el widget.</summary>
public interface IPintor
{
	/// <summary>Línea horizontal de x0 a x1 en y (PTR_FUN_004baab8).</summary>
	void Horizontal(int x0, int y, int x1, uint color);
	/// <summary>Línea vertical de y0 a y1 en x (PTR_FUN_004baabc).</summary>
	void Vertical(int x, int y0, int y1, uint color);
	/// <summary>Rectángulo lleno (PTR_FUN_004baac0).</summary>
	void Rectangulo(int x0, int y0, int x1, int y1, uint color);
	/// <summary>Oscurece un rectángulo a la mitad (PTR_FUN_004baac4: en 16 y 24 bits cada canal >> 1, FUN_0041fc1f/FUN_0041fcd7; en 8 bits
	/// un tablero de píxeles negros, FUN_0041fb9e).</summary>
	void Restaurar(int x0, int y0, int x1, int y1);
	/// <summary>Texto con fuente, color y alineación (FUN_0041de99 → Fuentes.Escribir).</summary>
	void Texto(int x, int y, string texto, byte fuente, uint color, byte modo);
	/// <summary>Texto con contorno negro, el de los botones (FUN_0041dd47 → Fuentes.EscribirContorno: x, y, texto, color, alineación, fuente).</summary>
	void TextoBoton(int x, int y, string texto, uint color, byte modo, byte fuente);
	/// <summary>Sprite del banco 4 (DAT_004d475c) centrado en (x, y) (PTR_FUN_004c4b6c con modo 6).</summary>
	void Sprite(int indice, int x, int y, byte modo);
	/// <summary>Texto con sombra en (+1, +1) (FUN_0041dcfb → Fuentes.EscribirSombra: x, y, texto, color, alineación, fuente, color de la sombra).</summary>
	void TextoSombra(int x, int y, string texto, uint color, byte modo, byte fuente, uint sombra);
	/// <summary>Texto con color, alineación y fuente puestos antes (FUN_0045aa06, FUN_0041dbae, FUN_0041db5a; luego FUN_0041ddb8 en x, y).</summary>
	void TextoAlineado(int x, int y, string texto, uint color, byte alineacion, byte fuente);
	/// <summary>Texto con fichas partido en líneas de <paramref name="ancho"/>, con cursor al final si se pide (FUN_0041e619 → Fuentes.EscribirMultilinea).</summary>
	void TextoMultilinea(int x, int y, int ancho, string texto, byte fuente, uint color, byte alineacion, bool cursor);
	/// <summary>Línea de (x0, y0) a (x1, y1) (PTR_FUN_004baad0).</summary>
	void Linea(int x0, int y0, int x1, int y1, uint color) { }
	/// <summary>Cuadro de un paquete sin escalar centrado en (x, y) (PTR_FUN_004c4b6c con el puntero de otro paquete): banco 0 = medals
	/// (DAT_004d4734), 1 = retratos (DAT_004d4ae4), 2 = la intro (DAT_004c7f6c).</summary>
	void SpritePaquete(int banco, int cuadro, int x, int y, byte modo) { }
	/// <summary>Cuadro de un paquete escalado al <paramref name="escala"/> % centrado en (x, y) (PTR_FUN_004c4b70): banco 0 = medals
	/// (DAT_004d4734), 1 = retratos (DAT_004d4ae4).</summary>
	void SpriteEscalado(int banco, int cuadro, int x, int y, byte escala, byte modo) { }
	/// <summary>El punto caliente (+4, +6 del cuadro) de un cuadro de los paquetes de <see cref="SpritePaquete"/>: lo que el dibujo escalado le suma a (x, y).</summary>
	(int X, int Y) PuntoCaliente(int banco, int cuadro) => (0, 0);
	/// <summary>Cuadro del banco del ratón (DAT_004cadf4) con su punto caliente en (x, y) (PTR_FUN_004c4b6c con modo 6).</summary>
	void SpriteRaton(int cuadro, int x, int y, byte modo);
	/// <summary>Cuadro de un banco con zoom centrado en (x, y) (PTR_FUN_004c4b78; <paramref name="zoom"/> en 256avos): banco 2 = el de la
	/// intro (DAT_004c7f6c).</summary>
	void SpriteZoom(int banco, int cuadro, int x, int y, int zoom) { }
	/// <summary>Una imagen (un JPG cargado) con su esquina en (x, y): con <paramref name="alfa"/> &lt; 0x100 mezclada con el fondo
	/// (PTR_FUN_004baad8), si no copiada (FUN_0042096a).</summary>
	void Imagen(object imagen, int x, int y, int ancho, int alto, int alfa) { }
	/// <summary>Texto con fichas en una línea, alineado en una caja de ancho×alto (FUN_0041e473 → Fuentes.EscribirFormato).</summary>
	void TextoFormato(int x, int y, int ancho, int alto, string texto, byte fuente, uint color, byte alineacion) { }
}
