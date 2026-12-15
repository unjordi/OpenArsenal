// GENERADO por herramientas/motor-datos.py desde docs/tabla-vslots.csv (herramientas/tabla-vslots.py, medido en el exe) — no editar a mano.
namespace OpenArsenal.Motor.Datos
{
	// Vslots CONSTANTES de cada tipo (getters «return n;» de su vtable), por tipo; −1 = en ese tipo la vslot no es constante o es otro método.
	public static class Vslots
	{
		// 0x4: tamaño del objeto en bytes (lo copia el relevo del carro, FUN_00472ca4)
		public static readonly int[] UnidadTamano =
		{
			112,   // 0 FUN_0042c178
			112,   // 1 FUN_0042c178
			112,   // 2 FUN_0042c178
			116,   // 3 FUN_00466a6e
			112,   // 4 FUN_0042c178
			116,   // 5 FUN_00466a6e
			112,   // 6 FUN_0042c178
			112,   // 7 FUN_0042c178
			116,   // 8 FUN_00466a6e
			116,   // 9 FUN_00466a6e
			116,   // 10 FUN_00466a6e
			116,   // 11 FUN_00466a6e
			120,   // 12 FUN_0047121f
			116,   // 13 FUN_00466a6e
			112,   // 14 FUN_0042c178
			112,   // 15 FUN_0042c178
			112,   // 16 FUN_0042c178
			112,   // 17 FUN_0042c178
			112,   // 18 FUN_0042c178
			116,   // 19 FUN_00466a6e
			116,   // 20 FUN_00466a6e
			116,   // 21 FUN_00466a6e
			124,   // 22 FUN_00467d3d
			120,   // 23 FUN_0047121f
			120,   // 24 FUN_0047121f
			116,   // 25 FUN_00466a6e
			112,   // 26 FUN_0042c178
			112,   // 27 FUN_0042c178
			116,   // 28 FUN_00466a6e
			116,   // 29 FUN_00466a6e
			116,   // 30 FUN_00466a6e
			116,   // 31 FUN_00466a6e
			116,   // 32 FUN_00466a6e
			116,   // 33 FUN_00466a6e
			116,   // 34 FUN_00466a6e
			116,   // 35 FUN_00466a6e
			116,   // 36 FUN_00466a6e
			116,   // 37 FUN_00466a6e
			116,   // 38 FUN_00466a6e
			92,   // 39 FUN_00416968
			92,   // 40 FUN_00416968
			92,   // 41 FUN_00416968
			92,   // 42 FUN_00416968
			92,   // 43 FUN_00416968
			116,   // 44 FUN_00466a6e
			120,   // 45 FUN_0047121f
			120,   // 46 FUN_0047121f
			120,   // 47 FUN_0047121f
			120,   // 48 FUN_0047121f
			120,   // 49 FUN_0047121f
			120,   // 50 FUN_0047121f
			120,   // 51 FUN_0047121f
			120,   // 52 FUN_0047121f
			120,   // 53 FUN_0047121f
			120,   // 54 FUN_0047121f
		};

		// 0x50: ¿puede patrullar? (la celda de patrulla del menú de unidad, FUN_00456c9f)
		public static readonly int[] UnidadPatrulla =
		{
			0,   // 0 FUN_004020eb
			0,   // 1 FUN_004020eb
			0,   // 2 FUN_004020eb
			0,   // 3 FUN_004020eb
			1,   // 4 FUN_00401f6e
			0,   // 5 FUN_004020eb
			0,   // 6 FUN_004020eb
			0,   // 7 FUN_004020eb
			0,   // 8 FUN_004020eb
			0,   // 9 FUN_004020eb
			0,   // 10 FUN_004020eb
			0,   // 11 FUN_004020eb
			0,   // 12 FUN_004020eb
			0,   // 13 FUN_004020eb
			0,   // 14 FUN_004020eb
			0,   // 15 FUN_004020eb
			0,   // 16 FUN_004020eb
			0,   // 17 FUN_004020eb
			0,   // 18 FUN_004020eb
			0,   // 19 FUN_004020eb
			0,   // 20 FUN_004020eb
			1,   // 21 FUN_00401f6e
			0,   // 22 FUN_004020eb
			0,   // 23 FUN_004020eb
			0,   // 24 FUN_004020eb
			0,   // 25 FUN_004020eb
			0,   // 26 FUN_004020eb
			0,   // 27 FUN_004020eb
			0,   // 28 FUN_004020eb
			1,   // 29 FUN_00401f6e
			0,   // 30 FUN_004020eb
			0,   // 31 FUN_004020eb
			0,   // 32 FUN_004020eb
			0,   // 33 FUN_004020eb
			0,   // 34 FUN_004020eb
			0,   // 35 FUN_004020eb
			0,   // 36 FUN_004020eb
			0,   // 37 FUN_004020eb
			0,   // 38 FUN_004020eb
			0,   // 39 FUN_004020eb
			0,   // 40 FUN_004020eb
			0,   // 41 FUN_004020eb
			0,   // 42 FUN_004020eb
			0,   // 43 FUN_004020eb
			1,   // 44 FUN_00401f6e
			1,   // 45 FUN_00401f6e
			0,   // 46 FUN_004020eb
			0,   // 47 FUN_004020eb
			0,   // 48 FUN_004020eb
			0,   // 49 FUN_004020eb
			0,   // 50 FUN_004020eb
			0,   // 51 FUN_004020eb
			0,   // 52 FUN_004020eb
			0,   // 53 FUN_004020eb
			0,   // 54 FUN_004020eb
		};

