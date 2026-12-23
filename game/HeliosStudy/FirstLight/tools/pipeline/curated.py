"""Hand-authored curation tables for build_data.py.

Everything in this file is APPROXIMATE, written from general astronomical
knowledge (not downloaded).  Positions are J2000 decimal degrees; where the
NED name resolver is reachable the pipeline replaces hand positions with NED's.
"""

# ------------------------------------------------------------------- stars
STAR_MAG_LIMIT = 3.0     # include every HYG star at least this bright
STAR_NEAR_PC = 5.0       # ...and every HYG star at least this close
# HYG "proper" names that must be present regardless of the cuts above.
FAMOUS_STARS = [
    "Proxima Centauri", "Rigil Kentaurus", "Toliman", "Barnard's Star", "Wolf 359",
    "Lalande 21185", "Sirius", "Ross 154", "Ross 248", "Ran", "Lacaille 9352", "Ross 128",
    "Procyon", "Altair", "Vega", "Fomalhaut", "Pollux", "Arcturus", "Capella", "Castor",
    "Aldebaran", "Regulus", "Spica", "Antares", "Betelgeuse", "Rigel", "Bellatrix", "Canopus",
    "Achernar", "Hadar", "Acrux", "Mimosa", "Deneb", "Polaris", "Alnilam", "Alnitak", "Mintaka",
    "Saiph", "Algol", "Mira", "Mizar", "Alcor", "Dubhe", "Merak", "Alkaid", "Alioth", "Thuban",
    "Albireo", "Alcyone", "Denebola", "Alphard", "Rasalhague", "Shaula", "Kochab", "Mirfak",
    "Alpheratz", "Hamal", "Diphda", "Menkar", "Enif", "Markab", "Scheat", "Algenib",
    "Helvetios", "Tau Ceti", "Kapteyn's Star", "Van Maanen's Star", "Luyten's Star",
    "Groombridge 1830", "Sadr", "Eltanin", "Kaus Australis", "Nunki", "Alhena", "Adhara",
    "Wezen", "Mirzam", "Naos", "Avior", "Miaplacidus", "Atria", "Peacock", "Alnair", "Ankaa",
    "Schedar", "Caph", "Almach", "Mirach", "Elnath", "Menkalinan", "Gacrux", "Vindemiatrix",
    "Zubenelgenubi", "Zubeneschamali", "Unukalhai", "Sabik", "Rasalgethi", "Sheliak", "Sulafat",
    "Tarazed", "Sadalsuud", "Sadalmelik", "Alderamin", "Errai", "Pleione", "Atlas", "Electra",
    "Maia", "Merope", "Taygeta", "61 Cygni A", "61 Cygni B",
]
# Well-known stars that HYG leaves without a proper name (keyed by Hipparcos number).
STAR_NAME_BY_HIP = {"8102": "Tau Ceti", "104214": "61 Cygni A", "104217": "61 Cygni B"}

# ---------------------------------------------------------------- galaxies
GALAXY_BMAG_LIMIT = 12.5

