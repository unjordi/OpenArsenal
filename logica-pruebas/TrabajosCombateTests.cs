using System.Collections.Generic;
using OpenArsenal.Logica.Unidades;
using Xunit;

public class TrabajosCombateTests
{
	sealed class B { public bool Armado = true, Terrestre = true, ATiro; public int DistMeta, DistAncla; }

	sealed class U : IUnidadCombate<B>
	{
		public readonly List<string> Log = new();
		public bool NecesitaServicio { get; set; }
		public bool EsCpu { get; set; }
		public B Blanco { get; set; }
		public int Var18 { get; set; }
		public int Paciencia { get; set; }
		public B Encontrable;
		public int? Grupo;
		public bool PuedeAvanzar = true;
		public int AlcanceArma { get; set; } = 5;
		public bool Armado(B b) => b.Armado;
		public B Buscar(int radio) { Log.Add($"buscar {radio}"); return Encontrable; }
		public bool Terrestre(B b) => b.Terrestre;
		public bool ATiro(B b) => b.ATiro;
		public int DistMetaABlanco(B b) => b.DistMeta;
		public int? DistAlGrupo() => Grupo;
		public int DistBlancoAlAncla(B b) => b.DistAncla;
		public void Parar() => Log.Add("parar");
		public void MetaAlBlanco(B b) => Log.Add("meta-blanco");
		public void MetaAlGrupo() => Log.Add("meta-grupo");
		public bool Avanzar() { Log.Add("avanzar"); return PuedeAvanzar; }
		public void Disparar(B b) => Log.Add("disparar");
		public void MarcarEnCombate() => Log.Add("marca");
		public void SacarTrabajo() => Log.Add("sacar");
		public void IrALaMeta() => Log.Add("closegoal");
	}

	[Fact]
	public void DestructorPersigueAlSumergidoYSiNoAtacaComoGround()
	{
		var sub = new B();
		var empujes = new List<int>();
		var u = new U { Blanco = sub };
		Destructor.Attack(u, b => b == sub, empujes.Add);
		Assert.Equal(new[] { "parar" }, u.Log);
		Assert.Equal(new[] { 9 }, empujes);
		u = new U { Blanco = sub };
		empujes.Clear();
		Destructor.Defend(u, b => b == sub, empujes.Add);
		Assert.Equal(new[] { "parar" }, u.Log);
		Assert.Equal(new[] { 9 }, empujes);
		// blanco en superficie: el Attack genérico (a tiro → dispara)
		u = new U { Blanco = new B { ATiro = true } };
		empujes.Clear();
		Destructor.Attack(u, _ => false, empujes.Add);
		Assert.Equal(new[] { "parar", "disparar", "marca" }, u.Log);
		Assert.Empty(empujes);
		// en superficie, Defend = el Defend genérico y Attack = el Attack genérico (distintos con un blanco lejos)
		foreach (var defend in new[] { true, false })
		{
			var a = new U { Blanco = new B { DistMeta = 9, DistAncla = 9 }, Var18 = 4 };
			var g = new U { Blanco = a.Blanco, Var18 = 4 };
			if (defend) { Destructor.Defend(a, _ => false, empujes.Add); TrabajosCombate.Defend(g); }
			else { Destructor.Attack(a, _ => false, empujes.Add); TrabajosCombate.Attack(g); }
			Assert.Equal(g.Log, a.Log);
		}
		var ua = new U { Blanco = new B { DistMeta = 9, DistAncla = 9 }, Var18 = 4 };
		var ud = new U { Blanco = ua.Blanco, Var18 = 4 };
		TrabajosCombate.Attack(ua);
		TrabajosCombate.Defend(ud);
		Assert.NotEqual(ua.Log, ud.Log);   // el escenario sí distingue Attack de Defend
		// sin blanco: el genérico (Defend sin blanco busca)
		u = new U();
		Destructor.Defend(u, _ => true, empujes.Add);
		Assert.Empty(empujes);
		Assert.NotEqual(new[] { "parar" }, u.Log);
	}

