using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using OpenArsenal.Logica.Puntuacion;
using OpenArsenal.Motor.Infra;
using OpenArsenal.Presentacion.Widgets;
using Panel = OpenArsenal.Presentacion.Widgets.Panel;

namespace OpenArsenal.Godot.Juego;

/// <summary>Las pantallas del menú principal que solo leen datos: libro de récords, enciclopedia, campañas y créditos. Si una no puede
/// armarse, el error va al log y se vuelve al menú (FlujoJuego.Segura).</summary>
sealed class PantallasJuego : ILibroRecords, IPantallaCampanas
{
	readonly FlujoJuego f;
	public PantallasJuego(FlujoJuego flujo) { f = flujo; }

	public int Estado => f.Tecla;
	public uint Banderas => f.Modificadores;
	/// <summary>FUN_00440a8b sobre los «*.acf» sueltos de recursos/V2/mapas (el .adf original no viaja).</summary>
	public IEnumerable<Campana> Campanas
	{
		get
		{
			var dir = Path.Combine(Datos.V2(), "mapas") + Path.DirectorySeparatorChar;
			var nombres = Directory.GetFiles(dir, "*.acf").Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToList();
			return OpenArsenal.Motor.Infra.Campanas.Leer(nombres, dir, n => File.Exists(n) ? File.ReadAllBytes(n) : null, null);
		}
	}
	public Action Funcion(uint funcion) => f.Pantalla(funcion);

	// El libro de récords: el archivo «records» del jugador (user://records); si falta, el libro por omisión (FUN_0046604f) que se guarda ahí.
	public LibroRecords Libro { get; } = OpenArsenal.Motor.Infra.ArchivoRecords.Cargar(OpenArsenal.Godot.Fin.RecordsJugador.Ruta);
	public int Puesto => -1;
	public Action Despues => f.Pantalla(0x00441e30);

	public void AbrirLibro(Interfaz ui)
	{
		global::Godot.GD.Print($"[openarsenal] records: {Libro.Entradas.Count} entradas");   // lo que lee la prueba del alta (herramientas/probar-records-fin.sh)
		PantallaLibro.Abrir(ui, this);
	}
	public void AbrirCampanas(Interfaz ui)
	{
		PantallaCampanasJ.Abrir(ui, this);
		var rango = (byte)f.Perfil.Rango;
		foreach (var w in ((Panel)ui.Raiz).Hijos.Valores())
			if (w is OpenArsenal.Presentacion.Sala.FilePanel fp)
				foreach (var t in fp.Lista.Hijos.Valores())
					if (t is OpenArsenal.Presentacion.Sala.TarjetaCampana tc)
					{
						tc.RangoPerfil = rango;
						var carpeta = Datos.DirTextos;
						foreach (var d in tc.Texto.Hijos.Valores())
							if (d is OpenArsenal.Presentacion.Sala.DocumentoWin doc && File.Exists(carpeta + tc.Campana.Nombre + "." + Datos.Lengua))
								doc.TextoDocumento = OpenArsenal.Motor.Infra.DocumentoAdf.Cargar(tc.Campana.Nombre + "." + Datos.Lengua, carpeta, n => File.Exists(n) ? File.ReadAllBytes(n) : null, null, doc.Datos);
						tc.AlElegir = escenario => Flujo.Programar(ui, 0x40, 0x40, 4, () => f.EmpezarEscenarioDeCampania(Path.Combine(Datos.V2(), "mapas", escenario)));   // FUN_00440f07: la carpeta sale (0x40 → 0x40, modo 4) y sigue ~FUN_0044109e
					}
	}

	/// <summary>La enciclopedia: las tablas del exe que viajan con el juego (Datos.TablasEnciclopedia) y el texto «encyclo» de la copia del jugador.</summary>
	public void AbrirEnciclopedia(Interfaz ui) => Enciclopedia.Abrir(ui, new EnciclopediaJuego(Datos.Texto("encyclo"), f));

	sealed class EnciclopediaJuego : IEnciclopedia
	{
		readonly System.Text.Json.JsonElement tablas;
		readonly string[] textos;
		readonly FlujoJuego f;
		public EnciclopediaJuego(string archivoTextos, FlujoJuego flujo)
		{
			f = flujo;
			tablas = Datos.TablasEnciclopedia();
			textos = File.ReadAllText(archivoTextos, System.Text.Encoding.Latin1).Split("\r\n").Select(l => l.Replace('#', '\r')).ToArray();
		}
		byte[] Bytes(string t, int i) => tablas.GetProperty(t)[i].EnumerateArray().Select(v => (byte)v.GetInt32()).ToArray();
		public byte[] Unidad(int tipo) => Bytes("unidades", tipo);
		public byte[] Avion(int tipo) => Bytes("aviones", tipo - 0x2d);
		public byte[] Arma(int n) => Bytes("armas", n);
		public string Texto(int id) => id < textos.Length ? textos[id] : "";
		public int Estado => f.Tecla;
		public Action Funcion(uint funcion) => f.Pantalla(funcion);
	}
}

/// <summary>Campañas: FilePanel + aviso «pulsa una tecla» (PantallaCampanas.Abrir) con los datos de <see cref="PantallasJuego"/>.</summary>
static class PantallaCampanasJ
{
	public static void Abrir(Interfaz ui, IPantallaCampanas d) => OpenArsenal.Presentacion.Widgets.PantallaCampanas.Abrir(ui, d);
}
