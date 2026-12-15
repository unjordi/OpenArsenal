using System.Collections.Generic;

namespace OpenArsenal.Logica.Unidades
{
	// ONDAS (Atomic-Wave / Toxic-Wave, tipo +0x1c; la Toxic = 0x28) y NAPALM de la Fire-Bomb. Posiciones en píxeles; celda = px / 24.
	public static class Onda
	{
		public const int TipoToxica = 0x28;

		// ANILLO (FUN_00444ce3, tick de la onda): recorrido r = total (+0x2a) − restante (+0x28); con r ≠ 0, paso = total · 5 / r grados y
		// 360 / paso puntos; el k-ésimo, en el ángulo k · paso: x = cos·r + azar(8) + cx − 4, y = (sen·r) · 7 / 10 + cy − 4 + azar(8)
		// (seno entero del exe, FUN_00471db0/00471d5d; azar de x antes que el de y). En cada punto: explosión, daño del arma al objeto de
		// la celda (vslot 0x178) y, en la Toxic, contaminación (vslot 0x17c); en celda de semilla la Toxic mata la planta (FUN_00472aa3) y
		// la atómica rasura (FUN_004329fc).
		public static List<(int X, int Y)> Anillo(int total, int restante, int cx, int cy, IAzar azar) =>
			new List<(int, int)>(Puntos(total, restante, cx, cy, azar));

		// Los mismos puntos, sorteados uno a uno al pedirlos: el exe aplica el efecto y el golpe de cada punto antes de sortear el
		// siguiente (un golpe que mata sortea los fragmentos de la muerte a media vuelta).
		public static IEnumerable<(int X, int Y)> Puntos(int total, int restante, int cx, int cy, IAzar azar)
		{
			var r = (ushort)total - (ushort)restante;
			if (r == 0)
				yield break;
			var paso = (int)((uint)(ushort)total * 5 / r);
			var n = 360 / paso;
			var a = 0;
			for (var k = 0; k < n; k++, a += paso)
			{
				var x = (short)(Trig.Seno((short)(a + 90), r) + azar.Siguiente(8) + cx - 4);
				var y = (short)((short)(Trig.Seno((short)a, r) * 7 / 10) + cy - 4 + azar.Siguiente(8));
				yield return (x, y);
			}
		}


		// NAPALM (FUN_00444e51): su lugar ± 4 px (azar de juego, FUN_00471b0f: x y luego y); explosión de fuego 0x85 + visual(2); daño
		// del arma al objeto de la celda; en celda de semilla rasura; en banda 4 (bosque, FUN_004320b1) enciende un fuego (efecto 0x75 +
		// visual(2), duración 4 + visual(5), sorteando la duración antes que el tipo). visual = rand() de la CRT (FUN_00471bd9).
		public readonly struct Quema
		{
			public readonly int X, Y, Explosion;
			public readonly (int Efecto, int Duracion)? Fuego;
			public Quema(int x, int y, int e, (int, int)? f) { X = x; Y = y; Explosion = e; Fuego = f; }
		}

		public static Quema Napalm(int px, int py, IAzar azar, IAzar visual, System.Func<int, int, int> banda)
		{
			var x = (short)(azar.Siguiente(8) + px - 4);
			var y = (short)(azar.Siguiente(8) + py - 4);
			var explosion = 0x85 + visual.Siguiente(2);
			(int, int)? fuego = null;
			if ((byte)banda(x / 0x18, y / 0x18) == 4)
			{
				var duracion = 4 + visual.Siguiente(5);
				fuego = (0x75 + visual.Siguiente(2), duracion);
			}
			return new Quema(x, y, explosion, fuego);
		}
	}
}
