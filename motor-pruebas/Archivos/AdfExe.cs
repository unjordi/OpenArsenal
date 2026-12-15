using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>El contenedor .adf de prueba y lo que el exe hace con él (datos/adf.json, `diferencial/captura_adf.py <exe> arsenal2.adf`): los
	/// registros 117 y 196 de arsenal2.adf (origin.txt y arsen2_002.adu) y lo que FUN_00401768 descomprime de cada uno.</summary>
	static class AdfExe
	{
		public static readonly JsonElement Raiz = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "datos", "adf.json"))).RootElement;

		public static string Origen => Raiz.GetProperty("origen").GetString();
		public static string Adf => Raiz.GetProperty("adf").GetString();
		public static string Adu => Adf[Origen.Length..];
		public static byte[] Bytes => Convert.FromHexString(Adf);

		/// <summary>Lo que el exe descomprime del registro k (0 = origin.txt, 1 = arsen2_002.adu), en hexadecimal mayúsculo.</summary>
		public static string DatosHex(int k) => Raiz.GetProperty("registros")[k].GetProperty("datos").GetString().ToUpperInvariant();
	}
}
