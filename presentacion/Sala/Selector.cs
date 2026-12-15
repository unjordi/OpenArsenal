using OpenArsenal.Presentacion.Widgets;
using Guardar_ = OpenArsenal.Presentacion.Widgets.Guardar;

namespace OpenArsenal.Presentacion.Sala;

/// <summary>Ficha de una partida en el selector (vtable 0x4aad74): panel 0xf9 de 0x8c × 0xd2 en la posición que le toca;
/// las fichas llenan columnas de dos (y = 0 y luego 0xe3; al cerrar la columna x avanza 0x8c). Lleva su número, su entrada (la de
/// FUN_0043f661, null = caja vacía) y las banderas del panel que la crea (+0x68 guardar, +0x69 y +0x6a los botones pequeños).</summary>
public sealed class FichaPartida : Panel
{
	public short Numero;              // +0x50
	public object Entrada;            // +0x54
	public readonly bool Guardar, Boton69, Boton6a;   // +0x68 / +0x69 / +0x6a

	// FUN_0043fd7a: constructor de FichaPartida
	public FichaPartida(Interfaz ui, ref short cuenta, ref short x, ref short y, object entrada, bool guardar, bool boton69, bool boton6a)
		: base(ui, 0xf9, x, y, 0x8c, 0xd2, 0, ui.Negro, ui.Gris, ui.Blanco, 6)
	{
		Numero = ++cuenta;
		if (y == 0xe3)
		{
			y = 0;
			x += 0x8c;
		}
		else
			y = 0xe3;

		(Guardar, Boton69, Boton6a) = (guardar, boton69, boton6a);
		Poner(entrada);
	}

	/// <summary>FUN_0043fe18 (vslot 0x154): pone la entrada, marca los botones que tenía para borrarse y da de alta los que tocan: el grande
	/// 0x4a (5, 0x17, 0x80 × 0x80; ayuda 10 si guarda, 11 si carga) cuando guarda o hay entrada; con entrada, los pequeños 0xfa (sprite
	/// 0x11a, ayuda 0x3b1) y 0xf8 (sprite 0x11b, ayuda 0x3b0) en (0x73, 0x91) según sus banderas.</summary>
	public void Poner(object entrada)
	{
		Entrada = entrada;
		MarcarHijos();
		if (!Guardar && entrada == null)
			return;
		Agregar(Boton(0x4a, 5, 0x17, 0x80, 0, (ushort)(Guardar ? 10 : 11)));
		if (entrada == null)
			return;
		if (Boton69)
			Agregar(Boton(0xfa, 0x73, 0x91, 0x14, 0x11a, 0x3b1));
		if (Boton6a)
			Agregar(Boton(0xf8, 0x73, 0x91, 0x14, 0x11b, 0x3b0));
	}

	/// <summary>vslot 0x18 (FUN_0043ffaa): el sprite 3 del banco 4 en su centro y el cuadro negro de la vista previa (5, 0x17; 0x81 × 0x81);
	/// con entrada, la vista previa centrada (su mitad de ancho y alto) y, con sombra negra en blanco: su número (fuente 3) en (7 + 2,
	/// 0x19), su nombre en (7, 0x9c), «%i %s - %i x %i %s» (el byte +0x2c, el texto 0x2e6, ancho, alto, el texto 0x387) en (7, 0xa7) y
	/// «%s: %s» (el texto 0x386, el autor) en (7, 0xb2), fuente 9 y modo 5; sin entrada y al guardar, el texto 0x38f en (0x45, 0x57) (modo
	/// 0xf, fuente 6). Luego el panel con sus hijos. FRONTERA: las estadísticas de una partida en red (+0x58…, red 0.4) no se dibujan.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		p.Sprite(3, (X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, 6);
		short x = (short)(X0 + 5), y = (short)(Y0 + 0x17);
		p.Rectangulo(x, y, x + 0x81, y + 0x81, Ui.Negro);
		if (Entrada is OpenArsenal.Motor.Infra.EntradaPartida e)
		{
			short w = (short)((short)e.Ancho / 2), h = (short)((short)e.Alto / 2);
			p.Imagen(e.VistaPrevia, (short)((0x80 - w) / 2) + 1 + x, (short)((0x80 - h) / 2) + 1 + y, w, h, 0x100);
			short tx = (short)(x + 2);
			p.TextoSombra(tx + 2, (short)(Y0 + 0x19), Numero.ToString(), Ui.Blanco, 5, 3, Ui.Negro);
			p.TextoSombra(tx, (short)(Y0 + 0x9c), e.Nombre, Ui.Blanco, 5, 9, Ui.Negro);
			p.TextoSombra(tx, (short)(Y0 + 0xa7), $"{e.B0} {Ui.Texto(0x2e6)} - {e.Ancho} x {e.Alto} {Ui.Texto(0x387)}", Ui.Blanco, 5, 9, Ui.Negro);
			p.TextoSombra(tx, (short)(Y0 + 0xb2), $"{Ui.Texto(0x386)}: {e.Autor}", Ui.Blanco, 5, 9, Ui.Negro);
		}
		else if (Guardar)
			p.TextoSombra((short)(X0 + 0x45), (short)(Y0 + 0x57), Ui.Texto(0x38f), Ui.Blanco, 0xf, 6, Ui.Negro);
		DibujarFondo(p);
		DibujarHijos(p);
	}

	Button Boton(ushort id, short x, short y, short lado, ushort sprite, ushort ayuda) =>
		new(Ui, id, x, y, lado, lado, null, 0, 0, sprite, 0, ayuda, false, Ui.Negro, Ui.Gris, Ui.Blanco, Ui.Negro, Ui.Blanco, Ui.Verde);
}

