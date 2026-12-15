using System.Collections.Generic;
using OpenArsenal.Logica.Puntuacion;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Lo que la pantalla de perfiles lee o hace fuera de la interfaz.</summary>
public interface IPantallaPerfiles
{
	/// <summary>~FUN_0045d900: los nombres de los perfiles .apf (el nombre va en +0x2a de cada entrada).</summary>
	IReadOnlyList<string> Perfiles { get; }
	/// <summary>DAT_004d463d (sin la rocola) y DAT_004d35c0 (con el botón 0x12 de crear perfil).</summary>
	bool SinRocola { get; }
	bool ConNuevo { get; }
	/// <summary>La función del exe en esa dirección (pantallas y acciones; direcciones de 8 dígitos: menciones).</summary>
	System.Action Funcion(uint funcion);
	/// <summary>Llamadas al módulo de audio y música (~FUN_0045cf10, ~FUN_0046adf1, ~FUN_0046b6ec, ~FUN_0046b202, ~FUN_0046b6cc) con sus
	/// argumentos.</summary>
	void Audio(uint funcion, params int[] args);
	/// <summary>DAT_004d40d0: la espera de la voz, en la lista de temporizadores (~FUN_0047174e la da de alta, ~FUN_0047177c de baja: <see
	/// cref="EsperaActiva"/>).</summary>
	uint Espera { get; set; }
	bool EsperaActiva { set; }
	/// <summary>DAT_004d40d4: la voz pendiente.</summary>
	ushort Voz { get; set; }
	/// <summary>El perfil en curso (DAT_004d4038: Jugador en +0x2a, Nacionalidad en +0x3e, color, alineación, comandante y nación en
	/// +0x70…+0x73). Se cambia en sitio.</summary>
	PerfilApf Perfil { get; }
	/// <summary>Copia al perfil en curso la entrada de la lista de perfiles (~FUN_0045d900: −1 = «nuevo perfil», sin archivo).</summary>
	void CopiarEntrada(int entrada);
	/// <summary>DAT_004d35c0: el archivo del perfil de la configuración.</summary>
	string Configuracion { set; }
	/// <summary>Las naciones (DAT_004ca418 entradas de DAT_004ca41c: el nombre en +8).</summary>
	IReadOnlyList<string> Naciones { get; }
	/// <summary>El nombre i de la base de una nación (+0x3c).</summary>
	string NombreDe(byte nacion, ushort i);
	/// <summary>~FUN_0044331a: un nombre al azar de la bolsa de la nación.</summary>
	ushort SortearNombre(byte nacion);
}

/// <summary>"TubeObj" (vtable 0x4afc1c): SlidePanel 0x8a de 0x1b5×0x60 en (−0x1b5, 0x47) que entra 0x1b5, fondo 0x50.</summary>
public sealed class TubeObj : SlidePanel
{
	// FUN_004604b2: constructor de TubeObj
	public TubeObj(Interfaz ui) : base(ui, 0x8a, -0x1b5, 0x47, 0x1b5, 0x60, 0x1b5, 0, 0x50) { }
	/// <summary>vslot 0x8 (FUN_004604dd).</summary>
	public override string Nombre() { Traza(0x08); return "TubeObj"; }
}

/// <summary>"InfoWinObj" (vtable 0x4afd78): Win 0x25 con su fuente (+0x40) y el texto (+0x41) partido al crearse (FUN_0045e81f).</summary>
public sealed class InfoWin : Win
{
	public byte FuenteTexto = 9; // +0x40
	public string Texto = "";    // +0x41

	public InfoWin(Interfaz ui, ushort id, short x, short y, short ancho, short alto, ushort texto)
		: base(ui, id, x, y, ancho, alto, 0, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		PonerTexto(texto);
	}

	/// <summary>FUN_0045e81f: el texto de la tabla partido en el ancho y alto del widget menos 5 (FUN_0041df01, hasta 999).</summary>
	public void PonerTexto(ushort id)
	{
		short w = (short)(X1 - X0 - 5), h = (short)(Y1 - Y0 - 5);
		var buf = new byte[1003];
		if (Ui.Fuentes == null) { Texto = Ui.Texto(id); return; }
		Ui.Fuentes.Cortar(System.Text.Encoding.Latin1.GetBytes(Ui.Texto(id) + "\0"), buf, ref w, ref h, FuenteTexto, 999);
		Texto = System.Text.Encoding.Latin1.GetString(buf, 0, System.Array.IndexOf(buf, (byte)0));
	}

