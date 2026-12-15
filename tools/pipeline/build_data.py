#!/usr/bin/env python3
"""Ascension data pipeline: builds the compact JSON files in data/ from real
astronomy catalogues.  Re-runnable; downloads are cached in data/raw/.

    python3 tools/pipeline/build_data.py            # use cache where present
    python3 tools/pipeline/build_data.py --refresh  # re-download everything

Frame used by EVERY output: Sun-centred galactic Cartesian (right-handed),
    +x -> Galactic Centre (l=0,b=0), +y -> l=90 (direction of galactic
    rotation), +z -> North Galactic Pole.
Units: parsecs for exoplanets/host_systems/stars/sun_path, megaparsecs for
galaxies/clusters.  Standard library only.
"""
import csv
import datetime
import io
import json
import math
import os
import subprocess
import sys
import time
import urllib.parse
import urllib.request

sys.dont_write_bytecode = True
import curated  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
DATA = os.path.join(ROOT, "data")
RAW = os.path.join(DATA, "raw")
REFRESH = "--refresh" in sys.argv

EXO_TAP = "https://exoplanetarchive.ipac.caltech.edu/TAP/sync"
EXO_QUERY = ("select pl_name,hostname,ra,dec,sy_dist,pl_rade,pl_bmasse,pl_eqt,"
             "st_spectype,st_teff,disc_year from pscomppars order by pl_name")
HYG_REPO = "https://github.com/astronexus/HYG-Database.git"
HYG_FILE = os.path.join("hyg", "hyg", "CURRENT", "hygdata_v41.csv")
ONGC_REPO = "https://github.com/mattiaverga/OpenNGC.git"
NED_LOOKUP = "https://ned.ipac.caltech.edu/srs/ObjectLookup"

C_KMS = 299792.458
H0 = 70.0          # km/s/Mpc, used for redshift-based distances
OMEGA_M = 0.3
PC_PER_AU = 1.0 / 206264.806247
KMS_TO_PC_PER_YR = 1.0227121650e-6

# ---------------------------------------------------------------- coordinates
# ICRS/J2000 equatorial -> galactic rotation matrix (Hipparcos definition).
_G = ((-0.0548755604162154, -0.8734370902348850, -0.4838350155487132),
      (+0.4941094278755837, -0.4448296299600112, +0.7469822444972189),
      (-0.8676661490190047, -0.1980763734312015, +0.4559837761750669))


def unit_gal(ra_deg, dec_deg):
    ra, dec = math.radians(ra_deg), math.radians(dec_deg)
    e = (math.cos(dec) * math.cos(ra), math.cos(dec) * math.sin(ra), math.sin(dec))
    return tuple(sum(_G[i][j] * e[j] for j in range(3)) for i in range(3))


def gal_lb(ra_deg, dec_deg):
    x, y, z = unit_gal(ra_deg, dec_deg)
    return math.degrees(math.atan2(y, x)) % 360.0, math.degrees(math.asin(max(-1, min(1, z))))


def lb_to_radec(l_deg, b_deg):
    l, b = math.radians(l_deg), math.radians(b_deg)
    g = (math.cos(b) * math.cos(l), math.cos(b) * math.sin(l), math.sin(b))
    e = tuple(sum(_G[j][i] * g[j] for j in range(3)) for i in range(3))  # transpose
    return math.degrees(math.atan2(e[1], e[0])) % 360.0, math.degrees(math.asin(e[2]))


def xyz(ra, dec, dist, nd):
    if ra is None or dec is None or dist is None:
        return None, None, None
    u = unit_gal(ra, dec)
    return tuple(round(c * dist, nd) + 0.0 for c in u)


def sep_deg(ra1, dec1, ra2, dec2):
    a, b = unit_gal(ra1, dec1), unit_gal(ra2, dec2)
    return math.degrees(math.acos(max(-1.0, min(1.0, sum(p * q for p, q in zip(a, b))))))


def comoving_mpc(z):
    """Line-of-sight comoving distance, flat LCDM (H0, OMEGA_M)."""
    if z <= 0:
        return 0.0
    n = 200
    h = z / n
    s = 0.0
    for i in range(n + 1):
        zi = i * h
        w = 1 if i in (0, n) else (4 if i % 2 else 2)
        s += w / math.sqrt(OMEGA_M * (1 + zi) ** 3 + 1 - OMEGA_M)
    return C_KMS / H0 * s * h / 3.0


