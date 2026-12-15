using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using OpenArsenal.Presentacion.Sonido;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Sonido;

/// <summary>Carga de bancos de sonido contra el exe: Sonido/datos/banco.json lo vuelca herramientas/sonido-exe.py banco (FUN_0046f470 sobre
/// archivos virtuales; y FUN_0046b757, el banco del juego, y el arranque FUN_0046b7ac, con los .sbk del juego del submódulo recursos/ y .sbk sintéticos): por caso, lo devuelto, el error fatal y cada ranura
/// (md5 de su contenido, el testigo que tenía o vacía).</summary>
public class BancoTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sonido", "datos", "banco.json"))).RootElement;

	static byte[] Sbk(string nombre)
	{
		for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
		{
			var p = Path.Combine(d.FullName, "recursos", "V2", "audio", "source-audios", nombre);
			if (File.Exists(p)) return File.ReadAllBytes(p);
		}
		throw new FileNotFoundException($"[BancoTests] falta recursos/V2/audio/source-audios/{nombre}: inicializa el submódulo recursos/");
	}

	/// <summary>FUN_0046b7ac: menus.sbk y sound01.sbk del juego y un speech.&lt;lengua&gt; sintético, en las tres lenguas, a veces sin uno de
	/// los tres o con la voz que no cabe.</summary>
	[ConRecursosFact]
	public void ElBancoDelJuegoArrancaComoEnElExe()
	{
		int bien = 0, faltan = 0, desbordes = 0;
		foreach (var c in Datos.GetProperty("arranque").EnumerateArray())
		{
			int lengua = c.GetProperty("lengua").GetInt32();
			string suf = OpenArsenal.Motor.Infra.Idioma.Sufijo(lengua);
			Assert.Equal(c.GetProperty("sufijo").GetString(), suf);
			string falta = c.GetProperty("falta").ValueKind == JsonValueKind.Null ? null : c.GetProperty("falta").GetString();
			var speech = Convert.FromBase64String(c.GetProperty("speech").GetString()!);
			byte[] Leer(string n) => n == falta ? null : n == "speech." + suf ? speech : Sbk(n);
			var b = BancoSonidos.DelJuego();
			Assert.Equal(c.GetProperty("capacidad").GetInt32(), b.Ranuras.Length);
			string error = null;
			// los canales con lo que el arnés sembró en el exe antes del arranque (los 8 que modela el mezclador)
			var antes = Convert.FromHexString(c.GetProperty("canales_antes").GetString()!);
			var m = new Mezclador();
			for (int k = 0; k < 8; k++) Sembrar(m.Canales[k], antes, k * 0x2c);
			try { b.Arrancar(m, Leer, suf); } catch (InvalidOperationException e) { error = e.Message; }
			var despues = Convert.FromHexString(c.GetProperty("canales").GetString()!);
			for (int k = 0; k < 8; k++)
				Assert.Equal(Campos(despues, k * 0x2c), Campos(m.Canales[k]));
			Assert.NotEqual(Campos(antes, 0), Campos(despues, 0));   // el escenario: el canal 0 traía algo que el arranque borró
			var ee = c.GetProperty("error");
			if (ee.ValueKind == JsonValueKind.Null) { Assert.Null(error); bien++; }
			else
			{
				Assert.NotNull(error);
				Assert.StartsWith(ee.GetString()!.Replace(" %s", ""), error);
				if (falta != null) faltan++; else desbordes++;
			}
			var ran = c.GetProperty("ranuras").EnumerateArray().Select(r => r.GetString()!).ToArray();
			for (int i = 0; i < ran.Length; i++)
			{
				var r = b.Ranuras[i];
				string remake = r == null ? "vacía" : Convert.ToHexString(MD5.HashData(r)).ToLowerInvariant();
				Assert.True(ran[i] == remake, $"lengua {lengua} falta {falta} ranura {i}: exe {ran[i]} · remake {remake}");
			}
		}
		Assert.True(bien > 5 && faltan > 3 && desbordes > 3, $"{bien} bien · {faltan} con un archivo de menos · {desbordes} sin lugar");
	}

	static void Sembrar(Canal c, byte[] b, int o)
	{
		c.Id = BitConverter.ToUInt16(b, o); c.VolI = BitConverter.ToInt32(b, o + 4); c.VolD = BitConverter.ToInt32(b, o + 8);
		c.Prioridad = b[o + 0xc]; c.Banderas = b[o + 0xd]; c.Espera = BitConverter.ToInt32(b, o + 0x10);
		c.Datos = BitConverter.ToUInt32(b, o + 0x14) != 0 ? new byte[2] : null;
		c.Largo = BitConverter.ToUInt32(b, o + 0x18); c.Pos = BitConverter.ToUInt32(b, o + 0x1c);
		c.Indice = BitConverter.ToInt32(b, o + 0x20); c.Valor = BitConverter.ToInt32(b, o + 0x24); c.Repite = b[o + 0x28];
	}

	static string Campos(byte[] b, int o) =>
		$"{BitConverter.ToUInt16(b, o)} {BitConverter.ToInt32(b, o + 4)} {BitConverter.ToInt32(b, o + 8)} {b[o + 0xc]} {b[o + 0xd]} " +
		$"{BitConverter.ToInt32(b, o + 0x10)} {BitConverter.ToUInt32(b, o + 0x14) != 0} {BitConverter.ToUInt32(b, o + 0x18)} " +
		$"{BitConverter.ToUInt32(b, o + 0x1c)} {BitConverter.ToInt32(b, o + 0x20)} {BitConverter.ToInt32(b, o + 0x24)} {b[o + 0x28]}";

	static string Campos(Canal c) =>
		$"{c.Id} {c.VolI} {c.VolD} {c.Prioridad} {c.Banderas} {c.Espera} {c.Datos != null} {c.Largo} {c.Pos} {c.Indice} {c.Valor} {c.Repite}";

	[ConRecursosFact]
	public void UnBancoSeCargaComoEnElExe()
	{
		int cargas = 0, ceros = 0, desbordes = 0, faltan = 0, juegos = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			string nombre = c.GetProperty("nombre").GetString()!;
			var sint = c.GetProperty("sintetico");
			var sbk = sint.ValueKind == JsonValueKind.Null ? Sbk(nombre) : Convert.FromBase64String(sint.GetString()!);
			var b = new BancoSonidos(c.GetProperty("capacidad").GetInt32());
			var testigos = c.GetProperty("testigos").EnumerateArray().Select(t => t.GetInt32()).ToArray();
			var marcas = testigos.ToDictionary(i => i, i => new byte[] { 0xee, (byte)i });
			foreach (var (i, m) in marcas) b.Ranuras[i] = m;
			var error = c.GetProperty("error");
			int? esperados = c.GetProperty("esperados").ValueKind == JsonValueKind.Null ? null : c.GetProperty("esperados").GetInt32();
			if (c.GetProperty("presente").GetInt32() == 0)
			{
				Assert.Equal("File missing %s", error.GetString());
				Assert.Equal($"File missing {nombre}", Assert.Throws<InvalidOperationException>(() => b.CargarJuego(null, nombre)).Message);
				faltan++;
			}
			else if (error.ValueKind != JsonValueKind.Null)
			{
				Assert.Equal("Bank OVERFLOW %s", error.GetString());
				Assert.Equal($"Bank OVERFLOW {nombre}", Assert.Throws<InvalidOperationException>(() =>
				{
					if (c.GetProperty("juego").GetInt32() != 0) b.CargarJuego(sbk, nombre); else b.Cargar(sbk, nombre, c.GetProperty("desde").GetInt32(), esperados);
				}).Message);
				desbordes++;
			}
			else
			{
				if (c.GetProperty("juego").GetInt32() != 0) { b.CargarJuego(sbk, nombre); juegos++; }
				else
				{
					int v = b.Cargar(sbk, nombre, c.GetProperty("desde").GetInt32(), esperados);
					Assert.Equal(c.GetProperty("devuelto").GetInt32(), v);
					if (v > 0) cargas++; else ceros++;
				}
			}
			var ran = c.GetProperty("ranuras").EnumerateArray().Select(r => r.GetString()!).ToArray();
			for (int i = 0; i < ran.Length; i++)
			{
				var r = b.Ranuras[i];
				string remake = r == null ? "vacía" : marcas.TryGetValue(i, out var m) && ReferenceEquals(m, r) ? "testigo" : Convert.ToHexString(MD5.HashData(r)).ToLowerInvariant();
				Assert.True(ran[i] == remake, $"{nombre} desde {c.GetProperty("desde").GetInt32()} ranura {i}: exe {ran[i]} · remake {remake}");
			}
		}
		Assert.True(cargas > 50 && ceros > 20 && desbordes > 10 && faltan > 10 && juegos > 30,
			$"cargas {cargas} · ceros {ceros} · desbordes {desbordes} · faltan {faltan} · del juego {juegos}");
	}

	/// <summary>Al empezar una partida los sonidos del juego van desde la ranura 6: las de menus.sbk anteriores quedan y las de la 6 en
	/// adelante son las de game.sbk (FUN_004086ec).</summary>
	[ConRecursosFact]
	public void LosSonidosDeLaPartidaEntranDesdeLaRanuraSeis()
	{
		var audio = Path.Combine(Recursos.V2(), "audio", "source-audios");
		var banco = BancoSonidos.DelJuego();
		banco.CargarJuego(File.ReadAllBytes(Path.Combine(audio, "menus.sbk")), "menus.sbk");
		var quinta = banco.Nombre(5);
		var sexta = banco.Nombre(6);
		Assert.Equal(62, banco.CargarPartida(File.ReadAllBytes(Path.Combine(audio, "game.sbk"))));
		Assert.Equal(quinta, banco.Nombre(5));
		Assert.NotEqual(sexta, banco.Nombre(6));
		Assert.Equal("siren2", banco.Nombre(6));
		Assert.Equal("tank4", banco.Nombre(67));
		Assert.Throws<System.InvalidOperationException>(() => banco.CargarPartida(null));
	}

	/// <summary>FUN_0044385f dimensiona un banco (capacidad, nombre de hasta 31 caracteres, matriz) y FUN_0040991d lo vacía: nombre vacío,
	/// capacidad y matriz en 0; una carga posterior sin dimensionar de nuevo no cabe (el «Bank OVERFLOW» del exe) salvo que el archivo traiga
	/// 0 sonidos.</summary>
	[Fact]
	public void VaciarDejaElBancoComoEnElExe()
	{
		int sinLugar = 0, vacias = 0, llenas = 0;
		foreach (var c in Datos.GetProperty("vaciar").EnumerateArray())
		{
			var antes = c.GetProperty("antes"); var despues = c.GetProperty("despues");
			var b = new BancoSonidos(c.GetProperty("capacidad").GetInt32(), c.GetProperty("nombre").GetString()!);
			Assert.Equal(antes.GetProperty("capacidad").GetInt32(), b.Ranuras.Length);
			Assert.Equal(antes.GetProperty("nombre").GetString(), b.NombreBanco);
			foreach (var i in c.GetProperty("llenas").EnumerateArray()) { b.Ranuras[i.GetInt32()] = new byte[16]; llenas++; }
			b.Vaciar();
			Assert.Equal(despues.GetProperty("capacidad").GetInt32(), b.Ranuras.Length);
			Assert.Equal(despues.GetProperty("nombre").GetString(), b.NombreBanco);
			var sbk = Convert.FromBase64String(c.GetProperty("sbk").GetString()!);
			var error = c.GetProperty("error");
			if (error.ValueKind != JsonValueKind.Null)
			{
				Assert.Equal("Bank OVERFLOW %s", error.GetString());
				Assert.Equal("Bank OVERFLOW v.sbk", Assert.Throws<InvalidOperationException>(() => b.Cargar(sbk, "v.sbk", 0, null)).Message);
				sinLugar++;
			}
			else
			{
				Assert.Equal(c.GetProperty("devuelto").GetInt32(), b.Cargar(sbk, "v.sbk", 0, null));
				vacias++;
			}
		}

		Assert.True(sinLugar > 20 && vacias > 20 && llenas > 20, $"{sinLugar} sin lugar · {vacias} archivos de 0 sonidos · {llenas} ranuras llenas antes de vaciar");
	}
}