# Approximate redshift-independent distances (Mpc) keyed by OpenNGC name.
GALAXY_DIST_MPC = {
    # Local Group
    "NGC0224": 0.778, "NGC0221": 0.79, "NGC0205": 0.82, "NGC0598": 0.86, "NGC0147": 0.73,
    "NGC0185": 0.62, "NGC6822": 0.50, "IC0010": 0.79, "IC1613": 0.73, "NGC0292": 0.062,
    "ESO056-115": 0.050, "ESO351-030": 0.086, "ESO356-004": 0.147, "PGC000143": 0.93,
    "PGC088608": 0.086, "UGC05470": 0.254, "NGC3109": 1.33, "PGC029653": 1.43, "UGC05373": 1.43,
    # Sculptor / Maffei / M81 / Cen A / CVn neighbourhoods
    "NGC0055": 2.0, "NGC0300": 2.0, "NGC0253": 3.5, "NGC0247": 3.6, "NGC7793": 3.9,
    "NGC0625": 4.0, "NGC0045": 6.6, "IC0342": 3.3, "NGC1569": 3.1, "NGC1560": 3.3,
    "NGC0404": 3.1, "NGC3031": 3.6, "NGC3034": 3.6, "NGC2403": 3.2, "NGC3077": 3.8,
    "NGC2976": 3.6, "NGC2366": 3.3, "NGC4236": 4.4, "UGC04305": 3.4, "NGC5128": 3.8,
    "NGC5236": 4.6, "NGC4945": 3.7, "NGC5102": 3.7, "NGC5253": 3.6, "ESO097-013": 4.2,
    "NGC1313": 4.2, "NGC5068": 5.5, "NGC4736": 4.7, "NGC4826": 5.3, "NGC4449": 4.2,
    "NGC4214": 2.9, "NGC4244": 4.3, "NGC4395": 4.6, "NGC5204": 4.6, "NGC4605": 5.5,
    "NGC1705": 5.2, "NGC0784": 5.2, "NGC3621": 6.7,
    # 6 - 12 Mpc
    "NGC5457": 6.7, "NGC5474": 6.8, "NGC5585": 7.0, "NGC6503": 6.3, "NGC3344": 6.9,
    "NGC4258": 7.6, "NGC6946": 7.7, "NGC1156": 7.6, "NGC4631": 7.4, "NGC4656": 7.5,
    "NGC5194": 8.0, "NGC5195": 8.0, "NGC5055": 8.9, "NGC4559": 8.9, "NGC2903": 9.2,
    "NGC0925": 9.2, "NGC1291": 9.0, "NGC6744": 9.4, "NGC2683": 9.4, "NGC4594": 9.6,
    "NGC3115": 9.7, "NGC0628": 9.8, "NGC0891": 9.9, "NGC3351": 10.0, "NGC3627": 10.6,
    "NGC3379": 10.7, "NGC3368": 10.9, "NGC3384": 10.9, "NGC3628": 11.0, "NGC1023": 11.0,
    "NGC3521": 11.0, "NGC1808": 11.0, "NGC3623": 11.5, "NGC1512": 11.6, "NGC4565": 12.0,
    "NGC2997": 12.0, "NGC4725": 12.4,
    # 13 - 25 Mpc
    "NGC3556": 14.0, "NGC2841": 14.1, "NGC1068": 14.4, "NGC7331": 14.5, "NGC1097": 14.5,
    "NGC5866": 15.0, "NGC7814": 15.0, "NGC4621": 15.0, "NGC4151": 15.8, "NGC4303": 16.0,
    "NGC1672": 16.0, "NGC4321": 16.0, "NGC4486": 16.5, "NGC4406": 16.5, "NGC4649": 16.5,
    "NGC5907": 16.5, "NGC4472": 16.7, "NGC4382": 17.0, "NGC4374": 17.5, "NGC1566": 17.7,
    "NGC3992": 18.0, "NGC1365": 18.6, "NGC1300": 19.0, "NGC1399": 20.0, "NGC1232": 20.0,
    "NGC1316": 20.8, "NGC4038": 22.0, "NGC4039": 22.0,
}

GALAXY_NAME = {"UGC04305": "Holmberg II", "UGC05470": "Leo I"}   # nicer display names