def v_local_group(v_helio, ra, dec):
    """Heliocentric -> Local Group frame (Karachentsev & Makarov 1996)."""
    l, b = (math.radians(v) for v in gal_lb(ra, dec))
    return (v_helio - 79.0 * math.cos(l) * math.cos(b)
            + 296.0 * math.sin(l) * math.cos(b) - 36.0 * math.sin(b))


# ------------------------------------------------------------------ utilities
def fnum(s):
    try:
        v = float(s)
        return v if math.isfinite(v) else None
    except (TypeError, ValueError):
        return None


def rnd(v, n):
    return None if v is None else round(v, n)


def sig(v, n=4):
    if v is None:
        return None
    if v == 0:
        return 0.0
    r = round(v, n - 1 - int(math.floor(math.log10(abs(v)))))
    return int(r) if abs(r) >= 10 ** (n - 1) else r


def mdate(path):
    t = os.path.getmtime(path)
    return datetime.datetime.fromtimestamp(t, datetime.timezone.utc).strftime("%Y-%m-%d")


def fetch(url, dest, timeout=180):
    if os.path.exists(dest) and os.path.getsize(dest) > 0 and not REFRESH:
        return dest
    print("  downloading", url[:110])
    req = urllib.request.Request(url, headers={"User-Agent": "ascension-data-pipeline"})
    with urllib.request.urlopen(req, timeout=timeout) as r:
        body = r.read()
    with open(dest + ".tmp", "wb") as f:
        f.write(body)
    os.replace(dest + ".tmp", dest)
    return dest


def clone(repo, name):
    dest = os.path.join(RAW, name)
    if os.path.isdir(dest) and not REFRESH:
        return dest
    if os.path.isdir(dest):
        subprocess.run(["git", "-C", dest, "pull", "--depth", "1", "--ff-only"], check=False)
        return dest
    print("  cloning", repo)
    subprocess.run(["git", "clone", "--depth", "1", repo, dest], check=True)
    return dest


def write_json(name, obj):
    path = os.path.join(DATA, name)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(obj, f, ensure_ascii=False, separators=(",", ":"), allow_nan=False)
        f.write("\n")
    return os.path.getsize(path)


def hms(s):
    p = [float(x) for x in s.split(":")]
    return (p[0] + p[1] / 60 + p[2] / 3600) * 15.0


def dms(s):
    sign = -1.0 if s.strip().startswith("-") else 1.0
    p = [abs(float(x)) for x in s.split(":")]
    return sign * (p[0] + p[1] / 60 + p[2] / 3600)


# ------------------------------------------------------------------ NED names
class Ned:
    """Cached NED name resolver (position + redshift for curated objects)."""

    def __init__(self):
        self.path = os.path.join(RAW, "ned_lookup.json")
        self.cache = {}
        if os.path.exists(self.path) and not REFRESH:
            with open(self.path, encoding="utf-8") as f:
                self.cache = json.load(f)
        self.ok = True
        self.dirty = False
        self.used = 0

    def lookup(self, name):
        if name in self.cache:
            return self.cache[name]
        if not self.ok:
            return None
        url = NED_LOOKUP + "?" + urllib.parse.urlencode({"json": json.dumps({"name": {"v": name}})})
        try:
            req = urllib.request.Request(url, headers={"User-Agent": "ascension-data-pipeline"})
            with urllib.request.urlopen(req, timeout=30) as r:
                d = json.loads(r.read().decode("utf-8"))
        except Exception as e:  # blocked / offline: stop asking, keep hand values
            print("  NED lookup unavailable (%s); using hand-authored positions" % e)
            self.ok = False
            return None
        p = d.get("Preferred") or {}
        pos = p.get("Position") or {}
        res = None
        if pos.get("RA") is not None:
            res = {"name": p.get("Name"), "ra": pos["RA"], "dec": pos["Dec"],
                   "z": (p.get("Redshift") or {}).get("Value"),
                   "type": (p.get("ObjType") or {}).get("Value")}
        self.cache[name] = res
        self.dirty = True
        time.sleep(0.15)
        return res

    def refine(self, query, ra, dec, tol):
        """Return (ra, dec, z, matched) using NED when it agrees with the hand position."""
        r = self.lookup(query) if query else None
        if r and sep_deg(ra, dec, r["ra"], r["dec"]) <= tol:
            self.used += 1
            return r["ra"], r["dec"], r["z"], True
        return ra, dec, None, False

    def save(self):
        if self.dirty:
            with open(self.path, "w", encoding="utf-8") as f:
                json.dump(self.cache, f, indent=0, sort_keys=True)


