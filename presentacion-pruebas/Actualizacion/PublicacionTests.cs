using System;
using System.IO;
using OpenArsenal.Presentacion.Actualizacion;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Actualizacion;

/// <summary>Qué versión se ofrece y qué instalador se baja. <c>datos/latest.json</c> es la respuesta real de GitHub para la 0.2.2.</summary>
public class PublicacionTests
{
	static string Respuesta => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Actualizacion", "datos", "latest.json"));

	[Theory]
	[InlineData("-windows-x64.exe", "OpenArsenal-0.2.2-windows-x64.exe", 52813549, "93bebc919284e9c54e05e436351da88a82be55e0783232f5bdfd2d2af58ce744")]
	[InlineData("-macos-arm64.dmg", "OpenArsenal-0.2.2-macos-arm64.dmg", 68851731, "1133b002d77fd62255073dda5af7297fe13db8612c0b7a54236b0fa1542f375e")]
	[InlineData("-linux-x64.sh", "OpenArsenal-0.2.2-linux-x64.sh", 62995212, "9f1c5d61dbeea70bbf65091aa2b62039510db070d0ffa395f6ca9a1cc18fa887")]
	public void Cada_sistema_baja_su_instalador_con_su_huella(string sufijo, string nombre, long bytes, string sha)
	{
		var p = Publicacion.Leer(Respuesta, sufijo);
		Assert.Equal("0.2.2", p.Version);
		Assert.Equal("https://github.com/unjordi/OpenArsenal/releases/tag/v0.2.2", p.Pagina);
		Assert.Equal((nombre, bytes, sha), (p.Instalador.Nombre, p.Instalador.Bytes, p.Instalador.Sha256));
	}

	[Fact]
	public void Sin_instalador_para_el_sistema_queda_la_pagina()
	{
		Assert.Null(Publicacion.Leer(Respuesta, "-android.apk").Instalador);
		Assert.Null(Publicacion.Leer(Respuesta, null).Instalador);
	}

	[Theory]
	[InlineData("\"sha256:93bebc919284e9c54e05e436351da88a82be55e0783232f5bdfd2d2af58ce744\"", "null")]      // GitHub no dio huella
	[InlineData("OpenArsenal-0.2.2-windows-x64.exe\",\"label", "../../OpenArsenal-0.2.2-windows-x64.exe\",\"label")]   // un nombre que se sale de la carpeta
	public void Lo_que_no_se_puede_comprobar_no_se_instala(string antes, string despues)
	{
		var plano = System.Text.Json.Nodes.JsonNode.Parse(Respuesta)!.ToJsonString();
		Assert.Contains(antes, plano);
		Assert.Null(Publicacion.Leer(plano.Replace(antes, despues), "-windows-x64.exe").Instalador);
	}

	[Theory]
	[InlineData("0.2.3", "0.2.2", true)]
	[InlineData("0.2.10", "0.2.9", true)]
	[InlineData("0.3", "0.2.9", true)]
	[InlineData("0.2.2", "0.2.2", false)]
	[InlineData("0.2.2", "0.2.3", false)]
	[InlineData("0.2", "0.2.0", false)]
	[InlineData("nightly", "0.2.2", false)]
	public void Solo_se_ofrece_una_version_posterior(string publicada, string instalada, bool esperado) =>
		Assert.Equal(esperado, Publicacion.Posterior(publicada, instalada));
}