# Objects not in OpenNGC (or not flagged as galaxies there).
# (name, NED query or None, ra, dec, dist_mpc or None, fallback redshift, type)
# dist None -> comoving distance from redshift (NED's if resolved, else the fallback).
EXTRA_GALAXIES = [
    ("Milky Way (Galactic Centre)", None, 266.417, -29.008, 0.0082, None, "SBbc"),
    ("Sagittarius Dwarf Spheroidal", "Sagittarius Dwarf Spheroidal", 283.83, -30.55, 0.026, None, "dSph"),
    ("Segue 1", "Segue 1", 151.767, 16.082, 0.023, None, "dSph"),
    ("Reticulum II", "Reticulum II", 53.925, -54.049, 0.030, None, "dSph"),
    ("Ursa Major II Dwarf", "Ursa Major II", 132.875, 63.130, 0.032, None, "dSph"),
    ("Willman 1", "Willman 1", 162.338, 51.050, 0.038, None, "dSph"),
    ("Coma Berenices Dwarf", "Coma Berenices Dwarf", 186.746, 23.904, 0.044, None, "dSph"),
    ("Large Magellanic Cloud", "LMC", 80.894, -69.756, 0.050, None, "SBm"),
    ("Tucana II", "Tucana II", 342.98, -58.57, 0.058, None, "dSph"),
    ("Small Magellanic Cloud", "SMC", 13.187, -72.829, 0.062, None, "SBm"),
    ("Bootes I Dwarf", "Bootes I", 210.025, 14.500, 0.066, None, "dSph"),
    ("Ursa Minor Dwarf", "Ursa Minor Dwarf", 227.285, 67.223, 0.076, None, "dSph"),
    ("Draco Dwarf", "Draco Dwarf", 260.052, 57.915, 0.076, None, "dSph"),
    ("Sculptor Dwarf", "Sculptor Dwarf Spheroidal", 15.039, -33.709, 0.086, None, "dSph"),
    ("Sextans Dwarf", "Sextans Dwarf Spheroidal", 153.262, -1.615, 0.086, None, "dSph"),
    ("Ursa Major I Dwarf", "Ursa Major I", 158.72, 51.92, 0.097, None, "dSph"),
    ("Carina Dwarf", "Carina Dwarf", 100.403, -50.966, 0.106, None, "dSph"),
    ("Crater II", "Crater II", 177.31, -18.413, 0.117, None, "dSph"),
    ("Antlia II", "Antlia II", 143.887, -36.767, 0.132, None, "dSph"),
    ("Hercules Dwarf", "Hercules Dwarf", 247.758, 12.792, 0.132, None, "dSph"),
    ("Fornax Dwarf", "Fornax Dwarf Spheroidal", 39.997, -34.449, 0.147, None, "dSph"),
    ("Leo IV Dwarf", "Leo IV", 173.238, -0.533, 0.154, None, "dSph"),
    ("Canes Venatici II Dwarf", "Canes Venatici II", 194.292, 34.321, 0.160, None, "dSph"),
    ("Canes Venatici I Dwarf", "Canes Venatici I", 202.015, 33.556, 0.218, None, "dSph"),
    ("Leo II", "Leo II", 168.370, 22.152, 0.233, None, "dSph"),
    ("Leo I", "Leo I", 152.117, 12.306, 0.254, None, "dSph"),
    ("Eridanus II", "Eridanus II", 56.088, -43.533, 0.366, None, "dSph"),
    ("Phoenix Dwarf", "Phoenix Dwarf", 27.776, -44.445, 0.415, None, "dIrr"),
    ("Leo T", "Leo T", 143.722, 17.051, 0.417, None, "dIrr"),
    ("Andromeda II", "Andromeda II", 19.124, 33.419, 0.652, None, "dSph"),
    ("Andromeda I", "Andromeda I", 11.416, 38.041, 0.745, None, "dSph"),
    ("Andromeda III", "Andromeda III", 8.891, 36.498, 0.748, None, "dSph"),
    ("Cetus Dwarf", "Cetus Dwarf Spheroidal", 6.546, -11.044, 0.755, None, "dSph"),
    ("Andromeda VII (Cassiopeia Dwarf)", "Andromeda VII", 351.632, 50.676, 0.762, None, "dSph"),
    ("Pisces Dwarf (LGS 3)", "LGS 3", 15.979, 21.885, 0.769, None, "dIrr"),
    ("Andromeda V", "Andromeda V", 17.571, 47.628, 0.773, None, "dSph"),
    ("Andromeda VI (Pegasus dSph)", "Andromeda VI", 357.943, 24.583, 0.783, None, "dSph"),
    ("Leo A", "Leo A", 149.860, 30.746, 0.80, None, "dIrr"),
    ("Tucana Dwarf", "Tucana Dwarf", 340.457, -64.419, 0.887, None, "dSph"),
    ("Pegasus Dwarf Irregular", "DDO 216", 352.151, 14.743, 0.92, None, "dIrr"),
    ("Wolf-Lundmark-Melotte", "WLM", 0.492, -15.461, 0.93, None, "dIrr"),
    ("Aquarius Dwarf", "DDO 210", 311.716, -12.848, 0.98, None, "dIrr"),
    ("Sagittarius Dwarf Irregular", "Sagittarius Dwarf Irregular", 292.496, -17.681, 1.07, None, "dIrr"),
    ("Antlia Dwarf", "Antlia Dwarf", 151.017, -27.332, 1.32, None, "dSph"),
    ("Sextans A", "Sextans A", 152.753, -4.693, 1.43, None, "dIrr"),
    ("Sextans B", "Sextans B", 150.000, 5.332, 1.43, None, "dIrr"),
    ("Maffei 1", "Maffei 1", 39.148, 59.655, 3.0, None, "E"),
    ("Maffei 2", "Maffei 2", 40.479, 59.604, 3.5, None, "SBbc"),
    ("Dwingeloo 1", "Dwingeloo 1", 44.224, 58.911, 3.0, None, "SBcd"),
    ("Holmberg II", "Holmberg II", 124.771, 70.720, 3.4, None, "dIrr"),
    ("Holmberg I", "Holmberg I", 145.135, 71.186, 3.9, None, "dIrr"),
    ("Holmberg IX", "Holmberg IX", 149.383, 69.046, 3.6, None, "dIrr"),
    ("Circinus Galaxy", "Circinus Galaxy", 213.291, -65.339, 4.2, None, "SAb"),
    ("Arp 220", "Arp 220", 233.738, 23.503, None, 0.0181, "merger"),
    ("Tadpole Galaxy", "UGC 10214", 241.55, 55.425, None, 0.0314, "SBc"),
    ("Markarian 421", "Mrk 421", 166.114, 38.209, None, 0.0300, "BL Lac"),
    ("Cartwheel Galaxy", "Cartwheel Galaxy", 9.421, -33.716, None, 0.0302, "ring"),
    ("Markarian 231", "Mrk 231", 194.059, 56.874, None, 0.0422, "Sy1"),
    ("Hoag's Object", "Hoag's Object", 229.30, 21.585, None, 0.0425, "ring"),
    ("Cygnus A", "Cygnus A", 299.868, 40.734, None, 0.0561, "radio E"),
    ("IC 1101", "IC 1101", 227.734, 5.745, None, 0.0779, "cD"),
    ("Malin 1", "Malin 1", 189.247, 14.330, None, 0.0826, "LSB"),
    ("3C 273", "3C 273", 187.278, 2.052, None, 0.1583, "quasar"),
]