	[Fact]
	public void Attack_ATiro_Dispara()
	{
		var u = new U { Blanco = new B { ATiro = true } };
		TrabajosCombate.Attack(u);
		Assert.Equal(new[] { "parar", "disparar", "marca" }, u.Log);
	}

	[Fact]
	public void Attack_Lejos_RemetaSoloSiElBlancoSeMovioMasDeTres()
	{
		var u = new U { Blanco = new B { DistMeta = 3 } };
		TrabajosCombate.Attack(u);
		Assert.Equal(new[] { "avanzar" }, u.Log);          // 3 no basta: sigue con la meta vieja
		u = new U { Blanco = new B { DistMeta = 4 } };
		TrabajosCombate.Attack(u);
		Assert.Equal(new[] { "parar", "meta-blanco", "avanzar" }, u.Log);
	}

	[Fact]
	public void Attack_SinPoderAvanzar_Aborta()
	{
		var u = new U { Blanco = new B(), PuedeAvanzar = false, Var18 = 7 };
		TrabajosCombate.Attack(u);
		Assert.Equal(new[] { "avanzar", "parar", "sacar" }, u.Log);
		Assert.Null(u.Blanco);
		Assert.Equal(0, u.Var18);
	}

	[Fact]
	public void Attack_SinBlanco_VuelveALaMetaConRadio5()
	{
		var u = new U();
		TrabajosCombate.Attack(u);
		Assert.Equal(new[] { "closegoal" }, u.Log);
		Assert.Equal(5, u.Var18);
		var j = new U(); // el jugador NO busca blanco nuevo; la CPU sí
		TrabajosCombate.Attack(j);
		Assert.DoesNotContain(j.Log, x => x.StartsWith("buscar"));
	}

	[Fact]
	public void Attack_Cpu_BuscaConVar18_YLaCorreaDelGrupoEs2xVar18()
	{
		var b = new B { ATiro = true };
		var u = new U { EsCpu = true, Var18 = 6, Encontrable = b, Grupo = 12 };
		TrabajosCombate.Attack(u);
		Assert.Equal(new[] { "buscar 6", "parar", "disparar", "marca" }, u.Log); // 12 = 2·6: aún dentro
		u = new U { EsCpu = true, Var18 = 6, Encontrable = b, Grupo = 13 };
		TrabajosCombate.Attack(u);
		Assert.Equal(new[] { "buscar 6", "parar", "meta-grupo", "closegoal" }, u.Log);
		Assert.Null(u.Blanco);
	}

	[Fact]
	public void Attack_NecesitaServicio_Aborta()
	{
		var u = new U { NecesitaServicio = true, Blanco = new B { ATiro = true } };
		TrabajosCombate.Attack(u);
		Assert.Equal(new[] { "parar", "sacar" }, u.Log);
	}

	[Fact]
	public void Defend_Correa_AlcanceMasVar18DesdeElAncla()
	{
		var u = new U { Blanco = new B { DistAncla = 7, DistMeta = 9 }, Var18 = 3 }; // 7 < 5 + 3: persigue
		TrabajosCombate.Defend(u);
		Assert.Equal(new[] { "parar", "meta-blanco", "avanzar" }, u.Log);
		u = new U { Blanco = new B { DistAncla = 8 }, Var18 = 3 };                   // 8 = 5 + 3: lo suelta
		TrabajosCombate.Defend(u);
		Assert.Equal(new[] { "parar", "marca" }, u.Log);
		Assert.Null(u.Blanco);
	}

