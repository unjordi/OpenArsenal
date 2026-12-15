using Godot;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>La pausa de la partida (FUN_0044dc82): alterna la pausa del Motor, el mensaje «PAUSE ON» en rojo o «PAUSE OFF» en verde
	/// (FUN_00443064) y el cambio de paleta de la pantalla, que en color verdadero es el fundido FUN_0045aa7a con la mezcla FUN_004212f1: la pantalla pasa a gris al
	/// pausar y vuelve al color al quitarla, un paso cada dos centésimas (nivel 0x40 = color, 0 = gris).</summary>
	public partial class InterfazPartida
	{
		int nivelPausa = 0x40;
		uint esperaPausa;   // DAT_004d398c, en centésimas
		FiltroProfundidad filtroProfundidad;
		ColorRect grisPausa;
		ShaderMaterial mezclaPausa;
		LetreroPausa letreroPausa;

		/// <summary>«GAME PAUSED» (FUN_0041f223, con DAT_004c9148): centrado en la pantalla, blanco, fuente 4 y alineación 0xf.</summary>
		sealed partial class LetreroPausa : Node2D
		{
			readonly Interfaz recorte = new();
			public Vector2 Pantalla;

			public override void _Draw()
			{
				recorte.Recorte = new Interfaz.Rect { X0 = 0, Y0 = 0, X1 = (short)(Pantalla.X - 1), Y1 = (short)(Pantalla.Y - 1) };
				new Widgets.PintorGodot(this, recorte).TextoAlineado((int)Pantalla.X / 2, (int)Pantalla.Y / 2, "GAME PAUSED", 0xffffff, 0xf, 4);
			}
		}

		const string MezclaGris = @"shader_type canvas_item;
uniform sampler2D pantalla : hint_screen_texture, filter_nearest;
uniform float nivel = 1.0;
void fragment() {
	vec3 c = texture(pantalla, SCREEN_UV).rgb;
	float g = (c.r + c.g + c.b) / 3.0;   // el gris de la pausa (FUN_0045ac3d en el modo de paleta) · FUN_004212f1: (nivel·color + (0x40 − nivel)·(r + g + b) / 3) / 0x40
	COLOR = vec4(c * nivel + vec3(g) * (1.0 - nivel), 1.0);
}";

		// FUN_0045ac72: al pausar o quitar la pausa la pantalla cambia a la paleta de gris o regresa al color
		internal void AlternarPausa()
		{
			partida.AlternarPausa();
			Hud.AgregarMensaje(ui, partida.Pausada ? "PAUSE ON" : "PAUSE OFF", partida.Pausada ? ui.Rojo : ui.Verde, 0xffff);
			esperaPausa = 0;   // FUN_0045aa7a: el temporizador arranca en 0
		}

		/// <summary>Cada cuadro: FUN_0045aa10 hacia el gris (en pausa) o hacia el color.</summary>
		void CuadroPausa()
		{
			var meta = partida.Pausada ? 0 : 0x40;
			if (nivelPausa != meta)
			{
				esperaPausa -= System.Math.Min(esperaPausa, relojUi.Centesimas);
				if (esperaPausa == 0)
				{
					esperaPausa = 2;
					nivelPausa += meta > nivelPausa ? 1 : -1;
				}
			}

			if (nivelPausa == 0x40 && grisPausa == null)
				return;
			if (grisPausa == null)
			{
				mezclaPausa = new ShaderMaterial { Shader = new Shader { Code = MezclaGris } };
				var capa = new CanvasLayer { Layer = 93 };   // sobre el mapa y la interfaz (50–60), bajo el oscurecimiento (94) y el cursor (100)
				capa.AddChild(grisPausa = new ColorRect { Material = mezclaPausa, MouseFilter = Control.MouseFilterEnum.Ignore });
				capa.AddChild(letreroPausa = new LetreroPausa());
				GetParent().AddChild(capa);
			}

			grisPausa.Size = GetViewport().GetVisibleRect().Size;
			letreroPausa.Visible = partida.Pausada;
			letreroPausa.Scale = new Vector2(Escala, Escala);
			if (letreroPausa.Pantalla != grisPausa.Size / Escala)
			{
				letreroPausa.Pantalla = grisPausa.Size / Escala;
				letreroPausa.QueueRedraw();
			}

			grisPausa.Visible = nivelPausa < 0x40;
			mezclaPausa.SetShaderParameter("nivel", nivelPausa / 64f);
		}
	}
}
