using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Sonido;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Sonido;

/// <summary>El mezclador contra el exe: Sonido/datos/mezclador.json lo vuelca herramientas/widgets-exe.py mezclador (sonidos DPCM y PCM al
/// azar; reproducir, voz, volumen, la cola de voces y mezclas de largo al azar y por bloque, con los canales, la cola, el retorno y la salida tras cada
/// paso).</summary>
public class MezcladorTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sonido", "datos", "mezclador.json"))).RootElement;

	static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

	static string Canal(Canal c) =>
		$"{c.Id} {c.VolI} {c.VolD} {c.Prioridad} {c.Banderas} {c.Espera} 0 {c.Largo} {c.Pos} {c.Indice} {c.Valor} {c.Repite}";

	/// <summary>Los sonidos toman canal como en el exe (el mismo sonido sube su volumen; si no, el canal de menor prioridad y, a igual prioridad,
	/// el más bajo, sin sonar con silencio, sin sonido, en el editor ni por debajo de 5 en los dos lados), la voz va al canal 7 y la cola de
	/// voces suelta la primera que entró cuando no suena otra; la mezcla decodifica el DPCM (deltas y repeticiones) y el PCM, espera, repite o
	/// libera el canal al acabar, desvanece por bloque los que lo piden y satura a 16 bits con la misma salida, muestra a muestra.</summary>
	[Fact]
	public void ElMezcladorEsComoElDelExe()
	{
		int desvanecidos = 0, lentos = 0, mezclasConSonido = 0, saturadas = 0, repeticiones = 0, pcm = 0, vocesDeLaPila = 0, sinCanal = 0, k = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var sonidos = c.GetProperty("sonidos").EnumerateArray().Select(s => s.ValueKind == JsonValueKind.Null ? null : new SonidoSbk
			{
				Prioridad = (byte)s.GetProperty("prioridad").GetInt32(), Largo = s.GetProperty("largo").GetInt32(),
				Datos = Ints(s.GetProperty("datos")).Select(b => (byte)b).ToArray(),
			}).ToArray();
			var m = new Mezclador
			{
				Sonido = id => sonidos[id], Silencio = c.GetProperty("silencio").GetInt32() != 0, Activo = c.GetProperty("activo").GetInt32() != 0,
				Editor = c.GetProperty("editor").GetInt32() != 0, VolumenVoz = (byte)c.GetProperty("volVoz").GetInt32(),
				VolumenEfectos = (byte)c.GetProperty("volEfectos").GetInt32(),
			};
			int avisos = 0;
			m.VaciarAvisos = () => avisos++;
			int j = 0;
			foreach (var p in c.GetProperty("pasos").EnumerateArray())
			{
				string donde = $"caso {k} paso {j} {p.GetProperty("op").GetString()}";
				var a = Ints(p.GetProperty("args"));
				int? ret = null;
				short[] salida = null;
				switch (p.GetProperty("op").GetString())
				{
					case "toca":
						ret = m.Reproducir((ushort)a[0], (byte)a[1], (byte)a[2], (ushort)a[3], (byte)a[4]) ? 1 : 0;
						if (ret == 0 && a[0] != 0 && (a[1] > 4 || a[2] > 4)) sinCanal++;
						break;
					case "mono": m.ReproducirMono((ushort)a[0], (byte)a[1], (ushort)a[2], (byte)a[3]); break;
					case "efecto": m.ReproducirEfecto((ushort)a[0]); break;
					case "simple": m.Reproducir((ushort)a[0]); break;
					case "voz": m.Voz((ushort)a[0]); break;
					case "encola": m.Encolar((ushort)a[0]); break;
					case "siguiente":
						int antes = m.Voces.Count;
						ret = m.Siguiente() ? 1 : 0;
						if (m.Voces.Count < antes) vocesDeLaPila++;
						break;
					case "volumen": m.Volumen((byte)a[0], (byte)a[1], a[2]); break;
					case "rocola": m.ReiniciarRocola((byte)a[0]); break;
					case "silenciar": m.DesvanecerTodo(); break;
					case "mezcla":
						m.Sono = false;
						salida = new short[a[0]];
						m.Mezclar(salida, a[0]);
						break;
					case "bloque":
						salida = new short[a[0] + a[1]];
						var r1 = new short[a[0]]; var r2 = new short[a[1]];
						m.Bloque(r1, a[0], r2, a[1]);
						r1.CopyTo(salida, 0); r2.CopyTo(salida, a[0]);
						desvanecidos += m.Canales.Count(x => x.Id != 0 && (x.Banderas & 4) != 0);
						lentos += m.Canales.Count(x => x.Id != 0 && (x.Banderas & 0xc) == 0xc);
						break;
					default: m.VaciarColas(); break;
				}
				if (p.GetProperty("ret").ValueKind != JsonValueKind.Null) Assert.True(p.GetProperty("ret").GetInt32() == ret, $"{donde}: retorno");
				var ec = p.GetProperty("canales").EnumerateArray().Select(x => string.Join(" ", Ints(x))).ToList();
				var rc = m.Canales.Append(m.CanalRocola).Select(Canal).ToList();
				for (int i = 0; i < 9; i++) Assert.True(ec[i] == rc[i], $"{donde}: canal {i}\n exe {ec[i]}\n rem {rc[i]}");
				Assert.Equal(Ints(p.GetProperty("pila")).Select(x => (ushort)x), m.Voces);
				Assert.True(p.GetProperty("sono").GetInt32() == (m.Sono ? 1 : 0), $"{donde}: sonó");
				if (salida != null)
				{
					var es = Ints(p.GetProperty("salida"));
					for (int i = 0; i < es.Length; i++) Assert.True(es[i] == salida[i], $"{donde}: muestra {i}: exe {es[i]} rem {salida[i]}");
					if (salida.Any(v => v != 0)) mezclasConSonido++;
					saturadas += salida.Count(v => v == short.MaxValue || v == short.MinValue);
				}
				repeticiones += m.Canales.Count(x => x.Repite != 0);
				pcm += m.Canales.Count(x => x.Id != 0 && (x.Banderas & 0x20) != 0);
				j++;
			}
			k++;
		}
		Assert.True(mezclasConSonido > 100 && saturadas > 0 && repeticiones > 10 && pcm > 10 && vocesDeLaPila > 10 && sinCanal > 10 && desvanecidos > 10 && lentos > 10,
			$"sin ejercer: {mezclasConSonido} mezclas con sonido, {saturadas} muestras saturadas, {repeticiones} repeticiones pendientes, {pcm} canales PCM, {vocesDeLaPila} voces de la cola, {sinCanal} sin canal, {desvanecidos} desvaneciéndose, {lentos} despacio");
	}

	/// <summary>Cada cuadro (FUN_0046b7a2) suena la siguiente voz de la cola y, con el sonido activo (DAT_004d463c), se mezcla un bloque; con
	/// el sonido apagado el bloque no se toca y lo que sonaba no avanza.</summary>
	[Fact]
	public void CadaCuadroSuenaLaColaYMezclaSiEstaActivo()
	{
		var datos = new byte[64];
		for (int i = 0; i < datos.Length; i++) datos[i] = 0x81;   // deltas: cada par suma
		var m = new Mezclador { Sonido = _ => new SonidoSbk { Prioridad = 1, Largo = 64, Datos = datos }, VolumenVoz = 0x80 };
		m.Encolar(5);
		var b = new short[16];
		m.Cuadro(b, 16, System.Array.Empty<short>(), 0);
		Assert.Equal(5, m.Canales[7].Id);
		Assert.NotEqual(0u, m.Canales[7].Pos);
		Assert.Contains(b, v => v != 0);
		uint pos = m.Canales[7].Pos;
		m.Activo = false;
		var c = new short[16];
		c[0] = 77;
		m.Cuadro(c, 16, System.Array.Empty<short>(), 0);
		Assert.Equal(pos, m.Canales[7].Pos);
		Assert.Equal(77, c[0]);
	}
}
