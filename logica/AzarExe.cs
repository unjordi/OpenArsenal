using System.Linq;

namespace OpenArsenal.Logica
{
	/// <summary>El generador del exe: sustractivo retardado sobre una tabla de 55 enteros (DAT_004d6524) y dos índices (DAT_004d6520,
	/// DAT_004d651c). Sembrar = FUN_00471b63; Siguiente = FUN_00471b0f. La entrada 54 de la tabla es donde la siembra guarda la semilla
	/// (_DAT_004d65fc).</summary>
	public sealed class AzarExe : IAzar
	{
		readonly int[] tabla = new int[55];
		int i, j;

		public AzarExe(int semilla = 0) => Sembrar(semilla);

		/// <summary>FUN_00471b63.</summary>
		public void Sembrar(int semilla)
		{
			i = 0;
			j = 0x1f;
			tabla[0x36] = semilla;
			int p = semilla, v = 1;
			for (var k = 0x15; k < 0x483; k += 0x15)
			{
				var siguiente = unchecked(p - v);
				tabla[k % 0x37 - 1] = v;
				p = v;
				v = siguiente;
			}

			for (var vuelta = 0; vuelta < 4; vuelta++)
				for (var n = 0; n < 0x37; n++)
					tabla[n] = unchecked(tabla[n] - tabla[(n + 0x1f) % 0x37]);
		}

		/// <summary>FUN_00471b0f: entero en [0, max); con max &lt; 2 devuelve 0 sin avanzar.</summary>
		public int Siguiente(int max)
		{
			if (max < 2)
				return 0;
			i = (i + 1) % 0x37;
			j = (j + 1) % 0x37;
			var r = unchecked(tabla[i] - tabla[j]);
			tabla[i] = r;
			return (int)((uint)r % (uint)max);
		}

		/// <summary>El estado (índices y tabla), para guardarlo y restaurarlo.</summary>
		public int[] Estado() => new[] { i, j }.Concat(tabla).ToArray();

		public void Restaurar(int[] estado)
		{
			(i, j) = (estado[0], estado[1]);
			System.Array.Copy(estado, 2, tabla, 0, 55);
		}
	}
}
