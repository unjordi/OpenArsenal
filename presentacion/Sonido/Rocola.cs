using System;
using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Logica;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Sonido;

/// <summary>El decodificador de MP3 del exe (módulo de audio del sistema): lo que la rocola le pide por la tabla de punteros DAT_004d4458…
/// DAT_004d446c (FUN_0044b25f…FUN_0044b2ac, que arma FUN_0044b2b2). FRONTERA: decodificar y mezclar el MP3 (FUN_0044b0ec y el objeto
/// DAT_004d2648); en Godot lo hace un AudioStream.</summary>
public interface IReproductorMp3
{
	/// <summary>DAT_004d4458 (FUN_0044b25f): abre y empieza a tocar el archivo; falso si no se puede.</summary>
	bool Reproducir(string ruta);
	/// <summary>DAT_004d445c (FUN_0044b26e): para y cierra; devuelve si estaba sin error (DAT_004d2738 == 0).</summary>
	bool Detener();
	/// <summary>DAT_004d4460 (FUN_0044b288): pausa (DAT_004d2739 = 1).</summary>
	bool Pausar();
	/// <summary>DAT_004d4464 (FUN_0044b292): reanuda (DAT_004d2739 = 0).</summary>
	bool Reanudar();
	/// <summary>DAT_004d4468 (FUN_0044b29c): verdadero mientras la canción sigue sonando (el decodificador no llegó al final).</summary>
	bool SigueSonando();
	/// <summary>DAT_004d446c (FUN_0044b2ac): DAT_004d273a, la bandera de «cargando» con que el título parpadea sus puntos.</summary>
	bool Cargando { get; }
	/// <summary>DAT_004d4474 / DAT_004d4478 (DAT_004d2740 / DAT_004d2760): los dos campos de texto de la etiqueta del archivo.</summary>
	string Campo1 { get; }
	string Campo2 { get; }
	/// <summary>FUN_0044b2b2: arma el decodificador; falso si no hay (DAT_004c49a4 |= 1).</summary>
	bool Iniciar();
	/// <summary>FUN_0044b30a: cierra el decodificador.</summary>
	void Cerrar();
}

/// <summary>Lo que la rocola lee y escribe en el disco y el .adf: playlist.txt (FUN_004510f4, FUN_00488304, FUN_00471f90) y la lista de
/// *.mp3 (FUN_00403411).</summary>
public interface IArchivosRocola
{
	/// <summary>FUN_004510f4: las líneas de playlist.txt (vacío si no existe).</summary>
	IReadOnlyList<string> LeerLista();
	/// <summary>FUN_00403411("*.mp3", 3, "arsenal2.adf"): los .mp3 del directorio y del .adf.</summary>
	IReadOnlyList<string> ListarMp3();
	/// <summary>FUN_00488304: borra playlist.txt.</summary>
	void BorrarLista();
	/// <summary>FUN_00471f90("playlist.txt", "%s\n"): añade una línea.</summary>
	void AgregarLinea(string ruta);
}

/// <summary>Una canción de la lista ("SongObj", vtable 0x4b1738): Win 6 sin tamaño, estilo 0x400, ayuda 0x3cb, con su ruta
/// (+0x44), su nombre (+0x48) y sus banderas (+0x40: 1 = ya sonó, 2 = en pausa, 4 = no se pudo tocar o quitada).</summary>
public sealed class CancionObj : Win
{
	public byte Marca40;     // +0x40
	public readonly string Ruta;     // +0x44
	public readonly string Nombre_;  // +0x48
	readonly Rocola r;

	// FUN_00469e49: constructor de CancionObj
	public CancionObj(Interfaz ui, Rocola rocola, string ruta, string nombre)
		: base(ui, 6, 0, 0, 0, 0, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		r = rocola;
		Ruta = ruta;
		Nombre_ = nombre;
		Ayuda = 0x3cb;
	}

	/// <summary>vslot 0x8 (FUN_0046afdb).</summary>
	public override string Nombre() { Traza(0x08); return "SongObj"; }