	[Fact]
	public void Defend_NuevoBlanco_RadioUnoYPaciencia50_SinBlancoLaGasta()
	{
		var u = new U { Encontrable = new B { ATiro = true } };
		TrabajosCombate.Defend(u);
		Assert.Equal(new[] { "buscar 1", "disparar", "parar", "marca" }, u.Log);
		Assert.Equal(50, u.Paciencia);
		var v = new U { Paciencia = 2 };
		TrabajosCombate.Defend(v);
		Assert.Equal(1, v.Paciencia);
		Assert.DoesNotContain("sacar", v.Log);
		v.Paciencia = 0;
		TrabajosCombate.Defend(v);
		Assert.Contains("sacar", v.Log);
	}

	[Fact]
	public void Defend_BlancoNoTerrestre_NoHaceNada()
	{
		var u = new U { Blanco = new B { Terrestre = false, ATiro = true } };
		TrabajosCombate.Defend(u);
		Assert.Empty(u.Log);
	}

	[Fact]
	public void Buscar_Enlace0ArmadoPrimero_LuegoEl5ATiro()
	{
		var a = new B(); var c = new B();
		Assert.Same(a, TrabajosCombate.Buscar(a, true, c, true, true));
		Assert.Same(c, TrabajosCombate.Buscar(a, false, c, true, true));
		Assert.Null(TrabajosCombate.Buscar(a, false, c, true, false));
		Assert.Null(TrabajosCombate.Buscar<B>(null, false, c, false, true));
	}
}

public class AssaultTests
{
	sealed class B { public bool Armado = true; public int Dist; }

	sealed class A : IUnidadAsalto<B>
	{
		public readonly System.Collections.Generic.List<string> Log = new();
		public bool Servicio, PuedeAvanzar;
		public bool TieneGrupo { get; set; } = true;
		public bool GrupoAsaltando { get; set; } = true;
		public bool GrupoAvanzando { get; set; }
		public bool GrupoAmplio { get; set; }
		public int Punto;
		public B Hallable, DelGrupo;
		public int? Rumbo;
		public bool IrAServicio() => Servicio;
		public void DejarGrupo() => Log.Add("dejar-grupo");
		public int DistAlPuntoDelGrupo() => Punto;
		public bool AvanzarAlDestino() { Log.Add("avanzar"); return PuedeAvanzar; }
		public void Abortar() => Log.Add("abortar");
		public B Buscar(int radio) { Log.Add($"buscar {radio}"); return Hallable; }
		public bool Armado(B b) => b.Armado;
		public void Defender(B b, int radio) => Log.Add($"defender {radio}");
		public int? RumboPendiente() => Rumbo;
		public void Girar(int rumbo) => Log.Add($"girar {rumbo}");
		public B BlancoDelGrupo() => DelGrupo;
		public int DistA(B b) => b.Dist;
		public void Atacar(B b) => Log.Add("atacar");
		public void MarcarEnCombate() => Log.Add("marca");
	}

	[Fact]
	public void SinGrupoAsaltando_Aborta_YServicioDejaElGrupo()
	{
		var a = new A { GrupoAsaltando = false };
		TrabajosCombate.Assault(a);
		Assert.Equal(new[] { "marca", "abortar" }, a.Log);
		a = new A { Servicio = true };
		TrabajosCombate.Assault(a);
		Assert.Equal(new[] { "marca", "dejar-grupo" }, a.Log);
	}

	[Fact]
	public void BlancoArmado_LoDefiendeConRadioMasUno_DesarmadoSoloEnModoAmplio()
	{
		var a = new A { Hallable = new B() };
		TrabajosCombate.Assault(a);
		Assert.Equal(new[] { "marca", "buscar 5", "defender 6" }, a.Log);
		a = new A { Hallable = new B { Armado = false } };
		TrabajosCombate.Assault(a);
		Assert.DoesNotContain("defender 6", a.Log);
		a = new A { GrupoAmplio = true, Hallable = new B { Armado = false } };
		TrabajosCombate.Assault(a);
		Assert.Equal(new[] { "marca", "buscar 7", "defender 8" }, a.Log);
	}