		// 0x8c: ¿el foco dibuja el alcance de su arma? (la vslot 0x304, FUN_00418593)
		public static readonly int[] UnidadMuestraAlcance =
		{
			0,   // 0 FUN_004020eb
			0,   // 1 FUN_004020eb
			0,   // 2 FUN_004020eb
			0,   // 3 FUN_004020eb
			0,   // 4 FUN_004020eb
			1,   // 5 FUN_00401f6e
			1,   // 6 FUN_00401f6e
			1,   // 7 FUN_00401f6e
			1,   // 8 FUN_00401f6e
			1,   // 9 FUN_00401f6e
			1,   // 10 FUN_00401f6e
			1,   // 11 FUN_00401f6e
			1,   // 12 FUN_00401f6e
			1,   // 13 FUN_00401f6e
			1,   // 14 FUN_00401f6e
			0,   // 15 FUN_004020eb
			0,   // 16 FUN_004020eb
			0,   // 17 FUN_004020eb
			0,   // 18 FUN_004020eb
			0,   // 19 FUN_004020eb
			0,   // 20 FUN_004020eb
			1,   // 21 FUN_00401f6e
			1,   // 22 FUN_00401f6e
			1,   // 23 FUN_00401f6e
			1,   // 24 FUN_00401f6e
			0,   // 25 FUN_004020eb
			0,   // 26 FUN_004020eb
			1,   // 27 FUN_00401f6e
			0,   // 28 FUN_004020eb
			0,   // 29 FUN_004020eb
			1,   // 30 FUN_00401f6e
			1,   // 31 FUN_00401f6e
			1,   // 32 FUN_00401f6e
			1,   // 33 FUN_00401f6e
			1,   // 34 FUN_00401f6e
			1,   // 35 FUN_00401f6e
			1,   // 36 FUN_00401f6e
			1,   // 37 FUN_00401f6e
			1,   // 38 FUN_00401f6e
			1,   // 39 FUN_00401f6e
			1,   // 40 FUN_00401f6e
			1,   // 41 FUN_00401f6e
			1,   // 42 FUN_00401f6e
			1,   // 43 FUN_00401f6e
			1,   // 44 FUN_00401f6e
			0,   // 45 FUN_004020eb
			1,   // 46 FUN_00401f6e
			1,   // 47 FUN_00401f6e
			1,   // 48 FUN_00401f6e
			1,   // 49 FUN_00401f6e
			1,   // 50 FUN_00401f6e
			1,   // 51 FUN_00401f6e
			1,   // 52 FUN_00401f6e
			1,   // 53 FUN_00401f6e
			1,   // 54 FUN_00401f6e
		};

