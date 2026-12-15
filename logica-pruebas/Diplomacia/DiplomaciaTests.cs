using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Logica.Diplomacia;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	// Banco «Diplomacia» (módulo de reglas logica/Diplomacia): asesor, opinión de la CPU, panel y plazo de respuesta. Oráculos: prueba_diplo_asesor.py, prueba_diplo_consultas.py, prueba_diplo_hecho.py, prueba_diplo_panel.py (herramientas/cierre-pasos.py --banco modulo-reglas/diplomacia).
	public class DiplomaciaTests
	{
		// relaciones a→b como bits de Matriz; lo que el Motor guarda en la matriz DAT_004c8aa8
		sealed class Relaciones
		{
			readonly byte[,] m;
			public Relaciones(int n) { m = new byte[n, n]; }
			public byte Rel(int a, int b) => a == b ? Matriz.Aliado : m[a, b];
			public void Poner(int a, int b, byte v) => m[a, b] = v;
		}

		sealed class Mundo : IMundoDiplomatico, IFichas
		{
			public readonly Relaciones M = new Relaciones(8);
			public readonly int[] Pod = { 1000, 1000, 1000, 1000, 0, 0, 0, 0 }, Nac = new int[8], Ide = { 5, 5, 5, 5, 5, 5, 5, 5 }, Niv = { 3, 3, 3, 3, 3, 3, 3, 3 };
			public int Agr;
			public IReadOnlyList<int> Campamentos => new[] { 0, 1, 2, 3 };
			public byte Rel(int a, int b) => M.Rel(a, b);
			public bool Vivo(int j) => j < 4;
			public int Poder(int j) => Pod[j];
			public int Agravios(int a, int b) => Agr;
			public int Contar(int tipo, int de, int a, int id, int edad) => 0;
			public int Dado(int de, int a) => 0;
			public int Nacion(int j) => Nac[j];
			public int Altruismo(int j) => 1;
			public int Lealtad(int j) => 1;
			public int Cautela(int j) => 1;
			public int Ideologia(int j) => Ide[j];
			public bool Contacto(int a, int b) => true;
			public int Siguiente(int cpu) => -1;
			public int? Recurso(int j, int id) => null;
			public bool Espera(int tipo, int de, int a, int param, int id, int minutos, out int veces) { veces = 0; return false; }
			public void Enviar(byte tipo, int de, int a, int param, int id, int retardo = 0) { }
			public void Respetar(int a, int b, bool si) { }
			public void Demoler(int quien, int de) { }
			public void Borrar(int tipo, int de, int a, int param, int id) { }
			public string Nombre(int j) => "N" + j;
			public int Rango(int j) => j == 1 ? 9 : 0;
			public int Color(int j) => j;
			public int Puesto(int j) => j + 1;
			public int Nivel(int j) => Niv[j];
			public bool Activo(int j) => j < 4;
		}

		static string T(int id) => $"<{id}>";

		[Fact]
		public void FichaDelCampamento()
		{
			var w = new Mundo();
			w.M.Poner(1, 2, Matriz.Aliado);
			w.M.Poner(1, 3, Matriz.Aliado);
			w.Ide[1] = 8;
			// FUN_0041352a: "Ruled by <título> N1, <RED> is the <2nd> nation. Allied with <YELLOW> and <GREEN>. <afinidad 5 = elogio> (reputación) …"
			Assert.Equal("<436> <329> N1, <313> <439> <441> <448>. <437> <314> <414> <315>. <490> <449> <346>", Asesor.Ficha(T, w, w, 0, 1));
		}

		[Fact]
		public void ConsejoDeOfertaYDeGuerra()
		{
			var w = new Mundo();
			w.Pod[1] = 5000;                         // 1 es mucho más fuerte que 0 → Relativo(0, 1) = 0
			w.M.Poner(1, 3, Matriz.Agredido);        // 1 es agresor
			var oferta = Asesor.Consejo(T, w, w, 0, 1, false);
			// nivel 3 (normal): sin valentía; agresor en oferta → generosidad +1 → Selfish (353)
			Assert.EndsWith(", <508>. <610>: <353>.", oferta);
			var guerra = Asesor.Consejo(T, w, w, 0, 1, true);
			// guerra: poder 0 → "They are stronger" (605), valentía −2 → 357 Audacious; agresor → generosidad −1 → 351 Magnanimous
			Assert.EndsWith(", <605>, <508>. <609>: <351> <414> <357>.", guerra);
			var neutro = new Mundo();
			Assert.EndsWith(" <611>.", Asesor.Consejo(T, neutro, neutro, 0, 1, false));   // sin rasgos: "Do what you feel."
		}

		[Fact]
		public void ListaYRasgos()
		{
			Assert.Equal("x <1>,", Asesor.Lista(T, "x", 2, "<1>"));
			Assert.Equal("x <1> <414>", Asesor.Lista(T, "x", 1, "<1>"));
			Assert.Equal("x <1>.", Asesor.Lista(T, "x", 0, "<1>"));
			Assert.Equal("b <349>, <362> <414> <369>.", Asesor.Rasgos(T, "b", -5, 5, 3, 3));   // topados a ±3
			string P(int id) => "You rejected {% times }my peace offer";
			Assert.Equal("x, You rejected 3 times my peace offer", Asesor.Plantilla(P, "x", 677, 3));   // FUN_00413c16
			Assert.Equal("x, You rejected my peace offer", Asesor.Plantilla(P, "x", 677, 1));
			Assert.Equal("x", Asesor.Plantilla(P, "x", 677, 0));
		}
	

		// relaciones a→b como bits de Matriz; lo que el Motor guarda en la matriz DAT_004c8aa8
		sealed class RelacionesOpinion
		{
			readonly byte[,] m;
			public RelacionesOpinion(int n) { m = new byte[n, n]; }
			public byte Rel(int a, int b) => a == b ? Matriz.Aliado : m[a, b];
			public void Poner(int a, int b, byte v) => m[a, b] = v;
		}

		sealed class MundoOpinion : IMundoDiplomatico
		{
			public readonly RelacionesOpinion M = new RelacionesOpinion(4);
			public readonly int[] Pod = { 1000, 1000, 1000, 1000 }, Nac = new int[4], Lea = { 1, 1, 1, 1 }, Cau = { 1, 1, 1, 1 }, Alt = { 1, 1, 1, 1 }, Ide = { 5, 5, 5, 5 };
			public readonly List<(byte, int, int, int, int)> Enviados = new List<(byte, int, int, int, int)>();
			public int Proximo = 1;
				public IReadOnlyList<int> Campamentos => new[] { 0, 1, 2, 3 };
			public byte Rel(int a, int b) => M.Rel(a, b);
			public bool Vivo(int j) => true;
			public int Poder(int j) => Pod[j];
			public readonly Dictionary<(int, int), int> Agr = new Dictionary<(int, int), int>();
			public int Agravios(int a, int b) => Agr.TryGetValue((a, b), out var v) ? v : 0;
			public int Contar(int tipo, int de, int a, int id, int edad) => 0;
			public int Dado(int de, int a) => 0;
			public int Nacion(int j) => Nac[j];
			public int Altruismo(int j) => Alt[j];
			public int Lealtad(int j) => Lea[j];
			public int Cautela(int j) => Cau[j];
			public int Ideologia(int j) => Ide[j];
			public bool Contacto(int a, int b) => true;
			public int Siguiente(int cpu) => Proximo;
			public int? Recurso(int j, int id) => 99999;
			public bool Espera(int tipo, int de, int a, int param, int id, int minutos, out int veces) { veces = 0; return true; }
			public readonly List<int> Retardos = new List<int>();
			public void Enviar(byte tipo, int de, int a, int param, int id, int retardo = 0) { Enviados.Add((tipo, de, a, param, id)); Retardos.Add(retardo); }
			public void Respetar(int a, int b, bool si) { }
			public void Demoler(int quien, int de) { }
			public void Borrar(int tipo, int de, int a, int param, int id) { }
		}

		[Fact]
		public void Excusa_ElBlancoAgredioOTengoAgraviosContraEl()
		{
			var w = new MundoOpinion();
			Assert.False(Opinion.Excusa(w, 0, 1));
			w.Agr[(0, 1)] = 2;
			Assert.True(Opinion.Excusa(w, 0, 1));
			Assert.False(Opinion.Excusa(w, 1, 0));                     // los agravios son dirigidos
			var v = new MundoOpinion();
			v.M.Poner(1, 2, Matriz.Agredido);                          // 1 agredió a 2
			Assert.True(Opinion.Excusa(v, 0, 1));
			Assert.False(Opinion.Excusa(v, 0, 2));
		}

		[Fact]
		public void TablasBasicas()
		{
			var w = new MundoOpinion();
			w.Nac[1] = 1;
			Assert.Equal(2, Opinion.Afinidad(w, 0, 1));   // Normo–Psycho
			Assert.Equal(5, Opinion.Afinidad(w, 0, 2));
			w.Ide[0] = 8; w.Ide[1] = 0;
			Assert.Equal(0, Opinion.Ideologia(w, 0, 1));
			Assert.Equal(2, Opinion.Relativo(50, 90));    // ambos suben a 100 → 100 %
			Assert.Equal(0, Opinion.Relativo(100, 400));
		}

		[Fact]
		public void OpinionNeutraYAliadoDeMiEnemigo()
		{
			var w = new MundoOpinion();
			// misma nación (+20) e ideología centro (3): pro 20 → tramo <30 = 5
			Assert.Equal(5, Opinion.De(w, 0, 1));
			w.M.Poner(0, 2, Matriz.Guerra); w.M.Poner(1, 2, Matriz.Aliado);
			Assert.Equal(4, Opinion.De(w, 0, 1));          // −10 por ser aliado de mi enemigo → 10
		}

		[Fact]
		public void ObjetivosYMontos()
		{
			Assert.True(Panel.EsObjetivo(0x17d, 0, 0));
			Assert.False(Panel.EsObjetivo(0x17d, Matriz.Guerra, 0));
			Assert.True(Panel.EsObjetivo(0x17e, Matriz.Guerra, 0));
			Assert.False(Panel.EsObjetivo(0x17f, Matriz.Aliado, 0));
			Assert.True(Panel.EsObjetivo(0x182, 0, 3));
			Assert.True(Panel.EsObjetivo(0x181, Matriz.Aliado, 0));
			Assert.False(Panel.EsObjetivo(0x21d, 0, 0));
		}
	

		[Fact]
		public void TextosDeRespuestaYRechazoAutomatico()
		{
			Assert.Equal(400, Panel.TextoRespuesta(true, 0x17f));    // FUN_00411c4f
			Assert.Null(Panel.TextoRespuesta(true, 0x21d));
			Assert.Equal(401, Panel.TextoRespuesta(false, 0x17e));   // FUN_00411cbb
			Assert.Equal(403, Panel.TextoRespuesta(false, 0x21e));
		}
	

		sealed class MundoRefuerzoOpinion : IMundoDiplomatico
		{
			public readonly byte[,] R = new byte[4, 4];
			public readonly bool[] V = { true, true, true, true };
			public IReadOnlyList<int> Campamentos => new[] { 0, 1, 2, 3 };
			public byte Rel(int a, int b) => R[a, b];
			public bool Vivo(int j) => V[j];
			public int Poder(int j) => 0;
			public int Agravios(int a, int b) => 0;
			public int Contar(int tipo, int de, int a, int id, int edad) => 0;
			public int Dado(int de, int a) => 0;
			public int Nacion(int j) => 0;
			public int Altruismo(int j) => 1;
			public int Lealtad(int j) => 1;
			public int Cautela(int j) => 1;
			public int Ideologia(int j) => 5;
			public bool Contacto(int a, int b) => true;
			public int Siguiente(int cpu) => -1;
			public int? Recurso(int j, int id) => 0;
			public bool Espera(int tipo, int de, int a, int param, int id, int minutos, out int veces) { veces = 0; return true; }
			public void Enviar(byte tipo, int de, int a, int param, int id, int retardo = 0) { }
			public void Respetar(int a, int b, bool si) { }
			public void Demoler(int quien, int de) { }
			public void Borrar(int tipo, int de, int a, int param, int id) { }
		}

		// FUN_0041302a: b es víctima si un c lo atacó (b→c Atacado) y además c lo agredió (c→b Agredido)
		[Fact]
		public void VictimaExigeAtacadoYAgredidoDelMismo()
		{
			var w = new MundoRefuerzoOpinion();
			Assert.False(Opinion.Victima(w, 1));
			w.R[1, 2] = Matriz.Atacado;
			Assert.False(Opinion.Victima(w, 1));
			w.R[3, 1] = Matriz.Agredido;
			Assert.False(Opinion.Victima(w, 1));      // atacado por 2, agredido por 3: no es el mismo
			w.R[2, 1] = Matriz.Agredido;
			Assert.True(Opinion.Victima(w, 1));
			Assert.False(Opinion.Victima(w, 2));
		}

		// FUN_00412f45: b atacó a un aliado vivo de a (c ≠ a, c ≠ b, a→c Aliado, c→b Atacado)
		[Fact]
		public void AtacoAliadoSoloConUnAliadoVivoDistinto()
		{
			var w = new MundoRefuerzoOpinion();
			w.R[0, 2] = Matriz.Aliado;
			Assert.False(Opinion.AtacoAliado(w, 0, 1));
			w.R[2, 1] = Matriz.Atacado;
			Assert.True(Opinion.AtacoAliado(w, 0, 1));
			w.V[2] = false;
			Assert.False(Opinion.AtacoAliado(w, 0, 1));
			w.V[2] = true;
			w.R[0, 2] = 0;
			Assert.False(Opinion.AtacoAliado(w, 0, 1));
			w.R[0, 1] = Matriz.Aliado;
			w.R[1, 1] = Matriz.Atacado;
			Assert.False(Opinion.AtacoAliado(w, 0, 1));  // b no cuenta como aliado atacado por sí mismo
			w.R[0, 0] = Matriz.Aliado;
			w.R[0, 1] = Matriz.Atacado;
			Assert.False(Opinion.AtacoAliado(w, 0, 1));  // ni a
		}
	

		// datos/opinion-consultas.json: `VOLCAR=logica-pruebas/datos/opinion-consultas.json VOLCAR_N=300 diferencial/prueba_diplo_consultas.py <exe> 600`:
		// matriz, agravios, poder, nación, ideología, lealtad, cautela y altruismo al azar con lo que responden en el exe FUN_00413479 (ideología),
		// FUN_004133f9 (afinidad), FUN_004131dc (balance), FUN_00413055 (relativo), FUN_00413006 (agresor), FUN_0041302a (víctima),
		// FUN_00413266 (motivo) y FUN_0041329d (fuerte).
		sealed class MundoDelExe : IMundoDiplomatico
		{
			public int[] Matriz, Agr, Pod, Nac, Ide, Lea, Cau, Alt;
			public int[] Camps = { 0, 1, 2, 3, 4, 5, 6, 7 };
			public IReadOnlyList<int> Campamentos => Camps;
			public byte Rel(int a, int b) => (byte)Matriz[a * 8 + b];
			public int[] Presentes = { 0, 1, 2, 3, 4, 5, 6, 7 };
			public bool Vivo(int j) => System.Array.IndexOf(Presentes, j) >= 0;
			public int Poder(int j) => Pod[j];
			public int Agravios(int a, int b) => Agr[a * 8 + b];
			public int Contar(int tipo, int de, int a, int id, int edad) => 0;
			public int Dado(int de, int a) => 0;
			public int Nacion(int j) => Nac[j];
			public int Altruismo(int j) => Alt[j];
			public int Lealtad(int j) => Lea[j];
			public int Cautela(int j) => Cau[j];
			public int Ideologia(int j) => Ide[j];
			public bool Contacto(int a, int b) => true;
			public int Siguiente(int cpu) => -1;
			public int? Recurso(int j, int id) => null;
			public bool Espera(int tipo, int de, int a, int param, int id, int minutos, out int veces) { veces = 0; return false; }
			public void Enviar(byte tipo, int de, int a, int param, int id, int retardo = 0) { }
			public void Respetar(int a, int b, bool si) { }
			public void Demoler(int quien, int de) { }
			public void Borrar(int tipo, int de, int a, int param, int id) { }
		}

		static int[] V(System.Text.Json.JsonElement e) => System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(e.EnumerateArray(), x => x.GetInt32()));

		[Fact]
		public void LasConsultasDeOpinionSonLasDelExe()
		{
			using var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(System.AppContext.BaseDirectory, "datos", "opinion-consultas.json")));
			var casos = doc.RootElement.EnumerateArray().ToList();
			Assert.NotEmpty(casos);
			var (motivos, fuertes) = (0, 0);
			foreach (var c in casos)
			{
				var w = new MundoDelExe { Matriz = V(c.GetProperty("matriz")), Agr = V(c.GetProperty("agravios")), Pod = V(c.GetProperty("poder")), Nac = V(c.GetProperty("nacion")),
					Ide = V(c.GetProperty("ideologia")), Lea = V(c.GetProperty("lealtad")), Cau = V(c.GetProperty("cautela")), Alt = V(c.GetProperty("altruismo")) };
				int a = c.GetProperty("a").GetInt32(), b = c.GetProperty("b").GetInt32();
				var x = c.GetProperty("exe");
				int E(string n) => x.GetProperty(n).GetInt32();
				Assert.Equal(E("afinidad"), Opinion.Afinidad(w, a, b));
				Assert.Equal(E("ideologia"), Opinion.Ideologia(w, a, b));
				Assert.Equal(E("balance"), Opinion.Balance(w, a, b));
				Assert.Equal(E("relativo"), Opinion.Relativo(w.Pod[a], w.Pod[b]));
				Assert.Equal(E("agresor") != 0, Opinion.Agresor(w, b));
				Assert.Equal(E("victima") != 0, Opinion.Victima(w, b));
				Assert.Equal(E("motivo") != 0, Opinion.Motivo(w, a, b));
				Assert.Equal(E("fuerte") != 0, Opinion.Fuerte(w, a, b));
				motivos += E("motivo");
				fuertes += E("fuerte");
			}

			// el escenario tiene los dos resultados de cada pregunta (las dos direcciones)
			Assert.InRange(motivos, 1, casos.Count - 1);
			Assert.InRange(fuertes, 1, casos.Count - 1);
		}

		// datos/opinion-de.json: `VOLCAR=logica-pruebas/datos/opinion-de.json diferencial/prueba_opinion_de.py <exe> 300`: FUN_00413cef sobre la partida 04 con
		// la matriz, los agravios, el poder, la nación, la ideología y los rasgos al azar (historial vacío) y los textos «T<id>» de sus razones.
		[Fact]
		public void LaOpinionDeLaCpuYSusRazonesSonLasDelExe()
		{
			using var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(System.AppContext.BaseDirectory, "datos", "opinion-de.json")));
			var casos = doc.RootElement.EnumerateArray().ToList();
			Assert.NotEmpty(casos);
			var totales = new HashSet<int>();
			foreach (var c in casos)
			{
				var w = new MundoDelExe { Matriz = V(c.GetProperty("matriz")), Agr = V(c.GetProperty("agravios")), Pod = V(c.GetProperty("poder")), Nac = V(c.GetProperty("nacion")),
					Ide = V(c.GetProperty("ideologia")), Lea = V(c.GetProperty("lealtad")), Cau = V(c.GetProperty("cautela")), Alt = V(c.GetProperty("altruismo")),
					Presentes = new[] { 2, 3, 5, 6, 7 } };   // los campamentos presentes en la partida 04
				int a = c.GetProperty("a").GetInt32(), b = c.GetProperty("b").GetInt32();
				var r = new Opinion.Razones { T = id => "T" + id };
				var total = Opinion.De(w, a, b, r);
				Assert.Equal(c.GetProperty("total").GetInt32(), total);
				Assert.Equal(c.GetProperty("pro").GetString(), r.Pro);
				Assert.Equal(c.GetProperty("contra").GetString(), r.Contra);
				Assert.Equal(total, Opinion.De(w, a, b));
				totales.Add(total);
			}

			// el escenario recorre todos los tramos de la opinión (las dos direcciones de cada umbral)
			Assert.True(totales.Count >= 6, $"tramos recorridos: {totales.Count}");
		}
	}
}