	[Fact]
	public void LejosDelPuntoDelGrupo_SigueAvanzando_SoloAMasDe5()
	{
		var a = new A { GrupoAvanzando = true, Punto = 6, PuedeAvanzar = true };
		TrabajosCombate.Assault(a);
		Assert.Equal(new[] { "marca", "avanzar" }, a.Log);
		a = new A { GrupoAvanzando = true, Punto = 5, PuedeAvanzar = true };
		TrabajosCombate.Assault(a);
		Assert.Equal(new[] { "marca", "buscar 5", "avanzar" }, a.Log);
	}

	[Fact]
	public void SinBlanco_GiraOAtacaElBlancoDelGrupoACasiDiez()
	{
		var a = new A { Rumbo = 4 };
		TrabajosCombate.Assault(a);
		Assert.Equal(new[] { "marca", "buscar 5", "avanzar", "girar 4" }, a.Log);
		a = new A { DelGrupo = new B { Dist = 9 } };
		TrabajosCombate.Assault(a);
		Assert.Equal("atacar", a.Log[^1]);
		a = new A { DelGrupo = new B { Dist = 10 } };
		TrabajosCombate.Assault(a);
		Assert.NotEqual("atacar", a.Log[^1]);
		a = new A { GrupoAmplio = true, PuedeAvanzar = true, DelGrupo = new B { Dist = 1 } }; // con radio 7 no avanza
		TrabajosCombate.Assault(a);
		Assert.Equal(new[] { "marca", "buscar 7", "atacar" }, a.Log);
	}
}

public class OrdenesTierraTests
{
	[Theory]
	[InlineData(false, false, false, true)]
	[InlineData(true, false, true, false)]   // en vuelo: nunca (aunque detecte sumergidos)
	[InlineData(false, true, false, false)]  // sumergido sin sonar: no
	[InlineData(false, true, true, true)]    // sumergido con sonar: sí
	public void PuedeAtacar_NiAvionesNiSumergidosSinSonar(bool vuelo, bool sumergido, bool sonar, bool esperado) =>
		Assert.Equal(esperado, TrabajosCombate.PuedeAtacar(vuelo, sumergido, sonar));

	[Fact]
	public void DefenderCercano_Radio5YDefiendeConRadio6()
	{
		int? buscado = null, defendido = null;
		Assert.True(TrabajosCombate.DefenderCercano(r => { buscado = r; return "b"; }, (b, r) => defendido = r));
		Assert.Equal(5, buscado);
		Assert.Equal(6, defendido);
		defendido = null;
		Assert.False(TrabajosCombate.DefenderCercano<string>(r => null, (b, r) => defendido = r));
		Assert.Null(defendido);
	}
}

public class PersecucionAguaTests
{
	[Fact]
	public void Perseguir_RemeteCadaCincuentaSiLaMetaNoEsElBlanco()
	{
		var c = 0;
		Assert.True(TrabajosCombate.Perseguir(false, ref c));
		Assert.Equal(49, c);
		var remetas = 0;
		for (var i = 0; i < 49; i++) if (TrabajosCombate.Perseguir(false, ref c)) remetas++;
		Assert.Equal(0, remetas);
		Assert.Equal(0, c);
		Assert.True(TrabajosCombate.Perseguir(false, ref c));  // la 50.ª vuelve a re-meter
		var d = 7;
		Assert.False(TrabajosCombate.Perseguir(true, ref d));
		Assert.Equal(7, d);                                     // con la meta en el blanco no cuenta
	}
}