# ------------------------------------------------------------------ exoplanets
def build_exoplanets():
    url = EXO_TAP + "?" + urllib.parse.urlencode({"query": EXO_QUERY, "format": "csv"})
    path = fetch(url, os.path.join(RAW, "pscomppars.csv"))
    with open(path, encoding="utf-8", newline="") as f:
        rows = list(csv.DictReader(f))
    planets, hosts = [], {}
    for r in rows:
        ra, dec, d = fnum(r["ra"]), fnum(r["dec"]), fnum(r["sy_dist"])
        if d is not None and d <= 0:
            d = None
        x, y, z = xyz(ra, dec, d, 3)
        yr = fnum(r["disc_year"])
        teff = fnum(r["st_teff"])
        p = {"name": r["pl_name"], "host": r["hostname"],
             "ra": rnd(ra, 5), "dec": rnd(dec, 5), "dist_pc": sig(d, 6),
             "radius_e": sig(fnum(r["pl_rade"])), "mass_e": sig(fnum(r["pl_bmasse"])),
             "eq_temp_k": sig(fnum(r["pl_eqt"])),
             "st_spectype": r["st_spectype"].strip() or None,
             "st_teff": None if teff is None else int(round(teff)),
             "disc_year": None if yr is None else int(yr),
             "x": x, "y": y, "z": z}
        planets.append(p)
        h = hosts.get(p["host"])
        if h is None:
            h = hosts[p["host"]] = {"host": p["host"], "ra": p["ra"], "dec": p["dec"],
                                    "dist_pc": p["dist_pc"], "x": x, "y": y, "z": z,
                                    "st_spectype": p["st_spectype"], "st_teff": p["st_teff"],
                                    "planet_count": 0, "planets": []}
        else:  # fill gaps from sibling rows
            for k in ("ra", "dec", "dist_pc", "x", "y", "z", "st_spectype", "st_teff"):
                if h[k] is None and p[k] is not None:
                    h[k] = p[k]
        h["planet_count"] += 1
        h["planets"].append(p["name"])
    hosts = sorted(hosts.values(), key=lambda h: h["host"])
    return planets, hosts, mdate(path), url


# ----------------------------------------------------------------------- stars
def build_stars():
    path = os.path.join(clone(HYG_REPO, "hyg"), os.path.relpath(HYG_FILE, "hyg"))
    famous = {n.lower() for n in curated.FAMOUS_STARS}
    out = []
    with open(path, encoding="utf-8", newline="") as f:
        for r in csv.DictReader(f):
            mag, dist = fnum(r["mag"]), fnum(r["dist"])
            proper = r["proper"].strip() or curated.STAR_NAME_BY_HIP.get(r["hip"], "")
            if proper == "Sol":
                out.append({"name": "Sun", "alt": None, "ra": 0.0, "dec": 0.0, "dist_pc": 0.0,
                            "spectype": "G2V", "mag": -26.7, "x": 0.0, "y": 0.0, "z": 0.0})
                continue
            if dist is None or dist <= 0 or dist >= 99999:   # HYG uses 100000 for "unknown"
                continue
            if not ((mag is not None and mag <= curated.STAR_MAG_LIMIT)
                    or dist <= curated.STAR_NEAR_PC or proper.lower() in famous):
                continue
            ra, dec = fnum(r["ra"]) * 15.0, fnum(r["dec"])
            bayer = (r["bayer"].strip() + " " + r["con"].strip()).strip() if r["bayer"].strip() else ""
            ids = [bayer, " ".join(r["gl"].split()),
                   ("HIP " + r["hip"]) if r["hip"] else "", ("HD " + r["hd"]) if r["hd"] else ""]
            ids = [i for i in ids if i]
            name = proper or (ids[0] if ids else "HYG " + r["id"])
            alt = next((i for i in ids if i != name), None)
            x, y, z = xyz(ra, dec, dist, 3)
            out.append({"name": name, "alt": alt, "ra": round(ra, 5), "dec": round(dec, 5),
                        "dist_pc": sig(dist, 5), "spectype": r["spect"].strip() or None,
                        "mag": mag, "x": x, "y": y, "z": z})
    out.sort(key=lambda s: s["dist_pc"])
    return out, mdate(path)


