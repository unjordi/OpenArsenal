using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	public class SuperGunTests
	{
		// 0x168 de la Super Gun mide con su 0xb0 = FUN_00419e4a (el arma de la tabla, 16, alcance 25) aunque lleve +0x30 & 0x8000: con ella
		// toma el 888 a 22 celdas; con la regla del tanque (arma 9, alcance 4) no tendría nada a tiro. Sin la bandera, lo mismo.
		[ConRecursosTheory]
		[InlineData(true)]
		[InlineData(false)]
		public void LaSuperGunMideConSuArmaAunqueLleveLaBanderaDelTanque(bool mejorada)
		{
			var p = PartidaDelExe.Cargar();
			var f = (IPartidaFabrica)p;
			var sg = (Quieto)p.PorId(1765);
			if (mejorada)
				sg.BanderasObjeto |= 0x8000;
			var b888 = p.PorId(888);
			p.ApuntarRotonda(new object[] { p.PorId(1710) }, new[] { b888 });
			Assert.True(f.Enlace(sg, 0, out var blanco));
			Assert.Same(b888, blanco);
		}
	}
}