		// 0xa4: 0 en toda unidad (en los edificios es otro método)
		public static readonly int[] UnidadA4 =
		{
			0,   // 0 FUN_00419ac8
			0,   // 1 FUN_00419ac8
			0,   // 2 FUN_00419ac8
			0,   // 3 FUN_00419ac8
			0,   // 4 FUN_00419ac8
			0,   // 5 FUN_00419ac8
			0,   // 6 FUN_00419ac8
			0,   // 7 FUN_00419ac8
			0,   // 8 FUN_00419ac8
			0,   // 9 FUN_00419ac8
			0,   // 10 FUN_00419ac8
			0,   // 11 FUN_00419ac8
			0,   // 12 FUN_00419ac8
			0,   // 13 FUN_00419ac8
			0,   // 14 FUN_00419ac8
			0,   // 15 FUN_00419ac8
			0,   // 16 FUN_00419ac8
			0,   // 17 FUN_00419ac8
			0,   // 18 FUN_00419ac8
			0,   // 19 FUN_00419ac8
			0,   // 20 FUN_00419ac8
			0,   // 21 FUN_00419ac8
			0,   // 22 FUN_00419ac8
			0,   // 23 FUN_00419ac8
			0,   // 24 FUN_00419ac8
			0,   // 25 FUN_00419ac8
			0,   // 26 FUN_00419ac8
			0,   // 27 FUN_00419ac8
			0,   // 28 FUN_00419ac8
			0,   // 29 FUN_00419ac8
			0,   // 30 FUN_00419ac8
			0,   // 31 FUN_00419ac8
			0,   // 32 FUN_00419ac8
			0,   // 33 FUN_00419ac8
			0,   // 34 FUN_00419ac8
			0,   // 35 FUN_00419ac8
			0,   // 36 FUN_00419ac8
			0,   // 37 FUN_00419ac8
			0,   // 38 FUN_00419ac8
			0,   // 39 FUN_00419ac8
			0,   // 40 FUN_00419ac8
			0,   // 41 FUN_00419ac8
			0,   // 42 FUN_00419ac8
			0,   // 43 FUN_00419ac8
			0,   // 44 FUN_00419ac8
			0,   // 45 FUN_00419ac8
			0,   // 46 FUN_00419ac8
			0,   // 47 FUN_00419ac8
			0,   // 48 FUN_00419ac8
			0,   // 49 FUN_00419ac8
			0,   // 50 FUN_00419ac8
			0,   // 51 FUN_00419ac8
			0,   // 52 FUN_00419ac8
			0,   // 53 FUN_00419ac8
			0,   // 54 FUN_00419ac8
		};

		// 0xa8: el tipo (índice de la tabla de unidades)
		public static readonly int[] UnidadTipo =
		{
			0,   // 0 FUN_004020eb
			1,   // 1 FUN_00401f6e
			2,   // 2 FUN_004199e6
			3,   // 3 FUN_00419d20
			4,   // 4 FUN_00419943
			5,   // 5 FUN_00419e41
			6,   // 6 FUN_00419ba1
			7,   // 7 FUN_0040e3c8
			8,   // 8 FUN_0040e378
			9,   // 9 FUN_00419e5f
			10,   // 10 FUN_00419ef8
			11,   // 11 FUN_00419f8a
			12,   // 12 FUN_0041a07e
			13,   // 13 FUN_00419f93
			14,   // 14 FUN_0041a0fb
			15,   // 15 FUN_00419ad2
			16,   // 16 FUN_00419b93
			17,   // 17 FUN_00419b17
			18,   // 18 FUN_00419a54
			19,   // 19 FUN_0041a7fe
			20,   // 20 FUN_0041a992
			21,   // 21 FUN_0041ad15
			22,   // 22 FUN_0041abf7
			23,   // 23 FUN_0041ac00
			24,   // 24 FUN_0041ac09
			25,   // 25 FUN_0041a272
			26,   // 26 FUN_0041a9b9
			27,   // 27 FUN_0041ac17
			28,   // 28 FUN_0041aaf6
			29,   // 29 FUN_0041a35f
			30,   // 30 FUN_0041a368
			31,   // 31 FUN_0041a44d
			32,   // 32 FUN_0041a563
			33,   // 33 FUN_0041a371
			34,   // 34 FUN_0041a456
			35,   // 35 FUN_0041a618
			36,   // 36 FUN_0041a621
			37,   // 37 FUN_0041a557
			38,   // 38 FUN_0041a697
			39,   // 39 FUN_0041b306
			40,   // 40 FUN_0041b37e
			41,   // 41 FUN_0041b38f
			42,   // 42 FUN_0041b3d3
			43,   // 43 FUN_0041bfc5
			44,   // 44 FUN_0041ad63
			45,   // 45 FUN_0041ae74
			46,   // 46 FUN_0041af1f
			47,   // 47 FUN_0041b028
			48,   // 48 FUN_0041b0b7
			49,   // 49 FUN_0041b01f
			50,   // 50 FUN_0041a459
			51,   // 51 FUN_0041b0c0
			52,   // 52 FUN_0041b10d
			53,   // 53 FUN_0041b03c
			54,   // 54 FUN_0041b1b6
		};