# -------------------------------------------------------------------- galaxies
def build_galaxies(ned):
    repo = clone(ONGC_REPO, "openngc")
    rows = []
    for fn in ("NGC.csv", "addendum.csv"):
        with open(os.path.join(repo, "database_files", fn), encoding="utf-8", newline="") as f:
            rows += [r for r in csv.DictReader(f, delimiter=";") if r["Type"] == "G"]
    out, stats, seen = [], {}, set()
    for r in rows:
        key = r["Name"]
        b, v = fnum(r["B-Mag"]), fnum(r["V-Mag"])
        mag = v if v is not None else b
        bright = (b is not None and b <= curated.GALAXY_BMAG_LIMIT) or \
                 (b is None and v is not None and v <= curated.GALAXY_BMAG_LIMIT - 0.8)
        if not (bright or r["M"] or key in curated.GALAXY_DIST_MPC):
            continue
        if not r["RA"] or not r["Dec"]:
            continue
        ra, dec = hms(r["RA"]), dms(r["Dec"])
        zred = fnum(r["Redshift"])
        vh = fnum(r["RadVel"])
        if vh is None and zred is not None:
            vh = zred * C_KMS
        if key in curated.GALAXY_DIST_MPC:
            dist, src = curated.GALAXY_DIST_MPC[key], "curated"
        elif vh is not None and vh < 2700 and sep_deg(ra, dec, 187.706, 12.391) < 8.0:
            dist, src = 16.5, "virgo_member"
        elif vh is not None and vh < 2500 and sep_deg(ra, dec, 54.621, -35.450) < 4.0:
            dist, src = 19.5, "fornax_member"
        elif vh is not None and v_local_group(vh, ra, dec) >= 400.0:
            dist, src = comoving_mpc(v_local_group(vh, ra, dec) / C_KMS), "hubble_flow"
        else:
            stats["dropped_no_distance"] = stats.get("dropped_no_distance", 0) + 1
            continue
        if key.startswith(("NGC", "IC")):
            pre = "NGC" if key.startswith("NGC") else "IC"
            cat = pre + " " + key[len(pre):].lstrip("0")
        else:
            cat = key
        common = r["Common names"].split(",")[0].strip() or None
        if r["M"]:
            name, alt = "M" + r["M"].lstrip("0"), cat
        elif common:
            name, alt, common = common, cat, None
        else:
            name, alt = cat, None
        if key in curated.GALAXY_NAME:
            name, alt = curated.GALAXY_NAME[key], cat
        if name in seen:            # shared common names (e.g. Antennae pair) -> catalogue id
            name, alt, common = cat, None, common or name
        seen.add(name)
        x, y, z = xyz(ra, dec, dist, 4)
        stats[src] = stats.get(src, 0) + 1
        out.append({"name": name, "alt": alt, "common": common, "ra": round(ra, 4),
                    "dec": round(dec, 4), "dist_mpc": sig(dist, 4), "dist_src": src,
                    "type": r["Hubble"].strip() or None, "mag": mag, "x": x, "y": y, "z": z})
    # hand-authored additions (Local Group dwarfs + famous objects absent from OpenNGC)
    for name, q, ra, dec, dist, zh, typ in curated.EXTRA_GALAXIES:
        if name in seen or any(sep_deg(ra, dec, g["ra"], g["dec"]) < 0.15 for g in out):
            continue
        ra, dec, zn, hit = ned.refine(q, ra, dec, 1.0)
        src = "hand"
        if dist is None:
            dist, src = comoving_mpc(zn if (hit and zn) else zh), "redshift"
        x, y, z = xyz(ra, dec, dist, 4)
        stats[src] = stats.get(src, 0) + 1
        out.append({"name": name, "alt": None, "common": None, "ra": round(ra, 4),
                    "dec": round(dec, 4), "dist_mpc": sig(dist, 4), "dist_src": src,
                    "type": typ, "mag": None, "x": x, "y": y, "z": z})
    out.sort(key=lambda g: g["dist_mpc"])
    return out, stats, mdate(os.path.join(repo, "database_files", "NGC.csv"))


