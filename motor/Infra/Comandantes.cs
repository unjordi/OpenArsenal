using System.Collections.Generic;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Los comandantes de la sala (tabla 0x4c32a0, <see cref="DatosInfra.Comandantes"/>: 18 registros de 0x2f B) aplicados al registro
	/// del jugador (DAT_004c84b8 + j·0x54).</summary>
	public static class Comandantes
	{
		public const int Largo = 0x2f, Registro = 0x54, Cantidad = 18;

		/// <summary>FUN_00443250: el índice de la primera nacionalidad de la lista (su texto empieza en el byte 8 de cada entrada) que empata
		/// con <paramref name="texto"/> en sus primeros 14 caracteres (strncmp); 0 si ninguna.</summary>
		public static ushort BaseDeNombres(byte[] texto, int desde, IReadOnlyList<byte[]> entradas)
		{
			for (var i = 0; i < entradas.Count; i++)
				if (Iguales14(texto, desde, entradas[i], 8))
					return (ushort)i;
			return 0;
		}

		static bool Iguales14(byte[] a, int ia, byte[] b, int ib)
		{
			for (var n = 0; n < 0xe; n++)
			{
				var x = ia + n < a.Length ? a[ia + n] : 0;
				var y = ib + n < b.Length ? b[ib + n] : 0;
				if (x != y)
					return false;
				if (x == 0)
					return true;
			}

			return true;
		}

		static void Copiar(byte[] destino, int d, byte[] origen, int o)
		{
			byte c;
			do
				destino[d++] = c = origen[o++];
			while (c != 0);
		}

		/// <summary>FUN_0045ce30 (jugador, índice de comandante 0…0x11): nombre (+0x15) y nacionalidad (+6) con strcpy en ese orden (una
		/// nacionalidad de 15 o más caracteres pisa el principio del nombre), base de nombres (+5, <see cref="BaseDeNombres"/>), comandante
		/// k + 0x28 (+4), nación (+3), la nación al HQ del jugador (vslot 0x334 del primer edificio tipo 10 suyo, si lo hay) y la personalidad:
		/// +0x3e ← +0x2b, +0x3d ← +0x2c, +0x3c ← +0x2d, +0x49 ← +0x29, +0x4a ← +0x2a, +0x3f ← +0x2e (umbral de reparación).</summary>
		public static void Aplicar(byte[] registro, int desde, byte k, IReadOnlyList<byte[]> nacionalidades, System.Action<byte> nacionAlHq)
		{
			var t = DatosInfra.Comandantes;
			var c = k * Largo;
			Copiar(registro, desde + 0x15, t, c);
			Copiar(registro, desde + 6, t, c + 0x14);
			registro[desde + 5] = (byte)BaseDeNombres(t, c + 0x14, nacionalidades);
			registro[desde + 4] = (byte)(k + 0x28);
			registro[desde + 3] = t[c + 0x28];
			nacionAlHq?.Invoke(t[c + 0x28]);
			registro[desde + 0x3e] = t[c + 0x2b];
			registro[desde + 0x3d] = t[c + 0x2c];
			registro[desde + 0x3c] = t[c + 0x2d];
			registro[desde + 0x49] = t[c + 0x29];
			registro[desde + 0x4a] = t[c + 0x2a];
			registro[desde + 0x3f] = t[c + 0x2e];
		}
	}
}
