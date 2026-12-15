using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;
using OpenArsenal.Presentacion.Vista;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Minimapa contra el exe: datos/minimapa.json lo genera `herramientas/vista-capas.py <exe> minimapa` (FUN_00444373 fila por fila con
	// mapa, territorio, ocupación, modo y desplazamiento al azar; colores marcados: tile = 0x1000000 | tile, negro 0xeeeeee, grises
	// 0x480/0x490, rampa = índice de paleta de 8 bits rampa(dueño) + tono).
	public class MinimapaTests
	{
		sealed record Caso(int ancho, int alto, int[] mapa, int[] territorio, int[] ocupacion, int modo, int[] despl, int[] rampas, uint[] filas);

		// marcas del generador por formato: tile = 0x1000000 | tile en 32 bits y tile ^ 0x5a5a5a en los demás; negro 0xeeeeee, grises
		// 0x480/0x490 (0x48/0x49 en 8 bits); rampa = índice de paleta rampa(dueño) + tono; todo recortado a los bytes del píxel
		static uint Marca(PixelMinimapa p, int[] rampas, int bpp)
		{
			var v = p.Tipo switch
			{
				ColorMinimapa.Negro => 0xeeeeeeu,
				ColorMinimapa.Tile => bpp == 4 ? 0x1000000u | (uint)p.Valor : (uint)p.Valor ^ 0x5a5a5a,
				ColorMinimapa.Gris20 => bpp > 1 ? 0x480u : 0x48,
				ColorMinimapa.Gris40 => bpp > 1 ? 0x490u : 0x49,
				_ => (uint)(rampas[p.Valor] + p.Tono),
			};
			return bpp == 4 ? v : v & ((1u << (8 * bpp)) - 1);
		}

		// los cuatro pintores de fila (PTR_FUN_004bc3b0 según los bits de la pantalla): FUN_00443fdb 8, FUN_004440e7 16, FUN_00444203 24
		// y FUN_00444373 32 bits — el mismo color por celda en otro formato de píxel
		[Theory]
		[InlineData("minimapa.json", 4)]
		[InlineData("minimapa-24.json", 3)]
		[InlineData("minimapa-16.json", 2)]
		[InlineData("minimapa-8.json", 1)]
		public void CadaCeldaDelMinimapaTieneElColorDelExe(string archivo, int bpp)
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", archivo)));
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => c.modo == 2);
			Assert.Contains(casos, c => c.modo == 0);
			foreach (var c in casos)
			{
				int w = c.ancho, h = c.alto;
				var remake = Enumerable.Range(0, h).SelectMany(f => Minimapa.Fila(f, w, h, (x, y) => c.mapa[x + y * w], (x, y) => c.territorio[x + y * w],
					(x, y) => c.ocupacion[x + y * w] switch { 0 or -2 => -1, var v => v - 1 }, c.modo, c.despl[0], c.despl[1])).Select(p => Marca(p, c.rampas, bpp));
				Assert.Equal(c.filas, remake);
			}

			// las cuatro fuentes del color salen en los datos: sin explorar, tile, grises del modo 2 y rampas (objeto o territorio)
			var tipos = casos.SelectMany(c => Enumerable.Range(0, c.alto).SelectMany(f => Minimapa.Fila(f, c.ancho, c.alto, (x, y) => c.mapa[x + y * c.ancho],
				(x, y) => c.territorio[x + y * c.ancho], (x, y) => c.ocupacion[x + y * c.ancho] switch { 0 or -2 => -1, var v => v - 1 }, c.modo, c.despl[0],
				c.despl[1]))).Select(p => p.Tipo).Distinct().ToList();
			Assert.Equal(5, tipos.Count);
		}

		// datos/minimapa-marco.json: `vista-capas.py <exe> minimapa-marco … --casos 300 --semilla 5` (FUN_0044448b con puerta, contador,
		// mundo, posición, desplazamiento y cámara al azar; anota filas pintadas, copia del búfer y primitivas; marco 0x400c, vista 0x3988).
		sealed record CasoMarco(int[] oculta, int[] mostrada, int puerta, int visible, int contador, int[] mundo, int[] pos, int[] fin, int[] despl, int[] camara, int contador_final,
			JsonElement[][] llamadas);

		sealed class Traza : IPintor
		{
			public readonly List<string> Salida = new();
			public void Horizontal(int x0, int y, int x1, uint color) => Salida.Add($"h {x0} {y} {x1} {color}");
			public void Vertical(int x, int y0, int y1, uint color) => Salida.Add($"v {x} {y0} {y1} {color}");
			public void Rectangulo(int x0, int y0, int x1, int y1, uint color) => Salida.Add("r");
			public void Restaurar(int x0, int y0, int x1, int y1) => Salida.Add("restaurar");
			public void Texto(int x, int y, string texto, byte fuente, uint color, byte modo) => Salida.Add("t");
			public void TextoBoton(int x, int y, string texto, uint color, byte modo, byte fuente) => Salida.Add("t");
			public void Sprite(int indice, int x, int y, byte modo) => Salida.Add("s");
			public void TextoContorno(int x, int y, string texto, uint color, byte modo, byte fuente, uint contorno) => Salida.Add("t");
			public void TextoAlineado(int x, int y, string texto, uint color, byte alineacion, byte fuente) => Salida.Add("t");
			public void TextoSombra(int x, int y, string texto, uint color, byte modo, byte fuente, uint sombra) => Salida.Add("t");
			public void TextoMultilinea(int x, int y, int ancho, string texto, byte fuente, uint color, byte alineacion, bool cursor) => Salida.Add("t");
			public void SpriteRaton(int cuadro, int x, int y, byte modo) => Salida.Add("s");
		}

		[Fact]
		public void ElCuadroDelMinimapaRefrescaYDibujaLaVistaComoElExe()
		{
			var casos = JsonSerializer.Deserialize<CasoMarco[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "minimapa-marco.json")));
			Assert.NotEmpty(casos);
			// las cuatro formas de la vista: entera (marco + 4), partida en x (+6), en y (+6) y en las dos (+8), y la puerta cerrada (nada)
			Assert.Equal(new[] { 0, 11, 13, 15 }, casos.Select(c => c.llamadas.Length).Distinct().OrderBy(n => n));
			Assert.Contains(casos, c => c.contador == c.mundo[1] - 1 && c.contador_final == 0 && c.llamadas.Length > 0);
			Assert.Contains(casos, c => c.visible == 0);
			Assert.Contains(casos, c => c.visible != 0);
			foreach (var c in casos)
			{
				Assert.Equal(c.visible != 0, Minimapa.Visible(c.puerta));   // FUN_00443fce
				var oculta = Minimapa.Ocultar(c.puerta);                     // FUN_00443f96 y FUN_00443f9e
				Assert.Equal((c.oculta[0], c.oculta[1] != 0), (oculta, Minimapa.Visible(oculta)));
				var mostrada = Minimapa.Mostrar(oculta);
				Assert.Equal((c.mostrada[0], c.mostrada[1] != 0), (mostrada, Minimapa.Visible(mostrada)));
				var t = new Traza();
				var m = new Minimapa.Marco(c.pos[0], c.pos[1], c.fin[0], c.fin[1], c.despl[0], c.despl[1]);
				var fin = Minimapa.Cuadro(c.contador, c.puerta, c.mundo[0], c.mundo[1], m, c.camara[0], c.camara[1], c.camara[2], c.camara[3],
					0x400c, 0x3988, f => t.Salida.Add($"fila {f}"), (x, y, w, h) => t.Salida.Add($"copia {x} {y} {w} {h}"), t);
				Assert.Equal(c.contador_final, fin);
				Assert.Equal(c.llamadas.Select(l => string.Join(" ", l.Select(e => e.ToString()))), t.Salida);
			}
		}

		// datos/minimapa-pos.json: `vista-capas.py <exe> minimapa-pos … --casos 200 --semilla 7` (FUN_0047a842 + FUN_00443e95 con pantalla,
		// mundo y HQ del jugador local al azar; 0xffff = sin HQ).
		sealed record CasoPos(int[] pantalla, int[] mundo, int hq, int[] pos, int[] fin, int[] despl);

		[Fact]
		public void ElMinimapaVaAbajoALaDerechaYCentraElHqComoElExe()
		{
			var casos = JsonSerializer.Deserialize<CasoPos[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "minimapa-pos.json")));
			Assert.Contains(casos, c => c.hq == 0xffff);
			Assert.Contains(casos, c => c.hq != 0xffff && c.despl[0] != 0 && c.despl[1] != 0);
			foreach (var c in casos)
			{
				var m = Minimapa.Colocar(c.pantalla[0], c.pantalla[1], c.mundo[0], c.mundo[1], c.hq);
				Assert.Equal(new[] { c.pos[0], c.pos[1], c.fin[0], c.fin[1], c.despl[0], c.despl[1] }, new[] { m.X0, m.Y0, m.X1, m.Y1, m.DespX, m.DespY });
			}
		}
	
		// datos/minimapa-vista.json: `vista-capas.py <exe> minimapa-vista … --casos 400 --semilla 6` (FUN_00443aa7 en los cuatro formatos,
		// rejilla con y sin niebla, tamaños pares e impares, tabla de colores por tile al azar).
		sealed record CasoVista(int bpp, int ancho, int alto, int[] rejilla, string tabla, string imagen);

		/// <summary>La vista previa a media resolución de la ficha del selector y de la sala es la del exe byte a byte: una celda de cada dos
		/// en cada sentido, negro con niebla y si no el color de su tile, en 1, 2, 3 y 4 bytes por píxel.</summary>
		[Fact]
		public void LaVistaPreviaDelMapaEsLaDelExe()
		{
			var casos = JsonSerializer.Deserialize<CasoVista[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "minimapa-vista.json")));
			int niebla = 0, tile = 0;
			foreach (var c in casos)
			{
				var img = Minimapa.Vista(c.rejilla.Select(v => (ushort)v).ToArray(), c.ancho, c.alto, System.Convert.FromHexString(c.tabla), c.bpp);
				Assert.Equal(c.imagen, System.Convert.ToHexString(img).ToLowerInvariant());
				for (var r = 0; r < c.alto / 2; r++)
					for (var k = 0; k < c.ancho / 2; k++)
						if ((c.rejilla[2 * r * c.ancho + 2 * k] & 0xf000) != 0) niebla++; else tile++;
			}

			Assert.True(niebla > 1000 && tile > 1000 && Enumerable.Range(1, 4).All(b => casos.Count(c => c.bpp == b) > 50)
				&& casos.Any(c => c.ancho % 2 == 1) && casos.Any(c => c.alto < 2), $"sin ejercer: {niebla} con niebla, {tile} con tile");
		}
	}
}