# -------------------------------------------------------------------- clusters
def build_clusters(ned):
    out = []
    for name, q, ra, dec, dist, zh, kind in curated.CLUSTERS:
        ra, dec, zn, hit = ned.refine(q, ra, dec, 1.5)
        src = "hand"
        if dist is None:
            zuse = zn if (hit and zn and abs(zn - zh) < 0.2 * zh + 0.003) else zh
            dist, src = comoving_mpc(zuse), ("ned_redshift" if zuse is zn else "hand_redshift")
        x, y, z = xyz(ra, dec, dist, 3)
        out.append({"name": name, "ra": round(ra, 3), "dec": round(dec, 3),
                    "dist_mpc": sig(dist, 4), "dist_src": src, "pos_src": "NED" if hit else "hand",
                    "kind": kind, "x": x, "y": y, "z": z})
    out.sort(key=lambda c: c["dist_mpc"])
    return out


# -------------------------------------------------------------------- sun path
def build_sun_path():
    r0, v = 8200.0, 230.0                    # pc, km/s
    v_pc_yr = v * KMS_TO_PC_PER_YR

    def point(s_pc):
        th = s_pc / r0                       # angle swept about the Galactic Centre
        return r0 * (1.0 - math.cos(th)), r0 * math.sin(th), 0.0, s_pc / v_pc_yr

    fine = []
    for i in range(0, 101):                  # 0..5000 AU every 50 AU
        s_au = i * 50.0
        x, y, z, t = point(s_au * PC_PER_AU)
        fine.append({"s_au": s_au, "t_yr": round(t, 3), "x": float("%.10g" % x),
                     "y": float("%.10g" % y), "z": 0.0})
    coarse = []
    for i in range(0, 101):                  # 0..500 pc every 5 pc
        s = i * 5.0
        x, y, z, t = point(s)
        coarse.append({"s_pc": s, "t_yr": int(round(t)), "x": round(x, 4), "y": round(y, 4), "z": 0.0})
    return {
        "frame": "Sun-centred galactic Cartesian at t=0 (fixed, non-rotating); parsecs; "
                 "+x to Galactic Centre, +y to l=90 deg, +z to North Galactic Pole",
        "model": "Circular galactocentric orbit (LSR approximation). Ignores the Sun's "
                 "peculiar motion (~18 km/s toward the solar apex) and vertical oscillation.",
        "constants": {"r0_pc": r0, "v_kms": v, "v_pc_per_yr": v_pc_yr,
                      "v_au_per_yr": v_pc_yr / PC_PER_AU, "heading_l_deg": 90.0, "heading_b_deg": 0.0,
                      "galactic_centre_xyz_pc": [r0, 0.0, 0.0],
                      "orbital_period_yr": 2 * math.pi * r0 / v_pc_yr,
                      "au_per_pc": 1.0 / PC_PER_AU, "kms_to_pc_per_yr": KMS_TO_PC_PER_YR},
        "formula": "theta = s / r0; x = r0*(1-cos(theta)); y = r0*sin(theta); z = 0; t = s / v",
        "fine": {"step_au": 50.0, "span_au": 5000.0, "points": fine},
        "coarse": {"step_pc": 5.0, "span_pc": 500.0, "points": coarse},
    }


# ---------------------------------------------------------------------- checks
def find(items, name, key="name"):
    for i in items:
        if i[key] == name:
            return i
    raise AssertionError("missing record: " + name)


def norm(o):
    return math.sqrt(o["x"] ** 2 + o["y"] ** 2 + o["z"] ** 2)


def check_xyz(items, dkey, tol):
    for o in items:
        if o[dkey] is None:
            assert o["x"] is None and o["y"] is None and o["z"] is None, o
        else:
            assert o["x"] is not None and abs(norm(o) - o[dkey]) <= tol + 1e-3 * o[dkey], o
        if o["ra"] is not None:
            assert 0.0 <= o["ra"] < 360.0001 and -90.0 <= o["dec"] <= 90.0, o


