using System.Collections.Generic;
using OpenArsenal.Logica.Unidades;
using Xunit;

public class VeteranosTests
{
	sealed class U { public int T, Of, Def, Nom; }

	static List<(int, int, int, int)> G(int rango, List<U> vivos, int nuevos = 900) =>
		EjercitoInicial.GuardarVeteranos(rango, new[] { (9, 2), (2, 1) }, 1, 2, vivos, u => u.T, u => u.Of, u => u.Def, u => u.Nom, 100, () => nuevos++);

	[Fact]
	public void EligeElDeMayorSuma_LoRetira_YEmpateLoGanaElUltimo()
	{
		var a = new U { T = 9, Of = 3, Def = 1, Nom = 5 }; var b = new U { T = 9, Of = 1, Def = 3, Nom = 6 }; var c = new U { T = 9, Of = 2, Def = 1, Nom = 7 };
		var r = G(1, new List<U> { a, b, c });
		Assert.Equal((9, 1, 3, 6), r[0]);   // a y b suman 4: gana el último (b)
		Assert.Equal((9, 3, 1, 5), r[1]);   // b ya no está: a
		Assert.Equal((2, 0, 1, 900), r[2]); // sin camión vivo: mínimos (tipo < 5 → of 0) y nombre nuevo
	}

	[Fact]
	public void BajoLosMinimos_NoSirve_YNombreInvalidoSeRenueva()
	{
		var flojo = new U { T = 9, Of = 1, Def = 1, Nom = 5 };   // 2 < 2 + 1 = mínimos de un tipo armado
		var r = G(1, new List<U> { flojo });
		Assert.Equal((9, 2, 1, 900), r[0]);
		var sinNombre = new U { T = 9, Of = 5, Def = 5, Nom = 100 };  // 100 ≥ totalNombres
		Assert.Equal((9, 5, 5, 900), G(1, new List<U> { sinNombre })[0]);
		Assert.Empty(G(0, new List<U> { sinNombre }));              // rango 0: lista vacía
	}
}