		// 0xac: tipo de edificio que la atiende (servicio); 255 = ninguno (defensas y aviones en vuelo)
		public static readonly int[] UnidadAtiende =
		{
			1,   // 0 FUN_0047bafd
			1,   // 1 FUN_0047bafd
			1,   // 2 FUN_0047bafd
			1,   // 3 FUN_0047bafd
			1,   // 4 FUN_0047bafd
			1,   // 5 FUN_0047bafd
			1,   // 6 FUN_0047bafd
			1,   // 7 FUN_0047bafd
			1,   // 8 FUN_0047bafd
			1,   // 9 FUN_0047bafd
			1,   // 10 FUN_0047bafd
			1,   // 11 FUN_0047bafd
			1,   // 12 FUN_0047bafd
			1,   // 13 FUN_0047bafd
			1,   // 14 FUN_0047bafd
			9,   // 15 FUN_00472bfc
			9,   // 16 FUN_00472bfc
			9,   // 17 FUN_00472bfc
			9,   // 18 FUN_00472bfc
			3,   // 19 FUN_00419d20
			3,   // 20 FUN_00419d20
			3,   // 21 FUN_00419d20
			3,   // 22 FUN_00419d20
			3,   // 23 FUN_00419d20
			3,   // 24 FUN_00419d20
			3,   // 25 FUN_00419d20
			3,   // 26 FUN_00419d20
			3,   // 27 FUN_00419d20
			3,   // 28 FUN_00419d20
			4,   // 29 FUN_00403bdf
			4,   // 30 FUN_00403bdf
			4,   // 31 FUN_00403bdf
			4,   // 32 FUN_00403bdf
			4,   // 33 FUN_00403bdf
			4,   // 34 FUN_00403bdf
			4,   // 35 FUN_00403bdf
			4,   // 36 FUN_00403bdf
			4,   // 37 FUN_00403bdf
			4,   // 38 FUN_00403bdf
			255,   // 39 FUN_00407b4a
			255,   // 40 FUN_00407b4a
			255,   // 41 FUN_00407b4a
			255,   // 42 FUN_00407b4a
			255,   // 43 FUN_00407b4a
			3,   // 44 FUN_00419d20
			255,   // 45 FUN_00407b4a
			255,   // 46 FUN_00407b4a
			255,   // 47 FUN_00407b4a
			255,   // 48 FUN_00407b4a
			255,   // 49 FUN_00407b4a
			255,   // 50 FUN_00407b4a
			255,   // 51 FUN_00407b4a
			255,   // 52 FUN_00407b4a
			255,   // 53 FUN_00407b4a
			255,   // 54 FUN_00407b4a
		};

		// 0x3b0 de los aviones en vuelo (45–54): la marca del minimapa que pone su caída (FUN_00405f06 → ~FUN_0047b19e)
		public static readonly int[] UnidadMarcaMinimapa =
		{
			-1,   // 0
			-1,   // 1
			-1,   // 2
			-1,   // 3
			-1,   // 4
			-1,   // 5
			-1,   // 6
			-1,   // 7
			-1,   // 8
			-1,   // 9
			-1,   // 10
			-1,   // 11
			-1,   // 12
			-1,   // 13
			-1,   // 14
			-1,   // 15
			-1,   // 16
			-1,   // 17
			-1,   // 18
			-1,   // 19
			-1,   // 20
			-1,   // 21
			-1,   // 22
			-1,   // 23
			-1,   // 24
			-1,   // 25
			-1,   // 26
			-1,   // 27
			-1,   // 28
			-1,   // 29
			-1,   // 30
			-1,   // 31
			-1,   // 32
			-1,   // 33
			-1,   // 34
			-1,   // 35
			-1,   // 36
			-1,   // 37
			-1,   // 38
			-1,   // 39
			-1,   // 40
			-1,   // 41
			-1,   // 42
			-1,   // 43
			-1,   // 44
			49,   // 45 FUN_00408472
			49,   // 46 FUN_00408472
			5,   // 47 FUN_0041b02b
			49,   // 48 FUN_00408472
			49,   // 49 FUN_00408472
			5,   // 50 FUN_0041b02b
			49,   // 51 FUN_00408472
			49,   // 52 FUN_00408472
			49,   // 53 FUN_00408472
			66,   // 54 FUN_0041b1b9
		};