public class AvanceTests
{
	[Theory]
	[InlineData(false, 1, true, false, false, false)]  // sin destino
	[InlineData(true, 0, true, false, false, true)]    // no puede → para y borra
	[InlineData(true, 1, true, false, true, false)]    // llegó y aún se mueve
	[InlineData(true, 1, false, false, false, false)]  // llegó quieto: no sigue, pero NO borra
	[InlineData(true, 2, false, false, true, false)]   // en camino
	[InlineData(true, 3, false, false, true, false)]   // ocupada por otro con otro destino: sigue
	[InlineData(true, 3, false, true, false, true)]    // ocupada por uno que va al mismo destino: para y borra
	public void AvanzarAlDestino_PorResultado(bool destino, int r, bool mov, bool mismo, bool sigue, bool borra) =>
		Assert.Equal((sigue, borra), TrabajosCombate.AvanzarAlDestino(destino, r, mov, mismo));

	[Fact]
	public void GoGroup_GiraSoloSiNoAvanzaYEsCpu()
	{
		Assert.Equal(4, TrabajosCombate.GoGroup(false, true, 4));
		Assert.Null(TrabajosCombate.GoGroup(true, true, 4));
		Assert.Null(TrabajosCombate.GoGroup(false, false, 4));
		Assert.Null(TrabajosCombate.GoGroup(false, true, null));
	}

	[Fact]
	public void Ordenes_DefenderSinGrupoVuelveAlAncla_AtacarEmpujaAttack()
	{
		Assert.Equal(new[] { 0x1a, 0xa }, TrabajosCombate.OrdenDefender(false));
		Assert.Equal(new[] { 0xa }, TrabajosCombate.OrdenDefender(true));
		Assert.Equal(8, TrabajosCombate.OrdenAtacarTierra(true));
		Assert.Null(TrabajosCombate.OrdenAtacarTierra(false));
	}
}

public class PredicadosTierraTests
{
}

public class OrdenesTrabajoTests
{
	[Theory]
	[InlineData(0, false, true)]
	[InlineData(4, false, false)]
	[InlineData(0x80, false, true)]
	[InlineData(0, true, false)]
	public void Lista_SinBandera4NiServicio(int b, bool servicio, bool esperado) =>
		Assert.Equal(esperado, TrabajosCombate.Lista(b, servicio));

	[Fact]
	public void OrdenDelJugador_PideBlancoYLista()
	{
		Assert.True(TrabajosCombate.OrdenDelJugador(true, true));
		Assert.False(TrabajosCombate.OrdenDelJugador(false, true));
		Assert.False(TrabajosCombate.OrdenDelJugador(true, false));
	}
}

public class GiroTests
{
	[Fact]
	public void PasoGiro_UnPasoYEsperaDeTabla_HastaLlegar()
	{
		int r = 0, e = 0;
		Assert.True(TrabajosCombate.PasoGiro(ref r, ref e, 2, false, false, 3));
		Assert.Equal((1, 3), (r, e));
		for (var k = 0; k < 3; k++) Assert.True(TrabajosCombate.PasoGiro(ref r, ref e, 2, false, false, 3));
		Assert.Equal((1, 0), (r, e));
		Assert.True(TrabajosCombate.PasoGiro(ref r, ref e, 2, false, false, 3));
		Assert.Equal(2, r);
		e = 0;
		Assert.False(TrabajosCombate.PasoGiro(ref r, ref e, 2, false, false, 3));  // llegó
	}

	[Fact]
	public void PasoGiro_EnMovimientoOConBlanco_NoGiraPeroSigue_YDestinoInvalidoTermina()
	{
		int r = 0, e = 0;
		Assert.True(TrabajosCombate.PasoGiro(ref r, ref e, 4, true, false, 3));
		Assert.True(TrabajosCombate.PasoGiro(ref r, ref e, 4, false, true, 3));
		Assert.Equal((0, 0), (r, e));
		Assert.False(TrabajosCombate.PasoGiro(ref r, ref e, 16, false, false, 3));
	}

	[Fact]
	public void Rotate_SinRumboPendienteTermina()
	{
		Assert.False(TrabajosCombate.Rotate(null, _ => true));
		Assert.True(TrabajosCombate.Rotate(5, _ => true));
		Assert.False(TrabajosCombate.Rotate(5, _ => false));
	}
}