	/// <summary>vslot 0x8 (FUN_0046077e).</summary>
	public override string Nombre() { Traza(0x08); return "InfoWinObj"; }

	/// <summary>vslot 0x18 (FUN_00460784): fondo negro y el texto con sombra en (X0 + 4, Y0 + 3), alineación 5.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		p.Rectangulo(X0, Y0, X1, Y1, Ui.Negro);
		p.TextoSombra((short)(X0 + 4), (short)(Y0 + 3), Texto, Ui.Blanco, 5, FuenteTexto, Ui.Negro);
	}
}

/// <summary>"LockObj" (vtable 0x4b0008): Win 0x8b de 0x1ba×0x13f, oculto, con el cuadro del candado (+0x40) de 0x54
/// (cerrado) a 0x5b (abierto). Lo dibuja el elevador.</summary>
public sealed class LockObj : Win
{
	public ushort Cuadro = 0x54;

	// FUN_004607d9: constructor de LockObj
	public LockObj(Interfaz ui) : base(ui, 0x8b, 0, 0, 0x1ba, 0x13f, 0, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Estado |= 0x10;
	}

	/// <summary>vslot 0x8 (FUN_00460829).</summary>
	public override string Nombre() { Traza(0x08); return "LockObj"; }
	/// <summary>vslot 0x70 (FUN_0046082f): abierto.</summary>
	public override bool PuedeDesactivarse() { Traza(0x70); return Cuadro == 0x5b; }
	/// <summary>vslot 0x74 (FUN_0046083a): cerrado.</summary>
	public override bool PuedeActivarse() { Traza(0x74); return Cuadro == 0x54; }

	/// <summary>vslot 0x18 (FUN_00460845): con animación, un cuadro hacia abierto (0x40) o cerrado (0x80); al llegar quita la bandera.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if ((Estado & 0xc0) == 0 || !Ui.AnimarPaneles) return;
		if ((Estado & 0x80) == 0)
		{
			if (Cuadro < 0x5b) { Cuadro++; return; }
			Estado &= 0xffbf;
		}
		else
		{
			if (Cuadro > 0x54) { Cuadro--; return; }
			Estado &= 0xff7f;
		}
	}
}

/// <summary>"EnigmaObj" (vtable 0x4afeac): SlidePanel 0x8c de 0x1ba×0x13f en (5, 0x1e0) que sube 0x133: la máquina con su
/// pantalla, las flechas 0x17/0x18, los botones 0x13 y 0x12, la ventana de información 0x25 y el candado 0x8b.</summary>
public sealed class EnigmaObj : SlidePanel
{
	// FUN_004604e3: constructor de EnigmaObj
	public EnigmaObj(Interfaz ui) : base(ui, 0x8c, 5, 0x1e0, 0x1ba, 0x13f, 0, -0x133, 0)
	{
		var oculto = new SprWin(ui, 0x84, 0x19, 0x50, 0x178, 0x88, 0x5f);
		Agregar(oculto);
		oculto.Estado |= 0x10;
		Agregar(new PanelRecortado(ui, 8, 0x19, 0x50, 0x178, 0x88));
		Agregar(new SlidePanel(ui, 0x91, 0x19, 0x50, 0x178, 0x88, 0, 0x88, 0x5e));
		Agregar(new SprWin(ui, 0x84, 0, 0, 0x1ba, 0x13f, 0x39));
		Agregar(new ScrollBtn(ui, null, 0x17, 7, 0x7b, 0x20, 0x32, 0x5c));
		Agregar(new ScrollBtn(ui, null, 0x18, 0x183, 0x7b, 0x20, 0x32, 0x5d));
		Agregar(new SprButton(ui, 0x13, 0x131, 0xed, 0x44, 0x10, null, 0, 0, 0x3a, 6, 0, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde));
		Agregar(new SprButton(ui, 0x12, 0x131, 0x10b, 0x44, 0x10, null, 0, 0, 0x3a, 6, 0, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde));
		Agregar(new InfoWin(ui, 0x25, 0x1a, 0xee, 0xe7, 0x2e, 0x123));
		Agregar(new LockObj(ui));
	}

	/// <summary>vslot 0x8 (FUN_00460882).</summary>
	public override string Nombre() { Traza(0x08); return "EnigmaObj"; }
}

