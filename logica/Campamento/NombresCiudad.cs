using System.Collections.Generic;

namespace OpenArsenal.Logica.Campamento
{
	// NOMBRES DE CIUDAD de los campamentos (al empezar, FUN_004114b4): según la región del escenario se elige al azar una lista (Lista),
	// se parte por comas y a cada campamento le toca una ciudad al azar de las que quedan (Repartir).
	public static class NombresCiudad
	{
		// región 1 (0x4b8354, FUN_004113df): las 6 listas nórdicas/americanas
		static readonly string[] Region1 =
		{
			"Oslo,Rekjavik,Bergen,Copenhagen,Malmö,Maribo,Telemark,Stockholm,Uppsala,Helsinki,Riga,Kalmar",
			"Warsaw,Moscow,Riga,Murmansk,Kandhar,Kiev,Gorki,Smolensk,Novgorod,St Petersburg",
			"Kamouraska,Rimouski,Charlevoix,Montréal,Québec,Tadoussac,Alma,Chibougamau,Chicoutimi,Trois Rivière,Gaspé,Temiscamingue,Sept Îles,Natashquan",
			"Calgary,Winnipeg,Vancouver,Edmonton,Ottawa,Toronto,Montreal,Halifax,Regina,Yellowknife,Thunder Bay,Banff,Saskatoon",
			"Ushuaia,Punta Arenas,Wellington,Los Chonos,Lima,Quito,La Paz,Cuzco,Machupicchu,Santa Cruz",
			"Sapporo,Sarajevo,Grenoble,Albertville,Calgary,Salt Lake City,Lake Placid,Lillehammer,Helsinki,Nagano,Innsbrück",
		};

		// región 2 (0x4b836c, FUN_004113df): las 6 de Medio Oriente/África
		static readonly string[] Region2 =
		{
			"Teheran,Bagdad,Mossul,Tabriz,Kandhar,Kabul,Ashkabad,Ispahan,Kirkuk,Alep,Ankara,Basra,Damas,Jaffa,Izmir",
			"Durban,Pretoria,Cape Town,Tananarive,Port Elizabeth,Johannesburg,Livingstone,Lusaka,Zanzibar",
			"Cairo,Medina,Aqaba,Amman,Suez,Port Saïd,Alexandria,Gaza,Assuan,Luxor,Khartum,Samara,Djibouti,Djedda",
			"Tamanrasset,Mostaganem,Kasserin,Tunis,Sfax,Annaba,Oran,Fez,Tripoli,Djerba,Marrakech,Casablanca",
			"Pretoria,Nairobi,Zanzibar,Kinshasa,Brazzaville,Kampala,Timbuktu,Port Sudan,Cairo,Lagos,Dakar,Luanda",
			"Abidjan,Accra,Lagos,Douala,Ouagadougou,Bamako,Conakry,Dakar,Monrovia,Freetown,Agadès",
		};

		// cualquier otra región (0x4b8308, FUN_004113df): las 19 listas
		static readonly string[] Otras =
		{
			"London,Paris,Brussels,Amsterdam,Madrid,Berlin,Geneva,Dublin,Roma,Athen,Lisboa",
			"Wien,Moscow,Warsaw,Praha,Budapest,krakow,Berlin,Linz,Munchen,Zagreb,Belgrad,Bratislava,Tirana",
			"Detroit,Chicago,Washington,Boston,Baltimore,Atlanta,Memphis,New York,Toronto,Chattanooga",
			"San Diego,Los Angeles,Mexico,San Francisco,Denver,Dallas,San Diego,Las Vegas,Phoenix,Seattle",
			"Cork,Limerick,Galway,Dublin,Belfast,Shannon,Waterford,Bantry,Kinsale,Clifden,Sligo,Baltimore",
			"Samarkand,Kursk,Odessa,Tachkent,Ulan Bator,Irkoutsk,Achkabad,Karaganda,Krasnoyarsk,Omsk,Baku,Krasnodar",
			"Delhi,Karachi,Bombay,Calcutta,Goa,Bangalore,Madras,Rangoon,Bangkok,Saïgon,Hanoï,Khuala Lumpur,Singapore",
			"Tokyo,Kobe,Nogoya,Kyoto,Osaka,Yokohama,Sapporo,Okinawa,Taipei,Luzon,Hong Kong,Macao,Manilla,Midway,Pearl Harbour,Hawaï",
			"Wichita,Des Moines,Milwaukee,St Louis,Memphis,Minneapolis,Indianapolis,Kansas City,Tulsa,Cincinnati,Oklahoma City,Omaha",
			"London,Cambridge,Oxford,Bristol,Liverpool,Newcastle,Glasgow,Swansea,Brighton,Plymouth,Manchester,Birmingham,Cardiff",
			"Paris,Lyon,Dunkerque,Grenoble,Bordeaux,Toulouse,Limoges,Nancy,Marseille,Caen,Brest,St Malo,Dieppe,Calais,Orléans,Besançon",
			"Amsterdam,Bastogne,Bruxelles,Luxemburg,Namur,Bruges,Rotterdam,Utrecht,Haarlem,Eindhoven,Nimegen,Arnhem,Zwoll",
			"Hamburg,Berlin,Bremen,Dresden,München,Stuttgart,Frankfurt,Köln,Karlsruhe,Leipzig,Zürich,Lübeck,Rostock,Kiel",
			"Roma,Torino,Milano,Venezia,Treviso,Verona,Napoli,Palermo,Pompeï,Firence,Bologna,Parma",
			"Sydney,Victoria,Melbourne,Canberra,Adelaide,Perth,Brisbane,Auckland,Wellington,Dunedin,Christchurch",
			"Mexico,Managua,Panama,Caracas,Bogota,San Salvador,Guadalajara,Tijuana,Maracaibo,Porto Rico,Cancun,Miami,Santiago",
			"Montevideo,Cordoba,Santa Fe,Buenos Aires,Mar del Plata,Porto Alegre,Sao Paulo,Rio de Janeiro, Santiago,Asuncion",
			"Saverne,Bibracte,Nideck,Lyoness,Troy,Ys,Camelot,Hyperion,Alesia,Atlantis,Disneyland,Oz,Lokmar",
			"Atlanta,Montreal,Beijing,München,Athen,Sydney,Praha,Seoul,Moscow,Madrid,Paris,Roma",
		};

		// la región del escenario es 0x4ca11d; FUN_004113df elige la lista y FUN_00471a72 la parte por comas (sin recortar espacios; un tramo vacío la corta)
		public static List<string> Lista(int region, IAzar azar)
		{
			var origen = (byte)region switch { 1 => Region1, 2 => Region2, _ => Otras };
			var l = new List<string>();
			foreach (var c in origen[azar.Siguiente(origen.Length)].Split(','))
			{
				if (c.Length == 0)
					break;
				l.Add(c);
			}

			return l;
		}

		// FUN_00411482: segundo generador, a lo más 17 caracteres, la ciudad sale de la lista
		public static string[] Repartir(int campamentos, List<string> lista, IAzar azar)
		{
			var r = new string[(byte)campamentos];
			for (var i = 0; i < r.Length && lista.Count > 0; i++)
			{
				var k = azar.Siguiente(lista.Count);
				var c = lista[k];
				r[i] = c.Length > 17 ? c.Substring(0, 17) : c;
				lista.RemoveAt(k);
			}

			return r;
		}
	}
}
