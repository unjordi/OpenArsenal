using System;
using System.Linq;
using System.Text.Json;

namespace OpenArsenal.Presentacion.Actualizacion;

/// <summary>Una versión publicada en GitHub: su número, su página y el instalador de este sistema.</summary>
public sealed record Publicacion(string Version, string Pagina, Instalador Instalador)
{
	/// <summary>La respuesta de <c>releases/latest</c>. <paramref name="sufijo"/> es el final del nombre del instalador de este sistema («-windows-x64.exe»); null si el
	/// sistema no tiene. Sin ese instalador, o si GitHub no da su huella sha256, queda null: no se instala nada que no se pueda comprobar.</summary>
	public static Publicacion Leer(string json, string sufijo)
	{
		using var doc = JsonDocument.Parse(json);
		var r = doc.RootElement;
		Instalador instalador = null;
		if (sufijo != null)
			foreach (var a in r.GetProperty("assets").EnumerateArray())
				if (a.GetProperty("name").GetString() is { } n && n.EndsWith(sufijo, StringComparison.Ordinal) && NombreSeguro(n)
					&& a.TryGetProperty("digest", out var d) && d.ValueKind == JsonValueKind.String && d.GetString() is { Length: 71 } h && h.StartsWith("sha256:", StringComparison.Ordinal))
					instalador = new Instalador(n, a.GetProperty("url").GetString(), a.GetProperty("size").GetInt64(), h[7..].ToLowerInvariant());
		return new Publicacion(r.GetProperty("tag_name").GetString()!.TrimStart('v'), r.GetProperty("html_url").GetString(), instalador);
	}

	/// <summary>¿<paramref name="a"/> es posterior a <paramref name="b"/>? Por números («0.2.10» es posterior a «0.2.9»); lo que no es una versión nunca lo es.</summary>
	public static bool Posterior(string a, string b)
	{
		if (Partes(a) is not { } x || Partes(b) is not { } y)
			return false;
		for (var i = 0; i < Math.Max(x.Length, y.Length); i++)
		{
			var (p, q) = (i < x.Length ? x[i] : 0, i < y.Length ? y[i] : 0);
			if (p != q)
				return p > q;
		}

		return false;
	}

	static int[] Partes(string v)
	{
		var t = v?.Split('.');
		var n = t?.Select(p => int.TryParse(p, System.Globalization.NumberStyles.None, null, out var k) ? k : -1).ToArray();
		return n == null || n.Contains(-1) ? null : n;
	}

	/// <summary>El nombre se usa para el archivo descargado: solo letras, números, punto, guion y guion bajo.</summary>
	static bool NombreSeguro(string n) => n.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_');
}

/// <summary>El instalador de una versión: de dónde se baja, cuánto mide y la huella que tiene que dar.</summary>
public sealed record Instalador(string Nombre, string Url, long Bytes, string Sha256);