	/// <summary>vslot 0x18 (FUN_00469f6c): la vigente en verde (con los puntos de espera si el decodificador carga), una ya tocada en gris claro,
	/// las otras en blanco, una mala en rojo; bajo el ratón fondo granate; el nombre con sombra en (X0 + 2, centro) a la izquierda (fuente 9).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		var nombre = Nombre_;
		var color = Ui.Rojo;
		if ((Marca40 & 4) == 0)
		{
			if (r.Actual == this)
			{
				color = Ui.Verde;
				if (r.Mp3.Cargando)
					nombre = r.Puntos.Con(nombre, 6, Ui.Animar);
			}
			else
				color = (Marca40 & 1) != 0 ? Ui.GrisClaro : Ui.Blanco;
		}

		if ((Estado & 4) != 0)
			p.Rectangulo(X0, Y0, X1, Y1, Ui.Granate);
		p.TextoSombra(X0 + 2, CentroY(), nombre, color, 0xd, 9, Ui.Negro);
	}

	/// <summary>vslot 0x134 (FUN_0046a00b): sin la marca de mala, borra las banderas.</summary>
	public void Limpiar()
	{
		Traza(0x134);
		if ((Marca40 & 4) == 0)
			Marca40 = 0;
	}

	/// <summary>vslot 0x138 (FUN_0046a016): si no ha sonado, la toca: con el decodificador queda vigente (la rocola deja de estar detenida y se
	/// hunde el botón de tocar, 0xbd); si no, se marca como mala.</summary>
	public void Reproducir()
	{
		Traza(0x138);
		if ((Marca40 & 1) != 0)
			return;
		if (r.Mp3.Reproducir(Ruta))
		{
			r.Banderas &= 0xfd;
			r.Actual = this;
			r.Hundir(0xbd);
			return;
		}

		Marcar();
	}

	/// <summary>vslot 0x13c (FUN_0046a053): la para (mala si el decodificador falló, si no ya tocada), suelta los botones de tocar y de pausa
	/// y olvida el título que se desplazaba.</summary>
	public void Detener()
	{
		Traza(0x13c);
		if (!r.Mp3.Detener())
			Marcar();
		else
			Marca40 |= 1;
		r.Levantar(0xbd);
		r.Levantar(0xbf);
		r.Marquesina.Olvidar();
	}

	/// <summary>vslot 0x140 (FUN_0046a0f8): mala (1 | 4); si es la vigente suelta los botones.</summary>
	public void Marcar()
	{
		Traza(0x140);
		Marca40 |= 5;
		if (r.Actual == this)
		{
			r.Levantar(0xbd);
			r.Levantar(0xbf);
		}
	}

	/// <summary>vslot 0x144 (FUN_0046a0bc): pausa.</summary>
	public void Pausar()
	{
		Traza(0x144);
		if (r.Mp3.Pausar())
		{
			Marca40 |= 2;
			r.Levantar(0xbd);
		}
	}

	/// <summary>vslot 0x148 (FUN_0046a0da): reanuda.</summary>
	public void Reanudar()
	{
		Traza(0x148);
		if (r.Mp3.Reanudar())
		{
			Marca40 &= 0xfd;
			r.Levantar(0xbf);
		}
	}

	/// <summary>vslot 0xf4 (FUN_00469ef7): con el estado 0x200 (quitarla) la para si es la vigente, se saca del panel y de la lista y se marca
	/// para borrar; si no, para la vigente y toca esta.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		if ((Estado & 0x200) != 0)
		{
			if (r.Actual == this)
			{
				Detener();
				r.Actual = null;
			}

			if (Padre is SongPanel panel)
				panel.Quitar(this);
			if (r.Lista.Contiene(this))
				r.Lista.Baja();
			Estado |= 1;
			return;
		}

		r.Actual?.Detener();
		Limpiar();
		Reproducir();
	}
}

