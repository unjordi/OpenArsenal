using System.Linq;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	public class V1RampTests
	{
		// CARGA DEL MISIL DE LA V1 (constantes_motor_pruebas.py cargav1): la V1 Ramp sobre el búnker 2326 y un carro V1 (17) a dos celdas, sin
		// blanco ni guerra, con la orden "llevar carga" (0x2e0 = FUN_0041951d: enlace 3 + AmmoAtak 0x45). El carro se acerca (CloseObj 7), a
		// tiro dispara su arma 0x2a con la rampa de atacante, la rampa queda con recarga 0x32 y el carro se vuelve Cart (18, vida 1) con su
		// id; al impactar, la rampa queda armada (+0x30 &amp; 0x80000).
		// Datos: DUELO_CELDA=167,194 DUELO_CELDA_B=165,194 DUELO_SIN_BLANCO=1 DUELO_PILA_A=0x45 DUELO_ENLACE_AB=3 VOLCAR=motor-pruebas/datos/duelos-mar/v1-ramp-carga.json VOLCAR_TICKS=20,30,60 diferencial/prueba_duelo.py EXE 60 17 43
		// (el carro es la unidad A del exe y la rampa la B: las dos en las mismas celdas de arriba)
		[ConRecursosFact]
		public void ElCarroV1CargaLaRampaComoElExe()
		{
			var p = PartidaDelExe.Cargar();
			var carro = ((IPartidaFabrica)p).CrearUnidad(17, 4, 4, 167 | 194 << 8, 0);
			var ramp = ((IPartidaFabrica)p).CrearUnidad(43, 3, 3, 165 | 194 << 8, 0);
			carro.Trabajos.Enlazar(3, ramp.Movil);
			carro.Trabajos.Empujar(0x45);
			DueloDelExe.Verificar(p, "v1-ramp-carga");
		}

		sealed record Muerte(bool cargada, uint id, int px, int py, int vida, string[] proyectiles);

		// Muerte de una V1 Ramp (43) de «total demo.agf» con un golpe sin atacante que la mata (0x178 → 0x244 = FUN_00416a1e → FUN_00418b98): con el
		// misil cargado (+0x30 & 0x80000) lanza su proyectil propio, el arma 0x1b, de su punto a su punto; sin él, no.
		// Datos: VOLCAR=motor-pruebas/datos/duelos-mar/v1-ramp-muere.json diferencial/prueba_v1_ramp_muere.py EXE
		[ConRecursosTheory]
		[InlineData(true)]
		[InlineData(false)]
		public void LaV1RampCargadaLanzaSuMisilAlMorirComoElExe(bool cargada)
		{
			var v2 = PartidaDelExe.V2();
			var datos = System.Text.Json.JsonSerializer.Deserialize<Muerte[]>(System.IO.File.ReadAllText(System.IO.Path.Combine(PartidaDelExe.Raiz(), "motor-pruebas", "datos", "duelos-mar", "v1-ramp-muere.json")));
			var exe = Assert.Single(datos, d => d.cargada == cargada);
			var p = new Partida(OpenArsenal.Motor.Archivos.Escenario.Leer(System.IO.Path.Combine(v2, "mapas", "total demo.agf")), new[] { Camion.RolMina, Camion.RolFundicion },
				OpenArsenal.Motor.Archivos.BasesNombres.Leer(System.IO.Path.Combine(v2, "datos", "nombres")));
			var q = Assert.IsType<Quieto>(p.PorId(exe.id));   // la rampa del archivo no corre en el Motor: su +0x30 es el del objeto quieto
			Assert.Equal(43, q.Tipo);
			if (cargada)
				q.BanderasObjeto |= 0x80000;
			var u = p.Cuerpo(exe.id);
			var antes = p.Proyectiles.Count(d => d.Arma == 0x1b);
			var (px, py) = (u.Movil.Px, u.Movil.Py);
			p.GolpearObjeto(u.Id, 60000);
			var nuevos = p.Proyectiles.Where(d => d.Arma == 0x1b).Skip(antes).Select(d => $"{(short)d.P.X},{(short)d.P.Y},{(ushort)d.P.Restante},{d.Arma}").ToArray();
			Assert.Equal((exe.px, exe.py, exe.vida), (px, py, u.Vida));
			Assert.Equal(exe.proyectiles, nuevos);
			Assert.Equal(cargada ? 1 : 0, nuevos.Length);
		}
	}
}