		// 0x498 de los carros (15–18): desplazamiento de sprite del arma cargada que dibuja el carro encima (0 = nada; dibujo del paso 13)
		public static readonly int[] UnidadSpriteCarga =
		{
			-1,   // 0
			-1,   // 1
			-1,   // 2
			-1,   // 3
			-1,   // 4
			-1,   // 5
			-1,   // 6
			-1,   // 7
			-1,   // 8
			-1,   // 9
			-1,   // 10
			-1,   // 11
			-1,   // 12
			-1,   // 13
			-1,   // 14
			3940,   // 15 FUN_00419ad5
			4784,   // 16 FUN_00419b96
			4272,   // 17 FUN_00419b1a
			0,   // 18 FUN_00419ac8
			-1,   // 19
			-1,   // 20
			-1,   // 21
			-1,   // 22
			-1,   // 23
			-1,   // 24
			-1,   // 25
			-1,   // 26
			-1,   // 27
			-1,   // 28
			-1,   // 29
			-1,   // 30
			-1,   // 31
			-1,   // 32
			-1,   // 33
			-1,   // 34
			-1,   // 35
			-1,   // 36
			-1,   // 37
			-1,   // 38
			-1,   // 39
			-1,   // 40
			-1,   // 41
			-1,   // 42
			-1,   // 43
			-1,   // 44
			-1,   // 45
			-1,   // 46
			-1,   // 47
			-1,   // 48
			-1,   // 49
			-1,   // 50
			-1,   // 51
			-1,   // 52
			-1,   // 53
			-1,   // 54
		};

		// 0x4a4 del avión posado (29–38): alcance en celdas desde su base (FUN_004040e7)
		public static readonly int[] UnidadAlcanceBase =
		{
			-1,   // 0
			-1,   // 1
			-1,   // 2
			-1,   // 3
			-1,   // 4
			-1,   // 5
			-1,   // 6
			-1,   // 7
			-1,   // 8
			-1,   // 9
			-1,   // 10
			-1,   // 11
			-1,   // 12
			-1,   // 13
			-1,   // 14
			-1,   // 15
			-1,   // 16
			-1,   // 17
			-1,   // 18
			-1,   // 19
			-1,   // 20
			-1,   // 21
			-1,   // 22
			-1,   // 23
			-1,   // 24
			-1,   // 25
			-1,   // 26
			-1,   // 27
			-1,   // 28
			25,   // 29 FUN_0041a272
			25,   // 30 FUN_0041a272
			25,   // 31 FUN_0041a272
			50,   // 32 FUN_0041a459
			50,   // 33 FUN_0041a459
			50,   // 34 FUN_0041a459
			80,   // 35 FUN_0041a55a
			110,   // 36 FUN_0041a624
			80,   // 37 FUN_0041a55a
			50,   // 38 FUN_0041a459
			-1,   // 39
			-1,   // 40
			-1,   // 41
			-1,   // 42
			-1,   // 43
			-1,   // 44
			-1,   // 45
			-1,   // 46
			-1,   // 47
			-1,   // 48
			-1,   // 49
			-1,   // 50
			-1,   // 51
			-1,   // 52
			-1,   // 53
			-1,   // 54
		};

		// 0x4: tamaño del objeto en bytes
		public static readonly int[] EdificioTamano =
		{
			76,   // 0 FUN_00409ce7
			76,   // 1 FUN_00409ce7
			76,   // 2 FUN_00409ce7
			80,   // 3 FUN_00461443
			76,   // 4 FUN_00409ce7
			80,   // 5 FUN_00461443
			76,   // 6 FUN_00409ce7
			76,   // 7 FUN_00409ce7
			76,   // 8 FUN_00409ce7
			76,   // 9 FUN_00409ce7
			80,   // 10 FUN_00461443
			76,   // 11 FUN_00409ce7
			76,   // 12 FUN_00409ce7
			80,   // 13 FUN_004288c9
			140,   // 14 FUN_0042899e
		};