/// <summary>Lo del selector de partidas (GamePanel, vtable 0x4aac18) que reparte las fichas: la lista desplazable +0x60 (ScrollPanel
/// 0x49 en (0xd, 0x14), 0x266 × 0x1b5), el número de fichas (+0xb4), la posición de la siguiente (+0xb6, +0xb8), el mínimo de cajas
/// (+0xba) y las banderas que pasa a cada ficha (+0xbc, +0xbd, +0xbe).</summary>
public sealed class Selector
{
	public readonly Interfaz Ui;
	public readonly ScrollPanel Lista;
	public short Cuenta, X, Y, Minimo;
	public bool Guardar, Boton69, Boton6a;

	public Selector(Interfaz ui, ScrollPanel lista)
	{
		Ui = ui;
		Lista = lista;
	}

	/// <summary>FUN_0043fd22: una ficha nueva al final de la lista.</summary>
	public FichaPartida AgregarCaja(object entrada)
	{
		var f = new FichaPartida(Ui, ref Cuenta, ref X, ref Y, entrada, Guardar, Boton69, Boton6a);
		Lista.Agregar(f);
		return f;
	}

	/// <summary>FUN_0044032d con la entrada ya leída (null = el archivo no pasó FUN_0043f661): la pone en la primera caja vacía; si no hay,
	/// agrega una ficha y completa.</summary>
	public bool AgregarEntrada(object entrada)
	{
		if (entrada == null)
			return false;
		var h = Lista.Hijos;
		for (h.Cursor = h.Inicio.Sig; h.Cursor != h.Fin; h.Cursor = h.Cursor.Sig)
			if (h.Cursor.Valor is FichaPartida f && f.Entrada == null)
			{
				f.Poner(entrada);
				return true;
			}

		AgregarCaja(entrada);
		Completar();
		return true;
	}

	/// <summary>FUN_0043f7a1: el botón pulsado (DAT_004d675c) es de una ficha: su número pasa a ser la elegida (DAT_004bc1a4); sin padre, la
	/// elegida no cambia.</summary>
	public static short ElegirPorBoton(Win pulsado, short elegida) => pulsado.Padre is FichaPartida f ? f.Numero : elegida;

	/// <summary>FUN_0043f7b9: la ficha de la lista (el ScrollPanel 0x49) con el número <paramref name="elegida"/> (DAT_004bc1a4), recorrida con
	/// el cursor de la lista (queda en ella, o al final si no está); null si no hay.</summary>
	public FichaPartida Elegida(short elegida)
	{
		var h = Lista.Hijos;
		for (h.Cursor = h.Inicio.Sig; h.Cursor != h.Fin; h.Cursor = h.Cursor.Sig)
			if (h.Cursor.Valor is FichaPartida f && f.Numero == elegida)
				return f;
		return null;
	}

	/// <summary>FUN_0043f7f5: si la ficha elegida tiene partida, la borra de arsenal2.far (FUN_00402c9b con el nombre de su entrada, por
	/// <paramref name="borrarDelFar"/>), suelta la entrada y la ficha queda vacía (vslot 0x154 con 0).</summary>
	public FichaPartida BorrarElegida(short elegida, System.Action<object> borrarDelFar)
	{
		var f = Elegida(elegida);
		if (f == null || f.Entrada == null)
			return null;
		borrarDelFar(f.Entrada);
		f.Poner(null);
		return f;
	}

	/// <summary>FUN_0043f837 (el botón pequeño 0xfa de una ficha): la elige (FUN_0043f7a1) y pregunta (texto 0x2fb); al aceptar la borra
	/// (FUN_0043f7f5).</summary>
	public void PreguntarBorrar(Win pulsado, System.Action<object> borrarDelFar)
	{
		NumeroElegido = ElegirPorBoton(pulsado, NumeroElegido);
		OkPanel.Pregunta(Ui, System.Text.Encoding.Latin1.GetBytes(Ui.Texto(0x2fb) + "\0"), () => BorrarElegida(NumeroElegido, borrarDelFar), null);
	}

	/// <summary>DAT_004bc1a4: el número de la ficha elegida.</summary>
	public short NumeroElegido;

	/// <summary>FUN_0043f874: borra la partida elegida (FUN_0043f7f5) y guarda en su ficha (FUN_0043f857).</summary>
	public void SobrescribirElegida(System.Action<object> borrarDelFar, IGuardarPartida d)
	{
		BorrarElegida(NumeroElegido, borrarDelFar);
		Guardar_.GuardarEnFicha(d, NumeroElegido);
	}

	/// <summary>FUN_0043f87e: el botón pulsado elige su ficha (FUN_0043f7a1); sin ficha no hace nada; en una caja vacía guarda (FUN_0043f857) y
	/// en la que ya tiene partida pregunta (texto 0x392) y, al aceptar, sobrescribe (FUN_0043f874).</summary>
	public void AlPulsarFicha(Win pulsado, System.Action<object> borrarDelFar, IGuardarPartida d)
	{
		NumeroElegido = ElegirPorBoton(pulsado, NumeroElegido);
		if (pulsado.Padre is not FichaPartida ficha)
			return;
		if (ficha.Entrada == null)
			Guardar_.GuardarEnFicha(d, NumeroElegido);
		else
			OkPanel.Pregunta(Ui, System.Text.Encoding.Latin1.GetBytes(Ui.Texto(0x392) + "\0"), () => SobrescribirElegida(borrarDelFar, d), null);
	}

	/// <summary>FUN_004402ef: cajas vacías hasta el mínimo y hasta cerrar la columna; el tope de la lista queda en 0x266 − x.</summary>
	public void Completar()
	{
		while (Cuenta < Minimo || Y != 0)
			AgregarCaja(null);
		Lista.Tope = 0x266 - X;
	}
}
