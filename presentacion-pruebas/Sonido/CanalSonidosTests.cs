using System.IO;
using System.Linq;
using OpenArsenal.Motor;
using OpenArsenal.Presentacion.Sonido;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Sonido;

/// <summary>Lo que el Motor pide sonar llega al mezclador como en el exe: la voz de una unidad del jugador local suena con el estéreo de
/// su celda y sube el enfriamiento solo si el mezclador la acepta; lo pedido antes de una voz ya ocupa su canal cuando ella se acepta.</summary>
public class CanalSonidosTests
{
	static (Partida p, Mezclador m, CanalSonidos c, BancoSonidos b) Armar()
	{
		var v2 = Recursos.V2();
		var p = new Partida(Motor.Archivos.Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam"))) { Humano = 2 };
		var b = BancoSonidos.DelJuego();
		b.Cargar(File.ReadAllBytes(Path.Combine(v2, "audio", "source-audios", "game.sbk")), "game.sbk", 0, null);
		b.Cargar(File.ReadAllBytes(Path.Combine(v2, "datos", "textos", "eng", "speech.eng")), "speech.eng", 100, null);
		var m = new Mezclador { Sonido = b.Sonido, VolumenEfectos = 0xc0, VolumenVoz = 0xc0 };
		var c = new CanalSonidos(m, b)
		{
			Vista = new VistaSonido { Ancho = 128, Alto = 128, AnchoVista = 40, Filas = 30, Columna0 = 10, Fila0 = 10, Columna1 = 50, Tercio = 13,
				Radio2 = 400, PorDefecto = (0, 0) },
		};
		c.Enlazar(p);
		return (p, m, c, b);
	}

	static int Celda(int x, int y) => x | y << 8;

	[ConRecursosFact]
	public void TodoClipDeLasUnidadesEstaEnElBancoDeVoces()
	{
		var (_, _, c, _) = Armar();
		var clips = new[] { Motor.Datos.Voces.Mover, Motor.Datos.Voces.Atacar }.SelectMany(t => t).Where(a => a != null).SelectMany(a => a).Distinct().ToList();
		Assert.True(clips.Count > 50);
		Assert.True(clips.All(c.Conoce));
	}

	[ConRecursosFact]
	public void LaVozDelLocalSuenaConElEstereoDeSuCeldaYSubeElEnfriamiento()
	{
		var (p, m, _, b) = Armar();
		var celda = Celda(30, 25);   // en el centro de la vista
		p.Decir(2, celda, 0, new[] { "bull gen1" });
		var canal = m.Canales.Single(k => k.Id != 0);
		Assert.Equal("en bull gen1", b.Nombre(canal.Id));
		var (izq, der) = Presentacion.Vista.Estereo.Volumen(celda, 0xc0, 128, 128, 10, 10, 50, 30, 13, 400, (0, 0));
		Assert.Equal((izq, der), (canal.VolI, canal.VolD));
		Assert.True(izq > 4 && der > 4);
		Assert.Equal(0xf, p.EnfriamientoVoz);
	}

	[ConRecursosFact]
	public void UnaVozQueElMezcladorNoAceptaNoSubeElEnfriamiento()
	{
		var (p, m, c, _) = Armar();
		c.Vista.Radio2 = 1;   // el oído no llega más allá de su celda: los dos lados quedan en 0
		var lejos = Celda(35, 25);   // dentro de la vista (la voz sí se pide)
		p.Decir(2, lejos, 0, new[] { "bull gen1" });
		Assert.DoesNotContain(m.Canales, k => k.Id != 0);
		Assert.Equal(0, p.EnfriamientoVoz);
	}

	[ConRecursosFact]
	public void LoPedidoAntesDeUnaVozOcupaSuCanalAntesDeAceptarla()
	{
		var (p, m, c, b) = Armar();
		p.Tick();   // vacía la lista y arma AlEmpezarTick
		c.Vaciar();
		foreach (var k in m.Canales) k.Limpiar();   // lo que sonó por sí solo el tick
		p.EnfriamientoVoz = 0;
		var celda = Celda(30, 25);
		p.SonarEn(1, celda, 0);
		p.SonarEn(2, celda, 0);
		p.Decir(2, celda, 0, new[] { "bull gen1" });
		var ids = m.Canales.Where(k => k.Id != 0).Select(k => b.Nombre(k.Id)).ToList();
		Assert.Equal(3, ids.Count);
		// lo que queda de la lista al cerrar el cuadro suena una sola vez
		p.SonarEn(3, celda, 0);
		c.Vaciar();
		c.Vaciar();
		Assert.Equal(4, m.Canales.Count(k => k.Id != 0));
	}

	/// <summary>Escenario en vivo del fuego (clase 3) y del acuse de orden (clase 2) con el Motor, el canal y el mezclador del exe: un golpe a
	/// la casa 1147 (sin matarla: arde) y su crepitar (0x3c) suena si la vista la cubre; una orden de mover a un camión del jugador local suena
	/// su acuse con el volumen de los efectos en los dos lados.</summary>
	[ConRecursosFact]
	public void ElFuegoDeUnEdificioYElAcuseDeUnaOrdenSuenanEnElMezclador()
	{
		var (p, m, c, b) = Armar();
		var casa = p.EdificiosPorId[1147];
		// la cámara de Godot (576 × 324 px con zoom 2 sobre 1152 × 648) centrada en la casa
		c.Vista = VistaSonido.DeCamara(128, 128, casa.X * 24 + 12 - 288, casa.Y * 24 + 12 - 162, 576, 324);
		var danio = (int)(Motor.Datos.Edificios.VidaMax[casa.Tipo] * 0.75 * 100 / (100 - Motor.Datos.Edificios.Blindaje[casa.Tipo]));   // lo deja vivo y bajo la mitad: arde
		p.GolpearObjeto(1147, danio);
		var camion = p.Camiones.First(k => k.Cuerpo.Dueno == 2);
		p.OrdenMover(camion, Celda(80, 120));
		for (var t = 0; t < 60; t++)
		{
			p.Tick();
			c.Vaciar();
		}

		Assert.True(c.PedidosPorClase[3] > 0, $"fuego pedido {c.PedidosPorClase[3]}");
		Assert.True(c.PedidosPorClase[2] > 0, $"acuse pedido {c.PedidosPorClase[2]}");
		Assert.True(c.AceptadosPorClase[3] > 0, $"fuego aceptado {c.AceptadosPorClase[3]} de {c.PedidosPorClase[3]} (casa en {casa.X},{casa.Y}; vida {casa.Vida})");
		Assert.Contains(m.Canales, k => k.Id is 59 or 60);   // el crepitar (0x3c = 60) o el fuego grande (0x3b = 59) ocupa un canal
		Assert.True(c.AceptadosPorClase[2] > 0, $"acuse aceptado {c.AceptadosPorClase[2]} de {c.PedidosPorClase[2]}");
		Assert.Empty(c.SinBanco);
	}

	[Fact]
	public void LaVistaDeUnaCamaraSaleDeLosGlobalesDelExe()
	{
		// 640 × 480 px con la esquina en (1000, 700): 26 columnas (640 / 24), 19 filas (480 / 24 − 1), primera celda (41, 29), última columna
		// (1000 + 639) / 24 = 68, tercio 8 y radio² = 13²
		var v = VistaSonido.DeCamara(128, 100, 1000, 700, 640, 480);
		Assert.Equal((128, 100, 26, 19, 41, 29, 68, 8, 169), (v.Ancho, v.Alto, v.AnchoVista, v.Filas, v.Columna0, v.Fila0, v.Columna1, v.Tercio, v.Radio2));
		Assert.Equal((0, 0), v.PorDefecto);
	}

	[ConRecursosFact]
	public void LoQueUnaOrdenPideSonarEntreDosTicksLlegaAlMezclador()
	{
		var (p, m, _, _) = Armar();
		p.Tick();
		Assert.DoesNotContain(m.Canales, k => k.Id != 0);
		p.SonarEn(9, Celda(30, 25));   // la explosión de un edificio que el jugador manda demoler: la pide la orden, no el tick
		p.Tick();
		Assert.Contains(m.Canales, k => k.Id == 9);
	}
}