def sanity(planets, hosts, stars, galaxies, clusters, sun):
    assert len(planets) > 5500, len(planets)
    assert len({p["name"] for p in planets}) == len(planets), "duplicate planet names"
    assert sum(h["planet_count"] for h in hosts) == len(planets)
    assert 3500 < len(hosts) < len(planets)
    check_xyz(planets, "dist_pc", 0.01)
    check_xyz(hosts, "dist_pc", 0.01)
    prox = find(planets, "Proxima Cen b")
    assert 1.25 < prox["dist_pc"] < 1.35, prox
    assert abs(gal_lb(prox["ra"], prox["dec"])[0] - 313.9) < 0.5, "Proxima galactic longitude"
    assert find(hosts, "TRAPPIST-1", "host")["planet_count"] == 7
    assert 150 <= len(stars) <= 300, len(stars)
    check_xyz(stars, "dist_pc", 0.01)
    for n in curated.FAMOUS_STARS:
        find(stars, n)
    assert 1.25 < find(stars, "Proxima Centauri")["dist_pc"] < 1.35
    assert 2.5 < find(stars, "Sirius")["dist_pc"] < 2.75
    assert 7.3 < find(stars, "Vega")["dist_pc"] < 8.0
    assert 100 < find(stars, "Betelgeuse")["dist_pc"] < 250
    assert 300 <= len(galaxies) <= 1500, len(galaxies)
    check_xyz(galaxies, "dist_mpc", 0.001)
    assert len({g["name"] for g in galaxies}) == len(galaxies), "duplicate galaxy names"
    m31 = find(galaxies, "M31")
    assert 0.74 < m31["dist_mpc"] < 0.82, m31
    l, b = gal_lb(m31["ra"], m31["dec"])
    assert abs(l - 121.17) < 0.2 and abs(b + 21.57) < 0.2, (l, b)
    for n in ("M33", "M87", "M81", "M104", "Large Magellanic Cloud", "Small Magellanic Cloud",
              "Milky Way (Galactic Centre)", "Centaurus A", "Leo I"):
        find(galaxies, n)
    assert 0.045 < find(galaxies, "Large Magellanic Cloud")["dist_mpc"] < 0.055
    assert 14 < find(galaxies, "M87")["dist_mpc"] < 19
    assert max(g["dist_mpc"] for g in galaxies if g["dist_src"] == "hubble_flow") < 400
    assert 30 <= len(clusters) <= 110, len(clusters)
    check_xyz(clusters, "dist_mpc", 0.01)
    assert 14 < find(clusters, "Virgo Cluster")["dist_mpc"] < 19
    assert 90 < find(clusters, "Coma Cluster (Abell 1656)")["dist_mpc"] < 110
    assert 60 < find(clusters, "Perseus Cluster (Abell 426)")["dist_mpc"] < 85
    last = sun["coarse"]["points"][-1]
    assert abs(math.hypot(last["x"], last["y"]) - 500) < 2 and last["y"] > 490 and last["x"] > 0
    f = sun["fine"]["points"][-1]
    assert abs(f["y"] / PC_PER_AU - 5000) < 1e-3 and 95 < f["t_yr"] < 110, f
    assert 2.0e8 < sun["constants"]["orbital_period_yr"] < 2.4e8