/// <summary>Cápsula de un perfil ("PneuObj", vtable 0x4b03ec): SlidePanel 6 de 0xb4×0x36 en (1, 10) que sale −0xfc,
/// fondo 0x3d, estilo | 0x400, con el nombre del perfil. Su destructor (vslot 0x0) libera la entrada (+0x60) y sigue como
/// SlidePanel: en el remake la entrada es de quien da los datos.</summary>
public sealed class PneuObj : SlidePanel
{
	/// <summary>El nombre de su entrada (+0x60 → +0x2a) y la entrada en la lista de perfiles (−1 = «nuevo perfil»).</summary>
	public string Perfil;
	public readonly int Entrada;
	readonly IPantallaPerfiles datos;

	// FUN_00460a19: constructor de PneuObj; su destructor FUN_00460ab4 solo libera la entrada y sigue como SlidePanel
	public PneuObj(Interfaz ui, string perfil, IPantallaPerfiles d, int entrada) : base(ui, 6, 1, 10, 0xb4, 0x36, -0xfc, 0, 0x3d)
	{
		Estilo |= 0x400;
		Perfil = perfil; datos = d; Entrada = entrada;
	}

	/// <summary>vslot 0x8 (FUN_00460a4e).</summary>
	public override string Nombre() { Traza(0x08); return "PneuObj"; }

	/// <summary>vslot 0x18 (FUN_00460a54): como SlidePanel y el nombre con sombra centrado 2 px arriba.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarDeslizante(p);
		p.TextoSombra((X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2 - 2, Perfil, Ui.Blanco, 0xf, 6, Ui.Negro);
	}

	/// <summary>vslot 0xf4 (FUN_00460aa3): toma el id 0x83 y el manejador pasa a cargar el perfil (FUN_0045ffd8).</summary>
	public override void Accion() { Traza(0xf4); Id = 0x83; Ui.Manejador = AltaPerfil.CargarPerfilM(Ui, datos); }
}

/// <summary>Casilla de la estantería ("RackObj", vtable 0x4b0298): Panel 6 de 0xb6×0x47 sin estilo, con su cápsula.</summary>
public sealed class RackObj : Panel
{
	// FUN_004609b2: constructor de RackObj
	public RackObj(Interfaz ui, short y) : base(ui, 6, 0, y, 0xb6, 0x47, 0, ui.Negro, ui.Gris, ui.Blanco, 6) { }

	/// <summary>vslot 0x8 (FUN_00460ae1).</summary>
	public override string Nombre() { Traza(0x08); return "RackObj"; }

	/// <summary>vslot 0x18 (FUN_00460ae7): el sprite 0x3e en su centro, lo de Panel y encima el 0x3f.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		short cy = (short)((Y1 + 1 + Y0) / 2), cx = (short)((X1 + 1 + X0) / 2);
		p.Sprite(0x3e, cx, cy, 6);
		DibujarFondo(p);
		DibujarHijos(p);
		p.Sprite(0x3f, cx, cy, 6);
	}
}

/// <summary>El elevador de la estantería ("RackLiftObj", vtable 0x4b013c): SlidePanel 0x8d de 0xb6 de ancho en (0x291, 0)
/// que sale −0xca, con 3 casillas vacías, la de «nuevo perfil» (texto 0x33), una por perfil y 5 vacías (alto = 0x47 por casilla); dibuja el candado (+0x60) y el tubo (+0x64).</summary>
public sealed class RackLiftObj : SlidePanel
{
	public readonly LockObj Candado;
	public readonly Win Tubo;

	// FUN_00460888: constructor de RackLiftObj
	public RackLiftObj(Interfaz ui, IPantallaPerfiles d) : base(ui, 0x8d, 0x291, 0, 0xb6, 0, -0xca, 0, 0)
	{
		short n = 0;
		void Casilla(string perfil, int entrada)
		{
			var r = new RackObj(ui, (short)(n++ * 0x47));
			if (perfil != null) r.Agregar(new PneuObj(ui, perfil, d, entrada));
			Agregar(r);
		}
		for (int i = 0; i < 3; i++) Casilla(null, 0);
		Casilla(ui.Texto(0x33), -1); // ~FUN_0045d900 abre la lista con la entrada «nuevo perfil»
		int k = 0;
		foreach (var p in d.Perfiles) Casilla(p, k++);
		for (int i = 0; i < 5; i++) Casilla(null, 0);
		Y1 = (short)(n * 0x47 + Y0 - 1);
		Candado = ui.BuscarId(0x8b) as LockObj;
		Tubo = ui.BuscarId(0x8a);
		if (ui.Raiz is Panel r0) r0.Hijos.Cursor = r0.Hijos.Fin.Ant;
	}

