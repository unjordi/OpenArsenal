using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Infra;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>La captura de pantalla contra el exe: Widgets/datos/captura.json lo vuelca herramientas/widgets-exe.py captura corriendo FUN_0045cc0d
/// con el último nombre de «screen??.pcx» al azar (dígitos, letras, ninguno), la pantalla y los colores al azar, y anotando cada llamada.</summary>
public class CapturaTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "captura.json"))).RootElement;

	sealed class Disco : ISistemaArchivosEscritura
	{
		readonly string ultimo;
		public readonly Dictionary<string, byte[]> Escrito = new();
		public Disco(string ultimo) => this.ultimo = ultimo;
		public IEnumerable<(string Nombre, uint Atributos)> Carpeta(string dir) =>
			ultimo == null ? new (string, uint)[0] : new[] { (ultimo + ".pcx", 0x20u), ("otro.txt", 0x20u) };
		public byte[] Leer(string r) => null;
		public void Escribir(string r, byte[] d) => Escrito[r] = d;
		public bool Quitar(string r) => false;
		public bool Renombrar(string a, string b) => false;
	}

	/// <summary>Quien saca una captura obtiene el archivo «screenNN.pcx» siguiente al último que hay (0 y letras no cuentan, pasado 99 vuelve a 00),
	/// con el tamaño de la pantalla; el rótulo, el aviso con el nombre en amarillo y el sonido 0x44 son los del exe.</summary>
	[Fact]
	public void LaCapturaEsComoLaDelExe()
	{
		int vueltas = 0, sinArchivos = 0, conLetras = 0;
		var nombres = new HashSet<string>();
		foreach (var c in Datos.EnumerateArray())
		{
			var ll = c.GetProperty("llamadas").EnumerateArray().ToDictionary(l => l[0].GetString(), l => l.EnumerateArray().Skip(1).ToArray());
			string ultimo = c.GetProperty("ultimo").ValueKind == JsonValueKind.Null ? null : c.GetProperty("ultimo").GetString();
			uint blanco = (uint)c.GetProperty("blanco").GetInt64(), amarillo = (uint)c.GetProperty("amarillo").GetInt64();
			var ui = new Interfaz { AnchoPantalla = (short)c.GetProperty("ancho").GetInt32(), AltoPantalla = (short)c.GetProperty("alto").GetInt32(), Blanco = blanco, Amarillo = amarillo };
			var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
			ui.Raiz = raiz;
			MessageList lista = null;
			raiz.Agregar(lista = new MessageList(ui, 400, 0x96, 0x28, 200));
			var disco = new Disco(ultimo);
			var rotulos = new List<string>();
			var pixeles = new byte[ui.AnchoPantalla * ui.AltoPantalla];
			var paleta = new byte[768];
			var nombre = Captura.Tomar(ui, disco, new ListaArchivos(),
				(x, y, t, col, al, f) => rotulos.Add($"{x},{y},{t},{col},{al},{f}"), () => (pixeles, paleta), 0xffff);

			var esperado = ll["pcx"];
			Assert.Equal(esperado[0].GetString(), nombre);
			Assert.Single(rotulos);
			var cn = ll["contorno"];
			Assert.Equal($"{cn[0]},{cn[1]},{cn[2].GetString()},{cn[3]},{cn[4]},{cn[5]}", rotulos[0]);
			Assert.Equal(new[] { nombre + ".pcx" }, disco.Escrito.Keys.ToArray());
			var f = disco.Escrito[nombre + ".pcx"];
			Assert.Equal(esperado[2].GetInt32(), f[12] | f[13] << 8);
			Assert.Equal(esperado[3].GetInt32(), f[14] | f[15] << 8);
			var m = lista.Hijos.Valores().OfType<MessageObj>().Single();
			Assert.Equal(ll["aviso"][0].GetString(), m.Mensaje);
			Assert.Equal(ll["aviso"][1].GetInt64(), m.Color);
			Assert.Equal(amarillo, (uint)m.Color);
			Assert.Equal(new[] { ((ushort)0x44, -1) }, ui.Sonidos.Select(s => ((ushort)s.Item1, s.Item2)).ToArray());
			Assert.Equal(Captura.Patron, ll["listado"][0].GetString());   // el patrón que lista el exe

			nombres.Add(nombre);
			if (nombre == "screen00") vueltas++;
			if (ultimo == null) sinArchivos++;
			else if (ultimo.Skip(6).Any(ch => !char.IsDigit(ch))) conLetras++;
		}
		Assert.True(vueltas > 5 && sinArchivos > 50 && conLetras > 100 && nombres.Count >= 20,
			$"sin ejercer: {vueltas} vueltas a 00, {sinArchivos} sin archivos, {conLetras} con letras, {nombres.Count} nombres");
	}
}