public class FrontalCirculoTests
{
	sealed class AzarFijo : OpenArsenal.Logica.IAzar { readonly int v; public AzarFijo(int v) { this.v = v; } public int Siguiente(int max) => v % max; }

	[Fact]
	public void PuntoEnCirculo_PrimeroAlAzarLuegoAvanzaDiezATreintaYEnvuelve()
	{
		int? a = null;
		var p = TrabajosCombate.PuntoEnCirculo(ref a, 10, (50, 50), new AzarFijo(0));
		Assert.Equal(0, a);
		Assert.Equal((60, 50), p);                                         // ángulo 0 = a la derecha (cos 0 · 10 = 10)
		TrabajosCombate.PuntoEnCirculo(ref a, 10, (50, 50), new AzarFijo(5));
		Assert.Equal(15, a);                                               // 0 + 5 + 10
		a = 350;
		TrabajosCombate.PuntoEnCirculo(ref a, 10, (50, 50), new AzarFijo(19));
		Assert.Equal(19, a);                                               // 350 + 29 = 379 → 19
		a = 80;
		var q = TrabajosCombate.PuntoEnCirculo(ref a, 10, (50, 50), new AzarFijo(0));
		Assert.Equal(90, a);
		Assert.Equal((50, 40), q);                                         // a 90° la celda sube (y − sen)
	}

	[Fact]
	public void DisparoFrontal_GiraHastaQuedarExactoYDispara()
	{
		int rec = 2, r = 0, e = 0;
		Assert.Equal(TrabajosCombate.Frontal.Nada, TrabajosCombate.DisparoFrontal(ref rec, true, true, 2, ref r, ref e, 0, 3));
		Assert.Equal((1, 1, 3), (rec, r, e));                              // recarga baja, casco un paso, espera de tabla
		TrabajosCombate.DisparoFrontal(ref rec, true, true, 2, ref r, ref e, 0x10, 3);
		Assert.Equal((1, 3), (r, e));                                      // en movimiento: ni gira ni cuenta
		r = 2;
		Assert.Equal(TrabajosCombate.Frontal.Disparar, TrabajosCombate.DisparoFrontal(ref rec, true, true, 2, ref r, ref e, 0, 3));
		Assert.Equal(TrabajosCombate.Frontal.SoltarBlanco, TrabajosCombate.DisparoFrontal(ref rec, true, false, 2, ref r, ref e, 0, 3));
		Assert.Equal(TrabajosCombate.Frontal.Nada, TrabajosCombate.DisparoFrontal(ref rec, true, true, 0xff, ref r, ref e, 0, 3));
		Assert.Equal(2, r);                                                // rumbo inválido: no gira
		e = 0;
		Assert.Equal(TrabajosCombate.Frontal.Nada, TrabajosCombate.DisparoFrontal(ref rec, true, true, 16, ref r, ref e, 0, 3));
		Assert.Equal(2, r);                                                // 16 ya es inválido
	}

	[Fact]
	public void PuntoEnCirculo_TrescientosSesentaExactoEsCero()
	{
		int? a = 350;
		TrabajosCombate.PuntoEnCirculo(ref a, 5, (0, 0), new AzarFijo(0));   // 350 + 0 + 10 = 360
		Assert.Equal(0, a);
	}
}

public class FuerzaEnemigaTests
{
	sealed class O { public bool Enemigo = true, Unidad = true; public int F; }