/// <summary>FUN_0040102a: los puntos que se agregan al nombre mientras el decodificador carga (uno más cada vez que el contador de dos cuadros
/// llega a 0, hasta 6; al pasarse vuelven a cero).</summary>
public sealed class PuntosDeEspera
{
	int contador = 2;      // DAT_004b71a4 (el valor inicial del exe)
	string puntos = "";   // DAT_004c7c1c

	public string Con(string nombre, int tope, bool animar)
	{
		if (contador == 0)
		{
			contador = 2;
			puntos += ".";
			if (tope > 199)
				tope = 199;
			if (tope < puntos.Length)
				puntos = "";
		}
		else if (animar)
			contador--;
		return (nombre.Length > 199 ? nombre[..199] : nombre) + puntos;
	}
}

/// <summary>FUN_0046a11b: el título de la canción vigente desplazándose en un ancho dado: «campo1 - campo2» con diez espacios, un carácter más
/// cada vez, tomando letras hasta llenar el ancho (la fuente elegida mide cada una).</summary>
public sealed class MarquesinaRocola
{
	readonly Rocola r;
	string texto;        // DAT_004d447c
	string visible;      // DAT_004d4480
	int posicion;        // DAT_004d4484
	public MarquesinaRocola(Rocola r) => this.r = r;

	public void Olvidar() { texto = visible = null; posicion = 0; }

	/// <summary>null si no hay vigente o la etiqueta está vacía.</summary>
	public string Texto(int ancho, byte fuente)
	{
		if (r.Actual == null)
			return null;
		if (!r.Ui.TickParpadeo)
			return visible;
		if (texto == null)
		{
			if ((r.Mp3.Campo1 ?? "").Length + (r.Mp3.Campo2 ?? "").Length == 0)
				return null;
			texto = $"{r.Mp3.Campo1} - {r.Mp3.Campo2}          ";
		}

		var f = r.Ui.Fuentes;
		f.Elegir(fuente);
		var largo = texto.Length;
		var buf = new char[largo + 1];
		int i = posicion, j = 0;
		while (0 < ancho)
		{
			if (largo <= i) i = 0;
			if (largo <= j) j = 0;
			var c = texto[i++];
			ancho -= f.Avance((byte)c);
			buf[j++] = c;
		}

		visible = new string(buf, 0, Array.IndexOf(buf, '\0') < 0 ? buf.Length : Array.IndexOf(buf, '\0'));
		posicion++;
		if (largo <= posicion)
			posicion = 0;
		return visible;
	}
}

/// <summary>La rocola de MP3 del HUD (carpeta MUSIC): la lista de canciones (DAT_004d4440), la vigente (DAT_004d4450), las banderas
/// DAT_004c49a4 (1 = sin decodificador, 2 = detenida, 4 = al azar) y el contador del avance automático (DAT_004d4454). Los sonidos los hace
/// <see cref="IReproductorMp3"/>.</summary>
public sealed class Rocola
{
	public readonly Interfaz Ui;
	public readonly IReproductorMp3 Mp3;
	public readonly IArchivosRocola Archivos;
	public readonly IAzar Azar;
	public readonly ListaExe<CancionObj> Lista = new();   // DAT_004d4440
	public CancionObj Actual;                              // DAT_004d4450
	public int Banderas;                                   // DAT_004c49a4
	public int Contador;                                   // DAT_004d4454
	public byte Volumen;                                   // DAT_004d3646: el volumen de la música (0 = sin música)
	public readonly PuntosDeEspera Puntos = new();
	public readonly MarquesinaRocola Marquesina;

	public Rocola(Interfaz ui, IReproductorMp3 mp3, IArchivosRocola archivos, IAzar azar)
	{
		Ui = ui;
		Mp3 = mp3;
		Archivos = archivos;
		Azar = azar;
		Marquesina = new MarquesinaRocola(this);
	}

	/// <summary>FUN_0047d74c / FUN_0047d776: hunde o levanta un botón de la raíz por su id.</summary>
	public void Hundir(ushort id) => (Ui.Raiz as Panel)?.Buscar(id)?.Hundir();
	public void Levantar(ushort id) => (Ui.Raiz as Panel)?.Buscar(id)?.Levantar();

