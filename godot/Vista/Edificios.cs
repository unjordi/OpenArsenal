using System;
using System.Collections.Generic;
using Godot;
using OpenArsenal.Presentacion.Vista;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Los edificios de la partida (presentacion/Vista/VistaEdificio, FUN_00409e45) en la lista de dibujo de cada cuadro: base (capa 1) y techo
	/// (capa 3) del banco del clima, sus partes animadas (lista +0x44 del Motor), el barco en grada del astillero, el nombre del HQ y los avisos de
	/// contaminado y de aviso, que parpadean con las fases del marcapasos (DAT_004d4b5e / DAT_004d4b5d). Se recorren los edificios vivos del Motor en
	/// cada cuadro: el que nace se ve y el que se destruye deja de verse sin registrarlo.</summary>
	public sealed class Edificios
	{
		const int PrimerFrameClima = 5852;
		readonly Banco clima, sprites;
		readonly Objetos objetos;
		readonly Func<int, int> colorDe;
		readonly Func<int, string> ciudad;
		readonly List<TextoVista> nombres = new();

		/// <param name="ciudad">Nombre de la ciudad del jugador (para el HQ: la de su dueño original).</param>
		public Edificios(Banco clima, Banco sprites, Objetos objetos, Func<int, int> colorDe, Func<int, string> ciudad)
		{
			(this.clima, this.sprites, this.objetos, this.colorDe, this.ciudad) = (clima, sprites, objetos, colorDe, ciudad);
		}

		/// <summary>La base del edificio en el banco del clima por su tipo y variante (Datos.Clases.SpriteEdificio, vslot 0x278); es la misma que trae el archivo.</summary>
		static int Frame(Motor.Unidades.Edificio e)
		{
			var tabla = Motor.Datos.Clases.SpriteEdificio;
			return e.Tipo < tabla.Length && tabla[e.Tipo] is { } t && (e.Variante & 0xf) < t.Length ? t[e.Variante & 0xf] : -1;
		}

		/// <summary>Los edificios que se vieron en el último <see cref="Encolar"/> (FUN_00409e45 los dibujó): su edificio y su +0x10/+0x12, para el humo de la vista.</summary>
		public readonly List<(Motor.Unidades.Edificio E, int Ax, int Ay)> Vistos = new();

		/// <summary>Encola cada edificio vivo de <paramref name="lista"/> en la lista de dibujo del cuadro. <paramref name="vista"/>: lo que ve la cámara; el
		/// edificio cuya base y techo no la tocan (FUN_0046f992) no deja partes, barco, nombre ni avisos. <paramref name="px"/>: su +0x10/+0x12 (vslot 0x26c).</summary>
		public void Encolar(IEnumerable<Motor.Unidades.Edificio> lista, Func<Motor.Unidades.Edificio, (int X, int Y)> px, Func<Vector2, Vector2> cerca,
			Rect2? vista, bool fase5e, bool fase5d)
		{
			Vistos.Clear();
			var nombre = 0;
			foreach (var e in lista)
			{
				if (e.Tipo >= Motor.Datos.Edificios.Huella.Length)
					continue;   // campamentos y grupos de la IA: no se dibujan
				var frame = Frame(e);
				if (frame < PrimerFrameClima)
					continue;
				var n = Motor.Datos.Edificios.Huella[e.Tipo];
				int ax0 = VistaEdificio.Ancla(e.X, n), ay0 = VistaEdificio.Ancla(e.Y, n), ex0 = e.X * 24, ey0 = e.Y * 24;   // FUN_00409dcd: esquina·24 + lado·12
				var a = cerca(new Vector2(ax0, ay0));
				int ax = (int)a.X, ay = (int)a.Y, ex = ax - (ax0 - ex0), ey = ay - (ay0 - ey0);
				var partes = new List<ParteVista>();
				foreach (var p in e.Partes)
					partes.Add(new ParteVista(p.Capa, p.X, p.Y, p.Sprite, p.Dueno));
				var piezas = VistaEdificio.Piezas(ax, ay, ex, ey, frame, e.Dueno, e.Banderas, partes, fase5e, fase5d);
				Clima(piezas[0], 1, ay);
				Clima(piezas[1], 3, ay);
				var seVe = VistaEdificio.SeVe(frame, ax, ay, vista is { } v ? (f, x, y) => EnVistaBanco(clima, PrimerFrameClima, f, x, y, v) : null);
				if (!seVe)
					continue;
				var (opx, opy) = px(e);
				Vistos.Add((e, opx, opy));
				for (var i = 0; i < partes.Count; i++)   // las partes, en su capa, ordenadas por el ancla del edificio más la suya
				{
					var q = piezas[i + 2];
					objetos.Agregar(sprites, q.Frame, q.X, q.Y, q.Capa, ay + partes[i].Y, Tintes.De(colorDe(q.Color)));
				}

				// los avisos van tras las partes: contaminado 2378 con el color 6, aviso 365 con el del dueño, en la esquina de la huella y la capa 5 (FUN_0046fbad / FUN_0046fc77)
				for (var i = 2 + partes.Count; i < piezas.Count; i++)
				{
					var q = piezas[i];
					if (q.Frame == VistaEdificio.Contaminado || q.Frame == VistaEdificio.Aviso)
						objetos.Agregar(sprites, q.Frame, q.X, q.Y, 5, ey, Tintes.De(q.Frame == VistaEdificio.Contaminado ? 6 : colorDe(q.Color)));
				}

				if (e.Tipo == 3)   // el astillero: el barco en grada (vslot 0x334), ordenado por la grada
				{
					var (gx, gy) = e.Variante is 1 or 2 ? (e.X + 1, e.Y + 2) : (e.X + 2, e.Y + 1);
					var b = VistaEdificio.BarcoEnGrada(e.X, e.Y, e.Variante, e.Encargo, (e.Palabra22 & 0x60) != 0,
						e.Trabajos.Leer(9), e.Trabajos.Leer(10), (int)(e.Banderas >> 24), e.Dueno,
						vista is { } vb ? (f, x, y) => EnVistaBanco(sprites, 0, f, x - ax0 + ax, y - ay0 + ay, vb) : null);
					if (b is { } bb)
						objetos.Agregar(sprites, bb.Frame, bb.X - ax0 + ax, bb.Y - ay0 + ay, 2, (int)cerca(new Vector2(gx * 24 + 12, gy * 24 + 12)).Y,
							Tintes.De(colorDe(bb.Color)));
				}

				if (e.Tipo == 10)   // el HQ: el nombre de la ciudad de su dueño original (FUN_0046159a → FUN_00468fb8, alineación 0xd, fuente 7, capa 5)
				{
					if (nombre == nombres.Count)
					{
						var t0 = new TextoVista(7, 0xd) { ZIndex = 5 };
						objetos.AddChild(t0);
						nombres.Add(t0);
					}

					var tv = nombres[nombre++];
					var t = VistaEdificio.NombreHQ(ax, ay, 5, e.Variante, ciudad(e.DuenoOriginal), e.Dueno);
					tv.Poner(t.Texto, Tintes.ColorDe(colorDe(t.Color)));
					tv.Position = new Vector2(t.X, t.Y);
					tv.Visible = true;
				}
			}

			for (var i = nombre; i < nombres.Count; i++)
				nombres[i].Visible = false;

			void Clima(SpriteEnCapa p, int capa, int anclaY) =>
				objetos.Agregar(clima, p.Frame - PrimerFrameClima, p.X, p.Y, capa, anclaY, Tintes.De(colorDe(p.Color)));
		}

		static bool EnVistaBanco(Banco banco, int primero, int frame, int x, int y, Rect2 v)
		{
			var f = frame - primero;
			if (f < 0 || f >= banco.Cantidad)
				return false;
			var (w, h, dx, dy) = banco.Cabecera(f);
			return VistaEdificio.EnVista(w, h, dx, dy, (short)x, (short)y, (short)v.Position.X, (short)v.Position.Y, (short)(v.End.X - 1), (short)(v.End.Y - 1));
		}
	}
}
