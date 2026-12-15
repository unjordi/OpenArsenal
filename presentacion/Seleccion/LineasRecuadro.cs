using System.Linq;
using OpenArsenal.Logica.Interfaz;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Presentacion.SeleccionDelJugador
{
	/// <summary>Qué arma y qué etiqueta lleva cada renglón de armas (vslots 0x368, 0x36c y 0x370) del recuadro de una unidad, según su tipo, sus
	/// banderas +0x30 y su carga +0x70.</summary>
	public static class LineasRecuadro
	{
		/// <summary>Vslot 0x40 de las unidades: llevan «Destroy it!» en su recuadro (las defensas 39–43; ningún edificio la tiene, su celda va siempre).</summary>
		public static readonly System.Collections.Generic.HashSet<int> Destruibles = new() { 39, 40, 41, 42, 43 };

		/// <summary>Vslot 0x8c por tipo de unidad: llevan renglón de impactos y celda de armas.</summary>
		public static readonly System.Collections.Generic.HashSet<int> ConVida = new() { 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 21, 22, 23, 24, 27, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 46, 47, 48, 49, 50, 51, 52, 53, 54 };

		public static (string Etiqueta, int Arma)? Arma(int vslot, int tipo, int banderas30, int carga)
		{
			var posado = tipo is >= 29 and <= 38;
			var mejorada = (banderas30 & 0x8000) != 0;
			var arma = tipo < 55 ? Unidad.Arma(tipo, banderas30) : 0;
			// la línea «Rckt: %ix» del jet 54 (0x370 = FUN_0040820c) es una de LineasPropias
			var propia = Recuadro.LineasPropias.FirstOrDefault(l => l.Vslot == vslot && l.Tipos.Contains(tipo));
			if (propia.Tipos != null)
				return (Recuadro.EtiquetaCarga(propia.Etiqueta, carga), propia.Arma);
			var porVslot = Recuadro.LineasPorVslot.FirstOrDefault(l => l.Vslot == vslot && l.Tipos.Contains(tipo));
			if (porVslot.Tipos != null)
			{
				var reg = tipo >= 0x2d ? Motor.Datos.VueloModos.Registro[tipo - 0x2d] : null;
				return (Recuadro.EtiquetaCarga(porVslot.Etiqueta, carga),
					porVslot.VslotArma switch { 0x3a0 => reg[0], 0x3a4 => reg[1], 0x3a8 => tipo is 47 or 50 ? (mejorada ? 0x19 : reg[2]) : tipo == 48 && mejorada ? reg[2] + 1 : reg[2], _ => arma });
			}

			if (posado)
				return Recuadro.LineaPosado(vslot, Motor.Datos.VueloModos.Registro[tipo - 29]);
			if (tipo is 21 or 44 && vslot == 0x36c)
				return Recuadro.LineaSubmarino(banderas30);
			if (vslot == 0x368)   // FUN_00419c9d
				return (Recuadro.EtiquetaArma(Motor.Datos.Armas.Registro[arma][26]), arma);
			return null;
		}
	}
}