	[Fact]
	public void SumaUnidadesEnemigasEnLasPrimerasSCuadradoCeldas()
	{
		var mapa = new System.Collections.Generic.Dictionary<(int, int), O>
		{
			[(10, 10)] = new O { F = 5 },                       // índice 0 (centro)
			[(10, 9)] = new O { F = 7 },                        // índice 1 (anillo 1)
			[(9, 10)] = new O { F = 100, Enemigo = false },     // aliado: no cuenta
			[(11, 11)] = new O { F = 100, Unidad = false },     // edificio: no cuenta
			[(12, 10)] = new O { F = 3 },                       // anillo 2 (índices 9..24): cuenta con s = 5
		};
		int F(int s) => TrabajosCombate.FuerzaEnemigaCerca<O>(s, (10, 10), (x, y) => mapa.GetValueOrDefault((x, y)), o => o.Enemigo, o => o.Unidad, o => o.F);
		Assert.Equal(0, F(0));
		Assert.Equal(5, F(1));       // solo el centro
		Assert.Equal(12, F(3));      // centro + anillo 1 (índices 0..8)
		Assert.Equal(15, F(5));      // + anillo 2
	}
}

public class IrARefineriaTests
{
	[Fact]
	public void DeTierraVaAlPuntoB4YApilaEnRefineriaDebajoDeIr()
	{
		var (d, apila) = TrabajosCombate.IrARefineria(true, () => "b4", () => "b8");
		Assert.Equal("b4", d);
		Assert.Equal(new[] { 0x28, 1 }, apila);  // el último apilado (1 = ir) corre primero
	}

	[Fact]
	public void NavalVaAlPuntoB8()
	{
		var (d, _) = TrabajosCombate.IrARefineria(false, () => "b4", () => "b8");
		Assert.Equal("b8", d);
	}
}

public class AlTerminarRepostajeTests
{
	[Fact]
	public void ConCombustibleQuitaLaEsperaYNoInmoviliza()
	{
		Assert.Equal((false, true, false), Repostaje.AlTerminarRepostaje(false, 5));
	}

	[Fact]
	public void SinCombustibleInmovilizaYNoQuitaLaEspera()
	{
		Assert.Equal((false, false, true), Repostaje.AlTerminarRepostaje(false, 0));
	}

	[Fact]
	public void SiRepartePrimeroDaUnPaso()
	{
		Assert.True(Repostaje.AlTerminarRepostaje(true, 0).PasoDeRepostaje);
		Assert.False(Repostaje.AlTerminarRepostaje(false, 7).PasoDeRepostaje);
	}
}

public class AcercarseHastaTests
{
	static TrabajosCombate.Acercamiento A(int tope, int dist, bool meta, int avance, out bool fijo, out bool avanzo)
	{
		bool f = false, a = false;
		var r = TrabajosCombate.AcercarseHasta(tope, dist, meta, () => { a = true; return avance; }, () => f = true);
		fijo = f; avanzo = a;
		return r;
	}

	[Fact]
	public void DentroDelTopeParaSinAvanzar()
	{
		Assert.Equal(TrabajosCombate.Acercamiento.Parar, A(4, 4, false, 2, out var f, out var a));
		Assert.False(f);
		Assert.False(a);
	}

	[Fact]
	public void FueraDelTopeFijaLaMetaSoloSiCambiaYAvanza()
	{
		Assert.Equal(TrabajosCombate.Acercamiento.Sigue, A(4, 5, false, 2, out var f, out var a));
		Assert.True(f);
		Assert.True(a);
		A(4, 5, true, 2, out f, out _);
		Assert.False(f);
	}

	[Fact]
	public void CodigosDelAvance()
	{
		Assert.Equal(TrabajosCombate.Acercamiento.Llego, A(4, 9, true, 1, out _, out _));
		Assert.Equal(TrabajosCombate.Acercamiento.SigueRutaAlterna, A(4, 9, true, 0, out _, out _));
		Assert.Equal(TrabajosCombate.Acercamiento.Sigue, A(4, 9, true, 3, out _, out _));
	}

	[Fact]
	public void LaDistanciaSeComparaComoByte()
	{
		Assert.Equal(TrabajosCombate.Acercamiento.Parar, A(4, 0x103, true, 2, out _, out _));
	}
}