def _lb(l, b):
    """Galactic l,b (deg) -> J2000 RA/Dec (deg), small standalone helper."""
    import math
    g = ((-0.0548755604162154, -0.8734370902348850, -0.4838350155487132),
         (+0.4941094278755837, -0.4448296299600112, +0.7469822444972189),
         (-0.8676661490190047, -0.1980763734312015, +0.4559837761750669))
    lr, br = math.radians(l), math.radians(b)
    v = (math.cos(br) * math.cos(lr), math.cos(br) * math.sin(lr), math.sin(br))
    e = [sum(g[j][i] * v[j] for j in range(3)) for i in range(3)]
    return round(math.degrees(math.atan2(e[1], e[0])) % 360.0, 3), round(math.degrees(math.asin(e[2])), 3)


_GA = _lb(307.0, 9.0)      # Great Attractor direction

# ---------------------------------------------------------------- clusters
# (name, NED query or None, ra, dec, dist_mpc or None, fallback redshift, kind)
# dist None -> comoving distance from redshift (NED's if resolved, else fallback).
CLUSTERS = [
    # galaxy groups
    ("Local Group", None, 10.0, 41.0, 0.45, None, "group"),
    ("IC 342/Maffei Group", None, 50.0, 64.0, 3.3, None, "group"),
    ("Sculptor Group", None, 11.9, -25.3, 3.5, None, "group"),
    ("M81 Group", None, 148.9, 69.1, 3.6, None, "group"),
    ("Centaurus A/M83 Group", None, 201.4, -43.0, 4.0, None, "group"),
    ("Canes Venatici I Group (M94 Group)", None, 192.7, 41.1, 4.5, None, "group"),
    ("M101 Group", None, 210.8, 54.35, 6.9, None, "group"),
    ("M51 Group", None, 202.5, 47.2, 8.2, None, "group"),
    ("NGC 1023 Group", None, 40.1, 39.06, 10.5, None, "group"),
    ("Leo I Group (M96 Group)", None, 161.7, 11.8, 10.7, None, "group"),
    ("Leo Triplet (M66 Group)", None, 170.06, 13.0, 10.8, None, "group"),
    ("NGC 7331 Group", None, 339.3, 34.4, 14.0, None, "group"),
    ("Ursa Major Cluster", None, 179.0, 49.0, 18.0, None, "cluster"),
    ("Dorado Group", None, 64.3, -55.8, 18.4, None, "group"),
    ("Eridanus Cluster", None, 52.5, -21.0, 23.0, None, "cluster"),
    ("NGC 5846 Group", None, 226.6, 1.6, 26.0, None, "group"),
    ("Seyfert's Sextet (HCG 79)", "HCG 079", 239.80, 20.75, None, 0.0145, "group"),
    ("Stephan's Quintet (HCG 92)", "HCG 092", 339.0, 33.96, None, 0.0215, "group"),
    ("NGC 507 Group", None, 20.9, 33.25, None, 0.0165, "group"),
    ("NGC 383 Group", None, 16.85, 32.4, None, 0.0170, "group"),
    # nearby clusters (hand distances)
    ("Virgo Cluster", "Virgo Cluster", 187.70, 12.39, 16.5, None, "cluster"),
    ("Fornax Cluster", "Fornax Cluster", 54.62, -35.45, 19.5, None, "cluster"),
    ("Antlia Cluster (Abell S636)", "Antlia Cluster", 157.5, -35.3, 40.0, None, "cluster"),
    ("Centaurus Cluster (Abell 3526)", "Abell 3526", 192.2, -41.3, 49.0, None, "cluster"),
    ("Hydra Cluster (Abell 1060)", "Abell 1060", 159.17, -27.52, 54.0, None, "cluster"),
    ("Norma Cluster (Abell 3627)", "Abell 3627", 243.6, -60.9, 68.0, None, "cluster"),
    ("Cancer Cluster", "Cancer Cluster", 125.2, 21.0, 68.0, None, "cluster"),
    ("Perseus Cluster (Abell 426)", "Abell 426", 49.95, 41.51, 74.0, None, "cluster"),
    ("Coma Cluster (Abell 1656)", "Abell 1656", 194.95, 27.98, 100.0, None, "cluster"),
    # Abell clusters, distances from redshift
    ("Abell 3565", "Abell 3565", 204.2, -33.97, None, 0.0123, "cluster"),
    ("Pavo II Cluster (Abell S805)", "Abell S0805", 281.9, -63.3, None, 0.0139, "cluster"),
    ("Abell 3574", "Abell 3574", 207.3, -30.3, None, 0.0160, "cluster"),
    ("Abell 262", "Abell 262", 28.19, 36.15, None, 0.0163, "cluster"),
    ("Abell 347", "Abell 347", 36.4, 41.9, None, 0.0184, "cluster"),
    ("Abell 569", "Abell 569", 107.3, 48.6, None, 0.0201, "cluster"),
    ("Leo Cluster (Abell 1367)", "Abell 1367", 176.15, 19.84, None, 0.0220, "cluster"),
    ("Abell 779", "Abell 779", 139.95, 33.75, None, 0.0225, "cluster"),
    ("Abell 3581", "Abell 3581", 211.87, -27.02, None, 0.0230, "cluster"),
    ("Abell 400", "Abell 400", 44.41, 6.03, None, 0.0244, "cluster"),
    ("Abell 634", "Abell 634", 123.6, 58.1, None, 0.0265, "cluster"),
    ("Abell 2666", "Abell 2666", 357.7, 27.15, None, 0.0268, "cluster"),
    ("Ophiuchus Cluster", "Ophiuchus Cluster", 258.1, -23.37, None, 0.0280, "cluster"),
    ("Abell 539", "Abell 539", 79.15, 6.45, None, 0.0284, "cluster"),
    ("Abell 4038", "Abell 4038", 356.93, -28.14, None, 0.0300, "cluster"),
    ("Abell 2199", "Abell 2199", 247.16, 39.55, None, 0.0302, "cluster"),
    ("Abell 2197", "Abell 2197", 247.0, 40.9, None, 0.0308, "cluster"),
    ("Abell 2634", "Abell 2634", 354.6, 27.03, None, 0.0314, "cluster"),
    ("Abell 496", "Abell 496", 68.4, -13.26, None, 0.0329, "cluster"),
    ("Abell 2063", "Abell 2063", 230.77, 8.6, None, 0.0349, "cluster"),
    ("Abell 2147", "Abell 2147", 240.57, 15.9, None, 0.0350, "cluster"),
    ("Abell 2052", "Abell 2052", 229.18, 7.02, None, 0.0355, "cluster"),
    ("Hercules Cluster (Abell 2151)", "Abell 2151", 241.3, 17.75, None, 0.0366, "cluster"),
    ("Abell 3571", "Abell 3571", 206.87, -32.85, None, 0.0391, "cluster"),
    ("Abell 2152", "Abell 2152", 241.35, 16.45, None, 0.0410, "cluster"),
    ("Abell 119", "Abell 119", 14.07, -1.25, None, 0.0442, "cluster"),
    ("Abell 3376", "Abell 3376", 90.4, -39.98, None, 0.0460, "cluster"),
    ("Abell 4059", "Abell 4059", 359.25, -34.76, None, 0.0475, "cluster"),
    ("Abell 3556", "Abell 3556", 201.0, -31.67, None, 0.0479, "cluster"),
    ("Abell 3558 (Shapley 8)", "Abell 3558", 201.99, -31.50, None, 0.0480, "cluster"),
    ("Abell 3562", "Abell 3562", 203.4, -31.67, None, 0.0490, "cluster"),
    ("Hydra A Cluster (Abell 780)", "Abell 780", 139.52, -12.1, None, 0.0539, "cluster"),
    ("Abell 754", "Abell 754", 137.3, -9.68, None, 0.0542, "cluster"),
    ("Abell 85", "Abell 85", 10.46, -9.3, None, 0.0551, "cluster"),
    ("Abell 3667", "Abell 3667", 303.1, -56.8, None, 0.0556, "cluster"),
    ("Abell 2319", "Abell 2319", 290.3, 43.95, None, 0.0557, "cluster"),
    ("Abell 133", "Abell 133", 15.67, -21.88, None, 0.0566, "cluster"),
    ("Abell 2256", "Abell 2256", 255.95, 78.64, None, 0.0581, "cluster"),
    ("Abell 3266", "Abell 3266", 67.8, -61.45, None, 0.0589, "cluster"),
    ("Abell 3158", "Abell 3158", 55.7, -53.6, None, 0.0597, "cluster"),
    ("Abell 1795", "Abell 1795", 207.22, 26.59, None, 0.0625, "cluster"),
    ("Corona Borealis Cluster (Abell 2065)", "Abell 2065", 230.6, 27.7, None, 0.0726, "cluster"),
    ("Abell 2670", "Abell 2670", 358.56, -10.42, None, 0.0762, "cluster"),
    ("Abell 2029", "Abell 2029", 227.73, 5.74, None, 0.0773, "cluster"),
    ("Abell 2255", "Abell 2255", 258.2, 64.06, None, 0.0806, "cluster"),
    ("Abell 2142", "Abell 2142", 239.58, 27.23, None, 0.0909, "cluster"),
    ("Abell 2218", "Abell 2218", 248.97, 66.21, None, 0.1756, "cluster"),
    ("Abell 1689", "Abell 1689", 197.87, -1.34, None, 0.1832, "cluster"),
    ("Bullet Cluster (1E 0657-56)", "Bullet Cluster", 104.6, -55.95, None, 0.296, "cluster"),
    ("Abell 370", "Abell 370", 39.97, -1.58, None, 0.375, "cluster"),
    # superclusters, walls, attractors, voids: representative centre points only
    ("Virgo Supercluster (Local Supercluster)", None, 187.70, 12.39, 16.5, None, "supercluster"),
    ("Local Void", None, 279.5, 18.0, 23.0, None, "void"),
    ("Hydra-Centaurus Supercluster", None, 180.0, -35.0, 50.0, None, "supercluster"),
    ("Great Attractor", None, _GA[0], _GA[1], 65.0, None, "attractor"),
    ("Laniakea Supercluster", None, _GA[0], _GA[1], 70.0, None, "supercluster"),
    ("Pavo-Indus Supercluster", None, 310.0, -55.0, 70.0, None, "supercluster"),
    ("Perseus-Pisces Supercluster", None, 30.0, 36.0, 75.0, None, "supercluster"),
    ("Coma Supercluster", None, 185.0, 24.0, 95.0, None, "supercluster"),
    ("CfA2 Great Wall", None, 200.0, 28.0, 105.0, None, "wall"),
    ("Ophiuchus Supercluster", None, 258.0, -20.0, 125.0, None, "supercluster"),
    ("Leo Supercluster", None, 170.0, 20.0, 135.0, None, "supercluster"),
    ("Hercules Supercluster", None, 242.0, 17.0, 160.0, None, "supercluster"),
    ("Shapley Supercluster", None, 202.0, -31.0, 200.0, None, "supercluster"),
    ("Bootes Void", None, 218.0, 46.0, 215.0, None, "void"),
    ("Ursa Major Supercluster", None, 174.0, 55.0, 240.0, None, "supercluster"),
    ("Pisces-Cetus Supercluster", None, 18.0, -10.0, 250.0, None, "supercluster"),
    ("Horologium-Reticulum Supercluster", None, 50.0, -50.0, 270.0, None, "supercluster"),
    ("Bootes Supercluster", None, 216.0, 28.0, 280.0, None, "supercluster"),
    ("Corona Borealis Supercluster", None, 232.0, 28.0, 310.0, None, "supercluster"),
    ("Sloan Great Wall", None, 195.0, 5.0, 330.0, None, "wall"),
]
