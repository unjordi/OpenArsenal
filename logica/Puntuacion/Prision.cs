using System;

namespace OpenArsenal.Logica.Puntuacion
{
	/// <summary>La fecha de liberación del perfil contra el reloj (FUN_0045cf95): la ficha de la carrera enseña la reja y el menú oculta el
	/// botón «Play» mientras la hora actual sea anterior a la fecha de liberación (DAT_004d40bb día, DAT_004d40bc mes, DAT_004d40bd año:
	/// <see cref="PerfilApf.DiploFecha"/> 3–5), convertida con el mktime de la CRT del exe (FUN_004893ee en hora local, <c>tm_isdst = 0</c>,
	/// 00:00:00).</summary>
	public static class Prision
	{
		// DAT_004c6be8: días acumulados antes de cada mes menos 1 (año común; la constante de FUN_004893ee compensa el −1)
		static readonly int[] Acumulados = { -1, 30, 58, 89, 119, 150, 180, 211, 242, 272, 303, 333 };

		/// <summary>La hora del sistema (FUN_0048832e: segundos desde 1970 en 32 bits). Se puede sustituir en las pruebas.</summary>
		public static Func<int> Ahora = () => unchecked((int)DateTimeOffset.UtcNow.ToUnixTimeSeconds());

		/// <summary>DAT_004c6b04 (_timezone): segundos al oeste de UTC de la hora local estándar. Se puede sustituir en las pruebas.</summary>
		public static Func<int> Zona = () => -(int)TimeZoneInfo.Local.BaseUtcOffset.TotalSeconds;

		/// <summary>FUN_004893ee(tm, 1) con la hora en 0:0:0 y <c>tm_isdst = 0</c>: los segundos desde 1970 de ese día en hora local, o −1 si
		/// el año queda fuera de 1969–2039, algún paso desborda 32 bits o el instante local es negativo (localtime lo rechaza).
		/// <paramref name="zona"/> es DAT_004c6b04.</summary>
		public static int Mktime(int dia, int mes, int anio, int zona)
		{
			unchecked
			{
				int a = anio;
				if (!(0x44 < a && a < 0x8c))
					return -1;
				int m = mes;
				if (m < 0 || m > 0xb)
				{
					a += m / 0xc;
					m %= 0xc;
					if (m < 0)
					{
						a--;
						m += 0xc;
					}

					if (a < 0x45 || 0x8b < a)
						return -1;
				}

				int d = Acumulados[m];
				if ((a & 3) == 0 && 1 < m)
					d++;
				int dias = a * 0x16d - 0x63df + d + ((a - 1) >> 2);
				int s5 = dias + dia;
				if (dias < 0)
				{
					if (dia < 0 && -1 < s5)
						return -1;
				}
				else if (-1 < dia && s5 < 0)
					return -1;

				// días → horas → minutos → segundos (hora, minuto y segundo valen 0): cada producto se comprueba contra el desborde
				int horas = s5 * 0x18;
				if (!(s5 == 0 || horas / s5 == 0x18))
					return -1;
				int minutos = horas * 0x3c;
				if (!(horas == 0 || minutos / horas == 0x3c))
					return -1;
				int segundos = minutos * 0x3c;
				if (!(minutos == 0 || segundos / minutos == 0x3c))
					return -1;
				segundos += zona;
				return segundos < 0 ? -1 : segundos;   // localtime (FUN_00489668) devuelve NULL con un instante negativo
			}
		}

		/// <summary>FUN_0045cf95 con el reloj y la zona dados: ¿la hora actual es anterior a la fecha de liberación?</summary>
		public static bool EnPrision(byte dia, byte mes, byte anio, int ahora, int zona) => ahora < Mktime(dia, mes, anio, zona);

		/// <summary>FUN_0045cf95 del perfil (su fecha en <see cref="PerfilApf.DiploFecha"/> 3–5) con el reloj y la zona del sistema.</summary>
		public static bool EnPrision(PerfilApf perfil) => EnPrision(perfil.DiploFecha[3], perfil.DiploFecha[4], perfil.DiploFecha[5], Ahora(), Zona());
	}
}