	/// <summary>FUN_0046ae4d: la vigente está en pausa.</summary>
	public bool EnPausa => Actual != null && (Actual.Marca40 & 2) != 0;

	/// <summary>FUN_0046ae63: hay vigente y ni en pausa ni ya tocada.</summary>
	public bool Sonando => Actual != null && (Actual.Marca40 & 3) == 0;

	/// <summary>FUN_0046ae79: suena y el decodificador llegó al final.</summary>
	public bool Termino => Sonando && !Mp3.SigueSonando();

	/// <summary>FUN_0046a11b.</summary>
	public string TextoMarquesina(int ancho, byte fuente) => Marquesina.Texto(ancho, fuente);

	/// <summary>FUN_0046adf1: para la vigente y deja la rocola detenida.</summary>
	public void Detener()
	{
		Actual?.Detener();
		Actual = null;
		Banderas |= 2;
	}

	/// <summary>FUN_0046ae12: pausa la que suena.</summary>
	public void Pausar()
	{
		if (Sonando)
			Actual.Pausar();
	}

	/// <summary>FUN_0046ae2a: tocar: quita la detención; la pausada sigue, si no pasa a la siguiente.</summary>
	public void Tocar()
	{
		Banderas &= 0xfd;
		if (EnPausa)
			Actual.Reanudar();
		else
			Siguiente();
	}

	/// <summary>FUN_0046acb7: la próxima canción (sin banderas): la última de las candidatas, o con la bandera 4 una al azar con el rand() del CRT;
	/// null si no queda ninguna.</summary>
	public CancionObj Elegir()
	{
		var candidatas = new ListaExe<CancionObj>();
		foreach (var c in Lista.Valores().ToList())
			if (c.Marca40 == 0)
				candidatas.AltaDespues(c);
		if (candidatas.Cuenta == 0)
			return null;
		if ((Banderas & 4) == 0)
			return candidatas.Cursor.Valor;
		var k = Azar.Siguiente(candidatas.Cuenta);
		candidatas.Cursor = candidatas.Inicio.Sig;
		for (; k != 0; k--)
			candidatas.Cursor = candidatas.Cursor.Sig;
		return candidatas.Cursor.Valor;
	}

	/// <summary>FUN_0046ad51: vuelve a empezar la ronda: borra las banderas de todas menos la vigente (con una sola, tampoco); falso si no hay.</summary>
	public bool Reiniciar()
	{
		if (Lista.Cuenta == 0)
			return false;
		if (Lista.Cuenta == 1)
			Actual = null;
		for (var n = Lista.Inicio.Sig; n != Lista.Fin && n != null; n = n.Sig)
			if (Actual != n.Valor)
				n.Valor.Limpiar();
		Lista.Cursor = Lista.Fin;
		return true;
	}

	/// <summary>FUN_0046adac: la siguiente canción: para la vigente y, con volumen de música, toca la próxima (si se acabaron, empieza otra
	/// ronda); si no hay, detiene.</summary>
	public void Siguiente()
	{
		Actual?.Detener();
		if (Volumen != 0)
		{
			var s = Elegir();
			if (s != null)
			{
				s.Reproducir();
				return;
			}

			if (Reiniciar())
			{
				s = Elegir();
				if (s != null)
				{
					s.Reproducir();
					return;
				}
			}
		}

		Detener();
	}

	/// <summary>FUN_0046afa4: cada cuadro animado, cada 0x4c ticks: si suena y terminó, pasa a la siguiente.</summary>
	public void Tick()
	{
		if (!Ui.Animar)
			return;
		if (Contador == 0)
		{
			Contador = 0x4b;
			if ((Banderas & 3) == 0 && Termino)
				Siguiente();
		}
		else
			Contador--;
	}