		// 0x7c: ¿su menú ofrece unidades? (FUN_004579cd)
		public static readonly int[] EdificioProduce =
		{
			0,   // 0 FUN_004020eb
			1,   // 1 FUN_00401f6e
			0,   // 2 FUN_004020eb
			1,   // 3 FUN_00401f6e
			1,   // 4 FUN_00401f6e
			0,   // 5 FUN_004020eb
			1,   // 6 FUN_00401f6e
			0,   // 7 FUN_004020eb
			1,   // 8 FUN_00401f6e
			1,   // 9 FUN_00401f6e
			0,   // 10 FUN_004020eb
			0,   // 11 FUN_004020eb
			0,   // 12 FUN_004020eb
			0,   // 13 FUN_004020eb
			0,   // 14 FUN_004020eb
		};

		// 0x80: ¿su menú lleva la botonera de cantidades 1–9? (FUN_004579cd)
		public static readonly int[] EdificioCantidades =
		{
			0,   // 0 FUN_004020eb
			1,   // 1 FUN_00401f6e
			0,   // 2 FUN_004020eb
			1,   // 3 FUN_00401f6e
			1,   // 4 FUN_00401f6e
			0,   // 5 FUN_004020eb
			0,   // 6 FUN_004020eb
			0,   // 7 FUN_004020eb
			0,   // 8 FUN_004020eb
			1,   // 9 FUN_00401f6e
			0,   // 10 FUN_004020eb
			0,   // 11 FUN_004020eb
			0,   // 12 FUN_004020eb
			0,   // 13 FUN_004020eb
			0,   // 14 FUN_004020eb
		};

		// 0x84: ¿su menú lleva el botón de reparar 0x3fa? (FUN_004579cd)
		public static readonly int[] EdificioRepara =
		{
			0,   // 0 FUN_004020eb
			1,   // 1 FUN_00401f6e
			0,   // 2 FUN_004020eb
			1,   // 3 FUN_00401f6e
			0,   // 4 FUN_004020eb
			0,   // 5 FUN_004020eb
			0,   // 6 FUN_004020eb
			0,   // 7 FUN_004020eb
			0,   // 8 FUN_004020eb
			1,   // 9 FUN_00401f6e
			0,   // 10 FUN_004020eb
			0,   // 11 FUN_004020eb
			0,   // 12 FUN_004020eb
			0,   // 13 FUN_004020eb
			0,   // 14 FUN_004020eb
		};

		// 0xa8: el tipo (índice de la tabla de edificios; 13 = campamento, 14 = grupo)
		public static readonly int[] EdificioTipo =
		{
			0,   // 0 FUN_004020eb
			1,   // 1 FUN_00401f6e
			2,   // 2 FUN_004199e6
			3,   // 3 FUN_00419d20
			4,   // 4 FUN_00419943
			5,   // 5 FUN_00419e41
			6,   // 6 FUN_00419ba1
			7,   // 7 FUN_0040e3c8
			8,   // 8 FUN_0040e378
			9,   // 9 FUN_00419e5f
			10,   // 10 FUN_00419ef8
			11,   // 11 FUN_00419f8a
			12,   // 12 FUN_0041a07e
			13,   // 13 FUN_00419f93
			14,   // 14 FUN_0041a0fb
		};

		// 0x254: categoría del grupo de la IA que ancla (FUN_00426b98)
		public static readonly int[] EdificioCategoria =
		{
			0,   // 0 FUN_004020eb
			2,   // 1 FUN_004199e6
			0,   // 2 FUN_004020eb
			3,   // 3 FUN_00419d20
			4,   // 4 FUN_00419943
			0,   // 5 FUN_004020eb
			0,   // 6 FUN_004020eb
			0,   // 7 FUN_004020eb
			7,   // 8 FUN_0040e3c8
			0,   // 9 FUN_004020eb
			1,   // 10 FUN_00401f6e
			6,   // 11 FUN_00419ba1
			5,   // 12 FUN_00419e41
			0,   // 13 FUN_004020eb
			0,   // 14 FUN_004020eb
		};

		// 0x4: tamaño del objeto en bytes
		public static readonly System.Collections.Generic.Dictionary<string, int> OtraTamano = new()
		{
			{ "MotionList", 40 },   // FUN_004721fd
			{ "Tree", 40 },   // FUN_004721fd
		};
	}
}
