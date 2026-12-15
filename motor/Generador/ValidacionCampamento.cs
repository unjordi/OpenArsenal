using System;
using System.Collections.Generic;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor.Generador
{
	/// <summary>La validación de los campamentos de un escenario (FUN_00433f69 por campamento y FUN_004341d6 para los 8). Cada fallo escribe su mensaje
	/// en la bitácora de errores (FUN_00471f5a → error.trc) y la función devuelve 0.</summary>
	public static class ValidacionCampamento
	{
		/// <summary>FUN_00433f69: 0xff = el campamento no tiene base (válido salvo el 0, el del jugador) · 1 = válido · 0 = falló (con su mensaje).
		/// Los edificios se cuentan por su dueño original (+0x1d); <paramref name="unidadesCedidas"/> da las unidades del campamento que no son defensa
		/// o llevan +0x33 &amp; 0x80.</summary>
		public static int Campamento(int j, IEnumerable<Edificio> edificios, Func<int, int> unidadesCedidas, Action<string> error)
		{
			var cuenta = new int[15];
			var total = 0;
			var tope = 10;
			foreach (var e in edificios)
			{
				if ((e.DuenoOriginal & 0xff) != j)
					continue;
				total++;
				cuenta[e.Tipo]++;
				if (e.Tipo != 6)
					tope++;
			}

			if (total == 0)
			{
				if (j != 0)
					return 0xff;
				error("Camp 0 (player camp) has no base");
				return 0;
			}

			string Falla(int cuantos, string que, string limite) => $"Camp {j} has {cuantos} {que}, {limite}";
			string mensaje = null;
			if (cuenta[10] == 0) mensaje = $"Camp {j} has no HQ";
			else if (cuenta[10] >= 2) mensaje = $"Camp {j} has more than one HQ";
			else if (cuenta[1] < 2) mensaje = Falla(cuenta[1], "factories", "min = 2");
			else if (cuenta[1] >= 8) mensaje = Falla(cuenta[1], "factories", "max = 7");
			else if (cuenta[3] < 2) mensaje = Falla(cuenta[3], "shipyards", "min = 2");
			else if (cuenta[3] >= 5) mensaje = Falla(cuenta[3], "shipyards", "max = 4");
			else if (cuenta[0] < 12) mensaje = Falla(cuenta[0], "houses", "min = 12");
			else if (cuenta[2] < 2) mensaje = Falla(cuenta[2], "furnaces", "min = 2");
			else if (cuenta[2] >= 7) mensaje = Falla(cuenta[2], "furnaces", "max = 6");
			else if (cuenta[5] < 2) mensaje = Falla(cuenta[5], "refineries", "min = 2");
			else if (cuenta[5] >= 5) mensaje = Falla(cuenta[5], "refineries", "max = 4");
			else if (cuenta[4] < 2) mensaje = Falla(cuenta[4], "airfields", "min = 2");
			else if (cuenta[4] >= 8) mensaje = Falla(cuenta[4], "airfields", "max = 7");
			else if ((ushort)tope < cuenta[6]) mensaje = $"Camp {j} has {cuenta[6]} bunkers, max = {tope}";
			else if (unidadesCedidas(j) > 10) mensaje = $"Camp {j} has more than 10 given units";
			if (mensaje == null)
				return 1;
			error(mensaje);
			return 0;
		}

		/// <summary>FUN_004341d6: devuelve el primer campamento que falla o 0xff si todo está bien (deja en <paramref name="bases"/> cuántos campamentos
		/// tienen base, DAT_004ca11c); con menos de 2 bases falla con su mensaje.</summary>
		public static int Escenario(IReadOnlyList<Edificio> edificios, Func<int, int> unidadesCedidas, Action<string> error, out int bases)
		{
			bases = 0;
			var n = 0;
			for (var j = 0; j < 8; j++)
			{
				var r = Campamento(j, edificios, unidadesCedidas, error);
				if (r == 0)
					return j;
				if (r != 0xff)
					n++;
			}

			if (n < 2)
			{
				error("There are less than 2 bases");
				return 0;
			}

			bases = n;
			return 0xff;
		}
	}
}
