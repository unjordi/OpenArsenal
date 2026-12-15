using System;

namespace OpenArsenal.Motor.Generador
{
	/// <summary>Quien ejecuta los pasos de la canalización del generador: cada paso es la función del exe en esa dirección (con sus argumentos) y el eco es una línea de
	/// progreso en la ventana de eco (FUN_004348b5).</summary>
	public interface IPasosGenerador
	{
		/// <summary>Ejecuta el paso del exe en esa dirección; devuelve lo que ese paso entrega (0 si nada).</summary>
		int Llamar(uint funcion, params int[] argumentos);
		/// <summary>FUN_004348b5(texto, 0xf5).</summary>
		void Eco(string texto);
		/// <summary>FUN_0045c8ed(archivo, bandas, ancho, alto): escribe la imagen de las bandas del mapa.</summary>
		void Captura(int archivo, byte[] bandas, int ancho, int alto);
	}

	/// <summary>Los dos recorridos completos del generador de mapas y la captura de bandas, en el orden y con las líneas de progreso del exe.</summary>
	public static class Canalizacion
	{
		/// <summary>FUN_0043b924(<paramref name="desdeAlturas"/>, <paramref name="playas"/>): con alturas, las pasa a tiles (FUN_00434cd5); tilea lo generado (FUN_00434ffc) y re-tilea
		/// (FUN_004320d1(0, 0)); ríos (FUN_0043cca5, FUN_0043d05d), zonas (FUN_00431ced) y cierre (FUN_0043d5f3); minas (FUN_00435ecd), plataformas (FUN_00436118), montañas
		/// (FUN_0043e4ac), llanuras (FUN_0043e295), rocas (FUN_0043e5aa) y bosque (FUN_00472a3f), cada uno con su línea; con playas, las dibuja (FUN_0043d8bb); cierre otra vez y
		/// la investigación completa (FUN_0046115e).</summary>
		public static void Mapa(IPasosGenerador p, bool desdeAlturas, bool playas)
		{
			if (desdeAlturas)
				p.Llamar(0x00434cd5);
			p.Llamar(0x00434ffc);
			p.Llamar(0x004320d1, 0, 0);
			p.Eco("stream rivers");
			p.Llamar(0x0043cca5);
			p.Llamar(0x0043d05d);
			p.Llamar(0x00431ced);
			p.Llamar(0x0043d5f3);
			p.Eco("drill mine pits");
			p.Llamar(0x00435ecd);
			p.Eco("sink oil platforms");
			p.Llamar(0x00436118);
			p.Eco("rise mountains");
			p.Llamar(0x0043e4ac);
			p.Eco("flatten plains");
			p.Llamar(0x0043e295);
			p.Eco("spread rocks");
			p.Llamar(0x0043e5aa);
			p.Eco("plant forest");
			p.Llamar(0x00472a3f);
			if (playas)
			{
				p.Eco("draw beaches");
				p.Llamar(0x0043d8bb);
			}

			p.Llamar(0x0043d5f3);
			p.Llamar(0x0046115e);
			p.Eco("done");
		}

		/// <summary>FUN_0043bbcb: limpia la partida (FUN_0044696f, FUN_0043597f), tilea (FUN_00434ffc, FUN_004320d1(0, 0)), zonas y cierre, minas, plataformas, montañas, llanuras,
		/// rocas y bosque con sus líneas, cierre, campamentos (FUN_004393f4), su optimización (FUN_0043a722) y el ratón otra vez (FUN_00446959).</summary>
		public static void ConCampamentos(IPasosGenerador p)
		{
			p.Llamar(0x0044696f);
			p.Llamar(0x0043597f);
			p.Llamar(0x00434ffc);
			p.Llamar(0x004320d1, 0, 0);
			p.Llamar(0x00431ced);
			p.Llamar(0x0043d5f3);
			p.Eco("drill mine pits");
			p.Llamar(0x00435ecd);
			p.Eco("sink oil platforms");
			p.Llamar(0x00436118);
			p.Eco("rise mountains");
			p.Llamar(0x0043e4ac);
			p.Eco("flatten plains");
			p.Llamar(0x0043e295);
			p.Eco("spread rocks");
			p.Llamar(0x0043e5aa);
			p.Eco("plant forest");
			p.Llamar(0x00472a3f);
			p.Llamar(0x0043d5f3);
			p.Llamar(0x004393f4);
			p.Eco("optimize camps");
			p.Llamar(0x0043a722);
			p.Eco("done");
			p.Llamar(0x00446959);
		}
	
		/// <summary>FUN_0043ba52 (el botón 0x114 de la pantalla del generador): apaga el ratón (FUN_0044696f), vacía el eco (FUN_004348b5 sin texto), limpia la partida
		/// (FUN_0043597f), convierte las costas (FUN_004373b0), recalcula las zonas (FUN_00431ced), busca los campamentos otra vez (FUN_004393f4) y enciende el ratón
		/// (FUN_00446959).</summary>
		public static void RehacerCampamentos(IPasosGenerador p)
		{
			p.Llamar(0x0044696f);
			p.Eco(null);
			p.Llamar(0x0043597f);
			p.Llamar(0x004373b0);
			p.Llamar(0x00431ced);
			p.Llamar(0x004393f4);
			p.Llamar(0x00446959);
		}

		/// <summary>FUN_0043be6a(archivo): la paleta de las ocho bandas (FUN_0043be48 sobre DAT_004d3cc4; el resto de los 256 colores en rojo 0xff, 0, 0), la banda de cada celda
		/// del mapa fila a fila (FUN_004320b1) escrita como imagen (FUN_0045c8ed) y la pantalla repuesta (FUN_0043f1b0, FUN_0045a638 con lo que entrega).</summary>
		public static void CapturaDeBandas(IPasosGenerador p, Mundo m, int archivo)
		{
			(int R, int G, int B)[] paleta = { (0xd, 0x11, 0x1a), (0x13, 0x19, 0x26), (0x19, 0x22, 0x32), (0x20, 0x2a, 0x3f), (0x33, 0x29, 0x14), (0x2a, 0x21, 0x10), (0x20, 0x19, 0xd), (0x16, 0x12, 9) };
			for (var i = 0; i < 8; i++)
				p.Llamar(0x0043be48, 0x004d3cc4, i, paleta[i].R, paleta[i].G, paleta[i].B);
			for (var i = 8; i < 0x100; i++)
				p.Llamar(0x0043be48, 0x004d3cc4, i, 0xff, 0, 0);
			var bandas = new byte[m.Ancho * m.Alto];
			for (var y = 0; y < m.Alto; y++)
				for (var x = 0; x < m.Ancho; x++)
					bandas[y * m.Ancho + x] = (byte)Logica.Terreno.TerrenoMutable.Banda(m.Celda(x, y) & 0xff);
			p.Captura(archivo, bandas, m.Ancho, m.Alto);
			var pantalla = p.Llamar(0x0043f1b0);
			p.Llamar(0x0045a638, pantalla);
		}
}
}