# ------------------------------------------------------------------------ main
def main():
    os.makedirs(RAW, exist_ok=True)
    today = datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%d")
    print("[1/5] exoplanets (NASA Exoplanet Archive)")
    planets, hosts, exo_date, exo_url = build_exoplanets()
    print("[2/5] stars (HYG)")
    stars, hyg_date = build_stars()
    ned = Ned()
    print("[3/5] galaxies (OpenNGC + curated list, NED name resolver)")
    galaxies, gstats, ongc_date = build_galaxies(ned)
    print("[4/5] clusters (curated list, NED name resolver)")
    clusters = build_clusters(ned)
    ned.save()
    print("[5/5] sun path")
    sun = build_sun_path()

    sanity(planets, hosts, stars, galaxies, clusters, sun)

    frame_pc = "Sun-centred galactic Cartesian, parsecs (+x Galactic Centre, +y l=90, +z NGP)"
    frame_mpc = "Sun-centred galactic Cartesian, megaparsecs (+x Galactic Centre, +y l=90, +z NGP)"
    ned_ack = ("This research has made use of the NASA/IPAC Extragalactic Database (NED), which is "
               "funded by the National Aeronautics and Space Administration and operated by the "
               "California Institute of Technology.")
    exo_ack = ("This research has made use of the NASA Exoplanet Archive, which is operated by the "
               "California Institute of Technology, under contract with the National Aeronautics and "
               "Space Administration under the Exoplanet Exploration Program.")
    sizes = {}
    sizes["exoplanets.json"] = write_json("exoplanets.json", planets)
    sizes["host_systems.json"] = write_json("host_systems.json", hosts)
    sizes["stars.json"] = write_json("stars.json", stars)
    sizes["galaxies.json"] = write_json("galaxies.json", galaxies)
    sizes["clusters.json"] = write_json("clusters.json", clusters)
    sizes["sun_path.json"] = write_json("sun_path.json", sun)
    ned_note = ("NED name resolver refined positions/redshifts for %d curated objects" % ned.used
                if ned.used else "NED unreachable or unused: hand-authored positions kept")
    manifest = {
        "generated": today,
        "generator": "tools/pipeline/build_data.py",
        "coordinate_frame": {"pc_files": frame_pc, "mpc_files": frame_mpc,
                             "equatorial": "ra/dec in decimal degrees, ICRS/J2000"},
        "outputs": {
            "exoplanets.json": {
                "records": len(planets), "bytes": sizes["exoplanets.json"], "frame": frame_pc,
                "source": "NASA Exoplanet Archive, Planetary Systems Composite Parameters (pscomppars)",
                "url": exo_url, "retrieved": exo_date, "fallback": None,
                "licence": "Public data; acknowledgement requested", "credit": exo_ack,
                "notes": "%d planets have no distance and therefore null x,y,z"
                         % sum(1 for p in planets if p["x"] is None)},
            "host_systems.json": {
                "records": len(hosts), "bytes": sizes["host_systems.json"], "frame": frame_pc,
                "source": "Derived from exoplanets.json (NASA Exoplanet Archive pscomppars)",
                "url": exo_url, "retrieved": exo_date, "fallback": None,
                "licence": "Public data; acknowledgement requested", "credit": exo_ack},
            "stars.json": {
                "records": len(stars), "bytes": sizes["stars.json"], "frame": frame_pc,
                "source": "HYG Database v4.1 (Hipparcos + Yale Bright Star + Gliese), David Nash / astronexus",
                "url": HYG_REPO, "retrieved": hyg_date, "fallback": None,
                "licence": "CC BY-SA 4.0",
                "credit": "Star data: HYG Database v4.1 by David Nash (astronexus.com), CC BY-SA 4.0.",
                "selection": "V mag <= %.1f, or distance <= %.0f pc, or in the famous-star list; plus the Sun at the origin"
                             % (curated.STAR_MAG_LIMIT, curated.STAR_NEAR_PC)},
            "galaxies.json": {
                "records": len(galaxies), "bytes": sizes["galaxies.json"], "frame": frame_mpc,
                "source": "OpenNGC (positions, types, magnitudes, redshifts) + hand-authored curated list",
                "url": ONGC_REPO, "retrieved": ongc_date,
                "secondary_source": {"name": "NASA/IPAC Extragalactic Database (NED) ObjectLookup",
                                     "url": NED_LOOKUP, "retrieved": today, "use": ned_note},
                "licence": "OpenNGC: CC BY-SA 4.0; NED: acknowledgement requested",
                "credit": "Galaxy data: OpenNGC by Mattia Verga, CC BY-SA 4.0. " + ned_ack,
                "selection": "OpenNGC type G with B mag <= %.1f, all Messier galaxies, plus curated extras"
                             % curated.GALAXY_BMAG_LIMIT,
                "distance_methods": {
                    "curated": "hand-authored approximate literature distance (tools/pipeline/curated.py)",
                    "hand": "hand-authored approximate position and distance (not in OpenNGC)",
                    "virgo_member": "assigned 16.5 Mpc (within 8 deg of M87, v < 2700 km/s)",
                    "fornax_member": "assigned 19.5 Mpc (within 4 deg of NGC 1399, v < 2500 km/s)",
                    "hubble_flow": "Local-Group-frame velocity / H0=%g (flat LCDM, Om=%g); +-25%% typical" % (H0, OMEGA_M),
                    "redshift": "comoving distance from redshift, same cosmology"},
                "distance_method_counts": gstats,
                "fallback": "Partial: no reachable catalogue supplied redshift-independent distances "
                            "(CDS VizieR/SIMBAD unreachable, NED TAP has none), so distances are "
                            "hand-authored approximate for %d galaxies and redshift-derived for the rest."
                            % (gstats.get("curated", 0) + gstats.get("hand", 0))},
            "clusters.json": {
                "records": len(clusters), "bytes": sizes["clusters.json"], "frame": frame_mpc,
                "source": "hand-authored approximate (names, kinds, distances); positions/redshifts "
                          "refined by the NED name resolver where it matched",
                "url": NED_LOOKUP, "retrieved": today,
                "licence": "NED: acknowledgement requested", "credit": ned_ack,
                "counts": {"pos_from_NED": sum(1 for c in clusters if c["pos_src"] == "NED"),
                           "pos_hand": sum(1 for c in clusters if c["pos_src"] == "hand"),
                           "by_kind": {k: sum(1 for c in clusters if c["kind"] == k)
                                       for k in sorted({c["kind"] for c in clusters})}},
                "fallback": "hand-authored approximate list; superclusters, voids and groups are "
                            "representative centre points, not catalogue measurements"},
            "sun_path.json": {
                "records": len(sun["fine"]["points"]) + len(sun["coarse"]["points"]),
                "bytes": sizes["sun_path.json"], "frame": frame_pc,
                "source": "Computed: circular galactocentric orbit, R0=8200 pc, v=230 km/s, heading l=90 b=0",
                "url": None, "retrieved": today, "licence": "n/a (computed)", "credit": None,
                "fallback": None},
        },
        "unreachable_sources": [
            "simbad.cds.unistra.fr (SIMBAD TAP: 'Page unavailable' 404 via proxy)",
            "tapvizier.cds.unistra.fr (VizieR TAP: connection reset)",
            "ned.ipac.caltech.edu/tap (reachable, but name queries exceed the 60 s sync limit; "
            "ObjectLookup used instead)"],
        "reachable_but_unused": ["gea.esac.esa.int (Gaia DR3 TAP) - reachable; not used because Gaia "
                                 "lacks the brightest stars and proper names. If used later credit 'ESA/Gaia/DPAC'.",
                                 "skyserver.sdss.org (SDSS SkyServer) - reachable; not used"],
    }
    sizes["manifest.json"] = os.path.getsize(os.path.join(DATA, "manifest.json")) \
        if write_json("manifest.json", manifest) else 0

    # reload everything as JSON to prove the outputs are valid
    total = 0
    print("\nSUMMARY (all sanity checks passed)")
    for fn in ("exoplanets.json", "host_systems.json", "stars.json", "galaxies.json",
               "clusters.json", "sun_path.json", "manifest.json"):
        p = os.path.join(DATA, fn)
        with open(p, encoding="utf-8") as f:
            obj = json.load(f)
        n = len(obj) if isinstance(obj, list) else (
            len(obj["fine"]["points"]) + len(obj["coarse"]["points"]) if "fine" in obj else len(obj["outputs"]))
        total += os.path.getsize(p)
        print("  %-18s %6d records %9.1f kB" % (fn, n, os.path.getsize(p) / 1024.0))
    print("  total %.2f MB" % (total / 1048576.0))
    assert total < 8 * 1048576, "data/ exceeds 8 MB budget"
    print("  galaxy distance methods:", gstats)
    print("  NED-refined objects:", ned.used)
    m31 = find(galaxies, "M31")
    print("  Proxima Cen b %.3f pc | Sirius %.2f pc | M31 %.3f Mpc | Virgo %.1f Mpc | Coma %.0f Mpc" % (
        find(planets, "Proxima Cen b")["dist_pc"], find(stars, "Sirius")["dist_pc"], m31["dist_mpc"],
        find(clusters, "Virgo Cluster")["dist_mpc"], find(clusters, "Coma Cluster (Abell 1656)")["dist_mpc"]))


if __name__ == "__main__":
    main()