	/// <summary>FUN_0046ae98: reescribe playlist.txt con las canciones que no son malas, en orden.</summary>
	public void GuardarLista()
	{
		Archivos.BorrarLista();
		foreach (var c in Lista.Valores())
			if ((c.Marca40 & 4) == 0)
				Archivos.AgregarLinea(c.Ruta);
	}

	/// <summary>FUN_0046aeea: arma el decodificador y la lista: de playlist.txt o, si no hay, de los *.mp3; falso (con la bandera 1 o 2) si no se
	/// pudo o no hay canciones.</summary>
	public bool Iniciar()
	{
		if (!Mp3.Iniciar())
		{
			Banderas |= 1;
			return false;
		}

		var lineas = Archivos.LeerLista();
		if (lineas.Count == 0)
			lineas = Archivos.ListarMp3();
		if (lineas.Count == 0)
		{
			Banderas |= 2;
			return false;
		}

		foreach (var ruta in lineas)
			Agregar(ruta);
		return true;
	}

	/// <summary>FUN_0046ac16: una canción nueva al final de la lista; su nombre es el archivo sin carpeta ni extensión (64 letras como mucho).</summary>
	public CancionObj Agregar(string ruta)
	{
		var i = Math.Max(ruta.LastIndexOf('\\'), ruta.LastIndexOf(':'));
		var nombre = i >= 0 ? ruta[(i + 1)..] : ruta;
		if (nombre.Length > 0x3f)
			nombre = nombre[..0x3f];
		var p = nombre.LastIndexOf('.');
		if (p >= 0)
			nombre = nombre[..p];
		var c = new CancionObj(Ui, this, ruta, nombre);
		Lista.Cursor = Lista.Fin.Ant;
		Lista.AltaDespues(c);
		if ((Ui.Raiz as Panel)?.Buscar(0x109) is SongPanel panel)
			panel.Agregar(c, 10);
		return c;
	}

	/// <summary>Listado de archivos y unidades del explorador (FUN_00403411, GetLogicalDrives, GetDriveTypeA): lo pone quien arma la rocola.</summary>
	public Func<string, int, List<string>> Listar;
	public Func<uint> Unidades;
	public Func<string, uint> TipoUnidad;

	/// <summary>FUN_0046abea: abre el explorador de canciones (panel 0x108 con el patrón «*.mp3») en <paramref name="rutaInicial"/>
	/// (DAT_004c7e7c) y lo da de alta en la raíz (FUN_0047d7f4).</summary>
	public Sala.Explorador AbrirExplorador(string rutaInicial)
	{
		var e = new Sala.Explorador(Ui, "*.mp3", Ui.Azul) { Listar = Listar, Unidades = Unidades, TipoUnidad = TipoUnidad };
		e.ArmarRocola(this, rutaInicial, CerrarExplorador);
		(Ui.Raiz as Panel)?.Agregar(e);
		return e;
	}

	/// <summary>FUN_0046a7fc: el botón de cerrar del explorador: guarda la lista, marca el explorador (0x108) para borrar, devuelve a la carpeta MUSIC
	/// (0xba) su lista de canciones (0xbb en (0x14, 0x3a) de 0x6c × 0x42, renglones de 12) y, con canciones, quita la detención.</summary>
	public void CerrarExplorador()
	{
		GuardarLista();
		Ui.MarcarId(0x108);
		if (Ui.BuscarId(0xba) is Panel carpeta)
			carpeta.Agregar(SongPanel.ConFlechas(Ui, 0xbb, 0x14, 0x3a, 0x6c, 0x42, 0, Ui.Negro, Ui.Gris, Ui.Blanco, Lista, 0xc));
		if (Lista.Cuenta != 0)
			Banderas &= 0xfd;
	}

	/// <summary>FUN_0046af73: cierra: detiene, guarda la lista, destruye las canciones y cierra el decodificador.</summary>
	public void Cerrar()
	{
		Detener();
		GuardarLista();
		Lista.Cursor = Lista.Inicio.Sig;
		while (Lista.Cuenta != 0)
			Lista.Baja()?.Destruir();
		Mp3.Cerrar();
	}
}
