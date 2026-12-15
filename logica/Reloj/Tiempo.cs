namespace OpenArsenal.Logica.Reloj
{
	public static class Tiempo
	{
		// TIEMPO EN TEXTO (FUN_004717a0): segundos → "%idays " (días) + "%ih " (horas) + "%imn " (minutos) + "%is" (segundos), cada
		// parte solo si no es 0 (0 segundos da el texto vacío).
		public static string Texto(uint segundos)
		{
			uint d = segundos / 0x15180, resto = segundos % 0x15180, h = resto / 0xe10, r = resto % 0xe10, m = r / 0x3c, s = r % 0x3c;
			var t = "";
			if (d != 0) t = $"{d}days ";
			if (h != 0) t = $"{t}{h}h ";
			if (m != 0) t = $"{t}{m}mn ";
			if (s != 0) t = $"{t}{s}s";
			return t;
		}
	}
}
