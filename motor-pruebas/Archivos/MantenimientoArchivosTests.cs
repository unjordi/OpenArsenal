using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Mantenimiento al arrancar (Infra.MantenimientoArchivos.AlArrancar = FUN_00403803) con lo que deja el exe en Unicorn sobre la misma
	// carpeta (diferencial/prueba_adf.py, arranques): un .far con 52 .agf y un partida.gam, y sueltos x.gam (cabecera partida.gam),
	// y.apf (cabecera jugador.apf) y z.map sin cabecera.
	public class MantenimientoArchivosTests
	{
		sealed class Disco : ISistemaArchivosEscritura
		{
			public readonly Dictionary<string, byte[]> A = new();
			public IEnumerable<(string Nombre, uint Atributos)> Carpeta(string d) => d == "" ? A.Keys.Select(n => (n, 0x20u)).ToList() : null;
			public byte[] Leer(string r) => A.TryGetValue(r, out var d) ? (byte[])d.Clone() : null;
			public void Escribir(string r, byte[] d) => A[r] = d;
			public bool Quitar(string r) => A.Remove(r);

			public bool Renombrar(string a, string b)
			{
				if (!A.ContainsKey(a) || A.ContainsKey(b))
					return false;
				A[b] = A[a];
				return A.Remove(a);
			}
		}

		static byte[] Registro(string nombre, string datos)
		{
			var d = System.Text.Encoding.Latin1.GetBytes(datos);
			var z = new MemoryStream();
			using (var c = new ZLibStream(z, CompressionLevel.Optimal, true))
				c.Write(d);
			return Adf.Etiqueta(nombre).Concat(new byte[] { 0 }).Concat(BitConverter.GetBytes(d.Length))
				.Concat(BitConverter.GetBytes((int)z.Length)).Concat(z.ToArray()).ToArray();
		}

		[Fact]
		public void AlArrancarComoElExe()
		{
			var fs = new Disco();
			fs.A["arsenal2.far"] = Enumerable.Range(0, 52).SelectMany(i => Registro($"m{i:000}.agf", ((char)i).ToString()))
				.Concat(Registro("partida.gam", "anterior")).ToArray();
			fs.A["x.gam"] = Registro("partida.gam", "nueva");
			fs.A["y.apf"] = Registro("jugador.apf", "perfil");
			fs.A["z.map"] = System.Text.Encoding.Latin1.GetBytes("sin cabecera");
			MantenimientoArchivos.AlArrancar(fs);
			Assert.Equal(new[] { "arsenal2.far", "jugador.apf", "z.map" }, fs.A.Keys.OrderBy(k => k, StringComparer.Ordinal));
			var far = new Adf(fs.A["arsenal2.far"]);
			var nombres = far.Registros.Select(r => r.Nombre).ToArray();
			Assert.Equal(54, nombres.Length);
			Assert.Equal(new[] { "~000.agf", "~001.agf", "m002.agf" }, nombres[..3]);   // sólo quedan 50 .agf
			Assert.Equal(new[] { "m051.agf", "~artida.gam", "partida.gam" }, nombres[^3..]);   // el .gam viejo se borra y el suelto se anexa
			Assert.Equal("nueva", System.Text.Encoding.Latin1.GetString(far.Extraer(far.Registros[^1])));
		}
	}
}
