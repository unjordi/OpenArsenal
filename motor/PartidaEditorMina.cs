namespace OpenArsenal.Motor
{
	public sealed partial class Partida
	{
		/// <summary>FUN_0043d369 (el editor, tras poner una mina): restaura la zona de la mina de huella <paramref name="n"/> con la esquina (x, y).</summary>
		public void RestaurarMina(int x, int y, int n) => RestaurarZonaMina(x, y, n);

		/// <summary>FUN_0040c87f: la variante (el lado del agua) de un astillero o refinería (3, 5) con la esquina (x, y); 0 en los demás tipos.</summary>
		public int VarianteDeCosta(int tipo, int x, int y) =>
			tipo is 3 or 5 ? Logica.Construccion.Colocacion.Variante(new MapaColocacion(Mundo), x, y, Datos.Edificios.Huella[tipo]) : 0;

		/// <summary>0x26c del edificio (FUN_0040d868…): su ancla en px de mundo.</summary>
		public (int Px, int Py) PxDeEdificio(Unidades.Edificio e) => PxEdificio(e.Tipo, e.Variante, e.X, e.Y);
	}
}
