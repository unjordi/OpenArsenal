using System.Collections.Generic;
using OpenArsenal.Motor.Efectos;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Lo que el dibujo del exe crea gastando el rand() del CRT: el humo de los edificios incendiados (FUN_0040be83) y el escape
	/// del reactor del jet (FUN_00405705), y el contador +0x6e de los motores que avanza cada dibujo de un avión en vuelo.
	/// NOTA DEL REMAKE (decisión 8 del plan): en el exe lo hace cada cuadro dibujado, con el mismo rand() que la lógica y solo con lo que
	/// se ve, así que el estado del juego dependería de la cámara y de los cuadros por tick; aquí la presentación usa su propia instancia
	/// del rand() del CRT (<see cref="Crt"/>) y su propia lista de efectos (<see cref="Lista"/>), y el Motor no depende de la vista.</summary>
	public sealed class EfectosDeVista
	{
		public readonly Logica.RandCrt Crt;
		public readonly List<Efecto> Lista = new();
		readonly int anchoPx, altoPx;

		public EfectosDeVista(int anchoPx, int altoPx, uint semilla = 1) => (this.anchoPx, this.altoPx, Crt) = (anchoPx, altoPx, new Logica.RandCrt(semilla));

		/// <summary>FUN_00409e45: el edificio que se ve llama a su vslot 0x310 con +0x30 &amp; 0x800000 y el contador del recuento
		/// (DAT_004b8090) % 12 = 0 (DAT_004c8370), o con +0x30 &amp; 0x1000000 y % 6 = 0 (DAT_004c8372).</summary>
		public static bool Humea(uint banderas, int c12, int c6) =>
			(banderas & 0x800000) != 0 && c12 == 0 || (banderas & 0x1000000) != 0 && c6 == 0;

		/// <summary>FUN_0040be83 (vslot 0x310 de los 15 tipos de edificio): con h = lado·12 (16 bits), el efecto 0x81 + rand(3) en la capa 5
		/// con las banderas 0x44 (FUN_00446558) en (px − h/2 + rand(h), py − h/2 + rand(h) − 12), en ese orden de sorteos.</summary>
		public Efecto Humo(int lado, int px, int py)
		{
			var h = (short)(lado * 12);
			var mitad = (short)(h >> 1);
			var x = (short)(Crt.Siguiente(h) + (short)(px - mitad));
			var y = (short)(Crt.Siguiente(h) - 12 + (short)(py - mitad));
			var tipo = (byte)(Crt.Siguiente(3) - 0x7f);
			return Efecto.Crear(Lista, tipo, 1, x, y, 5, 0x44, 0, anchoPx, altoPx);
		}

		/// <summary>FUN_00405705 (el reactor del Jet Fighter 54): tras dibujar cada boca (<see cref="VistaUnidad.Bocas"/> en (x + dx, y +
		/// dy)), el escape 0x70 diferido 2 ticks (FUN_004465bc, banderas 0x40) en (x + dx − 4 + rand(8), y + dy − 4 + rand(8)) en la capa
		/// +9 − 1. (x, y) = su posición en px de mundo (+0x10/+0x12).</summary>
		public List<Efecto> Escape(int tipo, int x, int y, int sprite, int rumbo, uint banderas, int capa)
		{
			var salida = new List<Efecto>();
			if (tipo != 54)
				return salida;
			foreach (var (dx, dy, _) in VistaUnidad.Bocas(tipo, rumbo, banderas, sprite, true))
			{
				var rx = Crt.Siguiente(8);
				var ry = Crt.Siguiente(8);
				salida.Add(Efecto.CrearDiferido(Lista, 0x70, 1, (short)(rx - 4 + (short)(x + dx)), (short)(y + dy - 4 + ry), (byte)(capa - 1), 0x40,
					2, 0, anchoPx, altoPx));
			}

			return salida;
		}

		/// <summary>FUN_00405886 / FUN_00407f96 / FUN_00408082: tras cada dibujo el +0x6e del avión en vuelo sube 1 (byte) y vuelve a 0 al
		/// llegar a 8 (a 4 el jet 54).</summary>
		public static byte Siguiente6e(int tipo, int b6e)
		{
			var v = (byte)(b6e + 1);
			return v == (tipo == 54 ? 4 : 8) ? (byte)0 : v;
		}

		/// <summary>Un tick de la lista propia (FUN_00446280 con Efecto.TickLista).</summary>
		public void Tick() => Efecto.TickLista(Lista, anchoPx, altoPx);
	}
}