	/// <summary>vslot 0x8 (FUN_00460b51).</summary>
	public override string Nombre() { Traza(0x08); return "RackLiftObj"; }

	/// <summary>vslot 0x18 (FUN_00460b57): como SlidePanel; el candado (su cuadro, FUN_00460bd0) y el sprite 0x4f del tubo (FUN_00460b9e) en
	/// sus centros (0x34 y luego 0x30) y el 0x60 en (centro, 0xf0).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarDeslizante(p);
		short y = (short)Candado.CentroY(), x = (short)Candado.CentroX();
		p.Sprite(Candado.Cuadro, x, y, 6);
		y = (short)Tubo.CentroY(); x = (short)Tubo.CentroX();
		p.Sprite(0x4f, x, y, 6);
		p.Sprite(0x60, (X1 + 1 + X0) / 2, 0xf0, 6);
	}

	/// <summary>vslot 0x6c (FUN_00460c06): su reposo es donde está y se desactiva (FUN_0047b7bb).</summary>
	public override void Desactivar() { Traza(0x6c); ReposoY = Y0; DesactivarWin(); }

	/// <summary>vslot 0xb8 (FUN_00460c39): 0 detiene; si no, va arriba (y 0) o abajo (alto de pantalla − alto) y se activa.</summary>
	public override void DireccionB8(int d)
	{
		Traza(0xb8);
		if (d == 0) { Estado &= 0xffbf; return; }
		short v = d > 0 ? (short)(Y0 - Y1 + Ui.AltoPantalla) : (short)0;
		ActivoY = v; ReposoY = v;
		Activar();
	}

	/// <summary>vslot 0xbc (FUN_00460c13).</summary>
	public override bool EnMinimo() { Traza(0xbc); return Y0 == 0; }
	/// <summary>vslot 0xc0 (FUN_00460c1d).</summary>
	public override bool EnMaximo() { Traza(0xc0); return Y0 == Y0 - Y1 + Ui.AltoPantalla; }
}

/// <summary>La pantalla de perfiles (FUN_004603c2 y FUN_00460320).</summary>
public static class PantallaPerfiles
{
	/// <summary>FUN_004603c2: pone la espera a 0, el audio y da de alta en la raíz el tubo, la máquina, el elevador y sus flechas 0xb (0x214, 7) y 0xc (0x214, 0x1b6) de
	/// 0x30×0x27 (sprites 0x61/0x62) y programa la transición que abre de 0x8c a 0x8d y sigue con <see cref="AlAbrir"/>.</summary>
	public static void Armar(Interfaz ui, IPantallaPerfiles d)
	{
		d.Espera = 0;
		d.EsperaActiva = true;
		AltaPerfil.Voz(ui, d, 0, 0);
		var r = (Panel)ui.Raiz;
		r.Agregar(new TubeObj(ui));
		r.Agregar(new EnigmaObj(ui));
		r.Agregar(new RackLiftObj(ui, d));
		r.Agregar(new ScrollBtn(ui, null, 0xb, 0x214, 7, 0x30, 0x27, 0x61));
		r.Agregar(new ScrollBtn(ui, null, 0xc, 0x214, 0x1b6, 0x30, 0x27, 0x62));
		Flujo.Programar(ui, 0x8c, 0x8d, 1, () => AlAbrir(ui, d));
		d.Audio(0x0046b6cc);
	}

	/// <summary>FUN_00460320: con la rocola, la música de la pantalla, las flechas 0xb y 0xc pasan a mover el elevador 0x8d, el botón 0x12 (con
	/// configuración) lleva al menú (FUN_004602a1, texto 0xf), la voz 0x1d9 y a esperar (FUN_004602fe).</summary>
	public static void AlAbrir(Interfaz ui, IPantallaPerfiles d)
	{
		if (d.SinRocola) return;
		d.Audio(0x0046adf1);
		d.Audio(0x0046b6ec);
		var lista = ui.BuscarId(0x8d);
		if (lista == null) return;
		(ui.BuscarId(0xb) as ScrollBtn)?.PonerObjetivo(lista);
		(ui.BuscarId(0xc) as ScrollBtn)?.PonerObjetivo(lista);
		if (d.ConNuevo && ui.BuscarId(0x12) is Button b)
		{
			b.AlPulsar = x => AltaPerfil.AlMenu(ui, d);
			b.Texto = 0xf;
		}
		d.Audio(0x0046b202, 0x1d8);
		AltaPerfil.Voz(ui, d, 0x1d9, 500);
		ui.Manejador = AltaPerfil.Esperar(ui, d);
	}
}
