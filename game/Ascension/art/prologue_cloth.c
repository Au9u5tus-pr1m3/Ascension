// Cloth for the film's people: small steps of position based dynamics, a moving body underneath, folds that do not pass through each other.
// gcc -O3 -march=native -shared -fPIC -o cloth.so prologue_cloth.c -lm      (prologue_people.py does this by itself)
#include <math.h>
#include <stdlib.h>
#include <string.h>
typedef struct { float x, y, z; } V;
static inline V add(V a, V b) { V r = { a.x + b.x, a.y + b.y, a.z + b.z }; return r; }
static inline V sub(V a, V b) { V r = { a.x - b.x, a.y - b.y, a.z - b.z }; return r; }
static inline V mul(V a, float k) { V r = { a.x * k, a.y * k, a.z * k }; return r; }
static inline float dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
static inline V cross(V a, V b) { V r = { a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x }; return r; }
static inline float len(V a) { return sqrtf(dot(a, a)); }
static inline V unit(V a) { float l = len(a); return l > 1e-12f ? mul(a, 1 / l) : a; }

// ---- nearest triangle of the body, through a grid of cells ----
typedef struct { float lo[3], cell; int n[3]; int *st, *it; } Grid;
static int ci(float x, float lo, float cell, int n) { int c = (int)floorf((x - lo) / cell); return c < 0 ? 0 : c >= n ? n - 1 : c; }
static void grid_make(Grid *g, const V *v, const int *t, int nt, float cell) {
	const float *vv = (const float *)v; float hi[3]; g->cell = cell; for (int k = 0; k < 3; k++) { g->lo[k] = 1e9f; hi[k] = -1e9f; }
	for (int i = 0; i < nt * 3; i++) for (int k = 0; k < 3; k++) { float x = vv[t[i] * 3 + k]; if (x < g->lo[k]) g->lo[k] = x; if (x > hi[k]) hi[k] = x; }
	for (int k = 0; k < 3; k++) g->n[k] = (int)((hi[k] - g->lo[k]) / cell) + 1;
	long N = (long)g->n[0] * g->n[1] * g->n[2]; g->st = calloc(N + 2, 4); int *pos = malloc(4 * (N + 1)); g->it = 0;
	for (int pass = 0; pass < 2; pass++) {
		if (pass) { for (long i = 0; i < N; i++) g->st[i + 1] += g->st[i]; for (long i = 0; i < N; i++) pos[i] = g->st[i]; g->it = malloc(4L * (g->st[N] + 1)); }
		for (int i = 0; i < nt; i++) { int a[3], b[3]; for (int k = 0; k < 3; k++) { float m = 1e9f, M = -1e9f; for (int j = 0; j < 3; j++) { float x = vv[t[3 * i + j] * 3 + k]; if (x < m) m = x; if (x > M) M = x; } a[k] = ci(m, g->lo[k], cell, g->n[k]); b[k] = ci(M, g->lo[k], cell, g->n[k]); }
			for (int z = a[2]; z <= b[2]; z++) for (int y = a[1]; y <= b[1]; y++) for (int x = a[0]; x <= b[0]; x++) { long c = ((long)z * g->n[1] + y) * g->n[0] + x; if (!pass) g->st[c + 1]++; else g->it[pos[c]++] = i; } }
	}
	free(pos);
}
static void grid_free(Grid *g) { free(g->st); free(g->it); }
static float closest(V p, V a, V b, V c, float *u, float *v) {
	V ab = sub(b, a), ac = sub(c, a), ap = sub(p, a); float d1 = dot(ab, ap), d2 = dot(ac, ap); if (d1 <= 0 && d2 <= 0) { *u = 0; *v = 0; goto e; }
	{ V bp = sub(p, b); float d3 = dot(ab, bp), d4 = dot(ac, bp); if (d3 >= 0 && d4 <= d3) { *u = 1; *v = 0; goto e; } float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) { *u = d1 / (d1 - d3); *v = 0; goto e; }
	  V cp = sub(p, c); float d5 = dot(ab, cp), d6 = dot(ac, cp); if (d6 >= 0 && d5 <= d6) { *u = 0; *v = 1; goto e; } float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) { *u = 0; *v = d2 / (d2 - d6); goto e; }
	  float va = d3 * d6 - d5 * d4; if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) { float w = (d4 - d3) / ((d4 - d3) + (d5 - d6)); *u = 1 - w; *v = w; goto e; } float q = 1 / (va + vb + vc); *u = vb * q; *v = vc * q; }
e:; V r = sub(add(a, add(mul(ab, *u), mul(ac, *v))), p); return dot(r, r);
}
static int near_tri(const Grid *g, const V *v, const int *t, V p, float reach, float *bu, float *bv) {
	int c0[3] = { ci(p.x, g->lo[0], g->cell, g->n[0]), ci(p.y, g->lo[1], g->cell, g->n[1]), ci(p.z, g->lo[2], g->cell, g->n[2]) }, bt = -1, R = (int)ceilf(reach / g->cell); float best = reach * reach;
	for (int r = 0; r <= R; r++) {
		if (bt >= 0) { float m = (r - 1) * g->cell; if (m > 0 && m * m > best) break; }
		for (int z = c0[2] - r; z <= c0[2] + r; z++) { if (z < 0 || z >= g->n[2]) continue; for (int y = c0[1] - r; y <= c0[1] + r; y++) { if (y < 0 || y >= g->n[1]) continue; int edge = z == c0[2] - r || z == c0[2] + r || y == c0[1] - r || y == c0[1] + r;
			for (int x = c0[0] - r; x <= c0[0] + r; x += (edge || r == 0) ? 1 : 2 * r) { if (x < 0 || x >= g->n[0]) continue; long c = ((long)z * g->n[1] + y) * g->n[0] + x;
				for (int j = g->st[c]; j < g->st[c + 1]; j++) { int T = g->it[j]; float u, w, d = closest(p, v[t[3 * T]], v[t[3 * T + 1]], v[t[3 * T + 2]], &u, &w); if (d < best) { best = d; bt = T; *bu = u; *bv = w; } } } } }
	}
	return bt;
}

// x: n points, moved in place. im: 1/mass each, 0 for a point that is carried by the body (see pin).
// c2, L, a: nc springs with their length and softness. B: nf positions of the nb body points; tb: its nt triangles; bthick: how far the cloth keeps from each of them.
// seconds between body positions: dt, cut into sub steps. self: how close two folds may come. out: every position in time (nf*n) or null.
void cloth(int n, float *xx, const float *im, const float *restx, int nc, const int *c2, const float *L, const float *a, int nb, int nf, const float *BB, int nt, const int *tb, const float *bthick,
		   float dt, int substeps, float friction, float self, float damp, float gravity, const float *wind, const int *pin, float *out) {
	V *x = (V *)xx, *v = calloc(n, sizeof(V)), *p = malloc(n * sizeof(V)), *b0 = malloc(nb * sizeof(V)), *nn = malloc(nt * sizeof(V)); const V *B = (const V *)BB, *rest = (const V *)restx;
	int *hit = malloc(4 * n); float *hu = malloc(4 * n), *hv = malloc(4 * n); int *pt = malloc(4 * n); float *pu = malloc(4 * n), *pv = malloc(4 * n), *po = malloc(12 * n);
	float h = dt / substeps; long pcap = 1 << 16, np = 0; int *pair = malloc(8 * pcap); float cell = self * 2.2f; Grid g;
	grid_make(&g, B, tb, nt, 0.02f); // points carried by the body remember their place on it
	for (int i = 0; i < n; i++) { pt[i] = -1; if (pin && pin[i]) { pt[i] = near_tri(&g, B, tb, x[i], 0.5f, &pu[i], &pv[i]); if (pt[i] >= 0) { const int *q = tb + 3 * pt[i]; V e1 = sub(B[q[1]], B[q[0]]), e2 = sub(B[q[2]], B[q[0]]), N = unit(cross(e1, e2)), T = unit(e1), S = cross(N, T); V o = sub(x[i], add(B[q[0]], add(mul(e1, pu[i]), mul(e2, pv[i])))); po[3 * i] = dot(o, N); po[3 * i + 1] = dot(o, T); po[3 * i + 2] = dot(o, S); } } }
	grid_free(&g);
	for (int f = 0; f < nf; f++) {
		const V *q0 = B + (long)(f ? f - 1 : 0) * nb, *q1 = B + (long)f * nb;
		for (int s = 0; s < substeps; s++) {
			float k1 = (s + 1.f) / substeps;
			if (s % ((substeps + 3) / 4) == 0) { // look again for the part of the body under each point
				for (int i = 0; i < nb; i++) b0[i] = add(mul(q0[i], 1 - k1), mul(q1[i], k1)); grid_make(&g, b0, tb, nt, 0.02f);
				#pragma omp parallel for schedule(dynamic, 256)
				for (int i = 0; i < n; i++) hit[i] = pt[i] >= 0 ? -1 : near_tri(&g, b0, tb, x[i], 0.05f, &hu[i], &hv[i]);
				grid_free(&g);
				if (self > 0) { // pairs of folds that are near each other now
					np = 0; int H = 1; while (H < 2 * n) H <<= 1; int *head = malloc(4 * H), *next = malloc(4 * n); memset(head, -1, 4 * H);
					#define KEY(X, Y, Z) (((unsigned)((X) * 73856093) ^ (unsigned)((Y) * 19349663) ^ (unsigned)((Z) * 83492791)) & (H - 1))
					for (int i = 0; i < n; i++) { int k = KEY((int)floorf(x[i].x / cell), (int)floorf(x[i].y / cell), (int)floorf(x[i].z / cell)); next[i] = head[k]; head[k] = i; }
					for (int i = 0; i < n; i++) { int X = (int)floorf(x[i].x / cell), Y = (int)floorf(x[i].y / cell), Z = (int)floorf(x[i].z / cell);
						for (int dz = -1; dz <= 1; dz++) for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) for (int j = head[KEY(X + dx, Y + dy, Z + dz)]; j >= 0; j = next[j]) { if (j <= i) continue; V d = sub(x[i], x[j]); if (dot(d, d) > cell * cell) continue; V r = sub(rest[i], rest[j]); if (dot(r, r) < self * self * 2.6f) continue; if (np == pcap) { pcap *= 2; pair = realloc(pair, 8 * pcap); } pair[2 * np] = i; pair[2 * np + 1] = j; np++; } }
					free(head); free(next);
				}
			}
			for (int i = 0; i < n; i++) { p[i] = x[i]; if (im[i] > 0) { V w = wind ? *(const V *)(wind + 3 * f) : (V){ 0, 0, 0 }; v[i] = add(v[i], mul(add((V){ 0, -gravity, 0 }, w), h)); x[i] = add(x[i], mul(v[i], h)); } }
			for (int i = 0; i < n; i++) if (pt[i] >= 0) { const int *q = tb + 3 * pt[i]; V A[3]; for (int k = 0; k < 3; k++) A[k] = add(mul(q0[q[k]], 1 - k1), mul(q1[q[k]], k1)); V e1 = sub(A[1], A[0]), e2 = sub(A[2], A[0]), N = unit(cross(e1, e2)), T = unit(e1), S = cross(N, T); x[i] = add(add(A[0], add(mul(e1, pu[i]), mul(e2, pv[i]))), add(mul(N, po[3 * i]), add(mul(T, po[3 * i + 1]), mul(S, po[3 * i + 2])))); }
			float ih2 = 1 / (h * h);
			for (int k = 0; k < nc; k++) { int i = c2[2 * k], j = c2[2 * k + 1]; float w = im[i] + im[j]; if (w <= 0) continue; V d = sub(x[i], x[j]); float l = len(d); if (l < 1e-9f) continue; float s_ = (l - L[k]) / (w + a[k] * ih2) / l; x[i] = sub(x[i], mul(d, s_ * im[i])); x[j] = add(x[j], mul(d, s_ * im[j])); }
			for (long k = 0; k < np; k++) { int i = pair[2 * k], j = pair[2 * k + 1]; V d = sub(x[i], x[j]); float l2 = dot(d, d); if (l2 >= self * self || l2 < 1e-14f) continue; float w = im[i] + im[j]; if (w <= 0) continue; float l = sqrtf(l2), m = (self - l) / l / w * 0.8f; x[i] = add(x[i], mul(d, m * im[i])); x[j] = sub(x[j], mul(d, m * im[j]));
				V vi = sub(x[i], p[i]), vj = sub(x[j], p[j]), dv = mul(sub(vi, vj), 0.25f); if (im[i] > 0) x[i] = sub(x[i], dv); if (im[j] > 0) x[j] = add(x[j], dv); }
			for (int i = 0; i < n; i++) if (hit[i] >= 0 && im[i] > 0) { const int *q = tb + 3 * hit[i]; V A[3], A0[3]; float k0 = (float)s / substeps; for (int k = 0; k < 3; k++) { A[k] = add(mul(q0[q[k]], 1 - k1), mul(q1[q[k]], k1)); A0[k] = add(mul(q0[q[k]], 1 - k0), mul(q1[q[k]], k0)); }
				V e1 = sub(A[1], A[0]), e2 = sub(A[2], A[0]), N = unit(cross(e1, e2)), c = add(A[0], add(mul(e1, hu[i]), mul(e2, hv[i]))); float th = bthick[hit[i]], d = dot(sub(x[i], c), N); if (d >= th) continue; x[i] = add(x[i], mul(N, th - d));
				V c0 = add(A0[0], add(mul(sub(A0[1], A0[0]), hu[i]), mul(sub(A0[2], A0[0]), hv[i]))), m = sub(sub(x[i], p[i]), sub(c, c0)); m = sub(m, mul(N, dot(m, N))); float ml = len(m), lim = friction * (th - d) * 3.f; x[i] = sub(x[i], ml <= lim || ml < 1e-9f ? m : mul(m, lim / ml)); }
			for (int i = 0; i < n; i++) { v[i] = mul(sub(x[i], p[i]), (1 - damp * h) / h); float l = len(v[i]); if (l > 6) v[i] = mul(v[i], 6 / l); }
		}
		if (out) memcpy(out + (long)f * n * 3, x, n * sizeof(V));
	}
	free(v); free(p); free(b0); free(nn); free(hit); free(hu); free(hv); free(pt); free(pu); free(pv); free(po); free(pair);
}

// How far a ray goes before it meets a triangle, or its full length. o, d: starts and directions (unit). Used to find what clothes cover and how dark a fold is.
void rays(int n, const float *oo, const float *dd, float far, const float *vv, int nt, const int *t, float cell, float *out) {
	const V *v = (const V *)vv, *o = (const V *)oo, *d = (const V *)dd; Grid g; grid_make(&g, v, t, nt, cell);
	#pragma omp parallel for schedule(dynamic, 512)
	for (int i = 0; i < n; i++) {
		float best = far; int lx = -1, ly = -1, lz = -1;
		for (float s = 0; s < best + cell; s += cell * 0.45f) {
			V p = add(o[i], mul(d[i], s)); int x = (int)floorf((p.x - g.lo[0]) / cell), y = (int)floorf((p.y - g.lo[1]) / cell), z = (int)floorf((p.z - g.lo[2]) / cell);
			if (x == lx && y == ly && z == lz) continue; lx = x; ly = y; lz = z; if (x < 0 || y < 0 || z < 0 || x >= g.n[0] || y >= g.n[1] || z >= g.n[2]) continue; long c = ((long)z * g.n[1] + y) * g.n[0] + x;
			for (int j = g.st[c]; j < g.st[c + 1]; j++) { int T = g.it[j]; V a = v[t[3 * T]], e1 = sub(v[t[3 * T + 1]], a), e2 = sub(v[t[3 * T + 2]], a), h = cross(d[i], e2); float q = dot(e1, h); if (fabsf(q) < 1e-14f) continue; float f = 1 / q; V k = sub(o[i], a); float u = f * dot(k, h); if (u < 0 || u > 1) continue; V r = cross(k, e1); float w = f * dot(d[i], r); if (w < 0 || u + w > 1) continue; float l = f * dot(e2, r); if (l > 1e-5f && l < best) best = l; }
		}
		out[i] = best;
	}
	grid_free(&g);
}
// Closest triangle for each point: index, place on it and distance.
void closest_all(int n, const float *pp, const float *vv, int nt, const int *t, float cell, float reach, int *ot, float *ouv, float *od) {
	const V *p = (const V *)pp, *v = (const V *)vv; Grid g; grid_make(&g, v, t, nt, cell);
	#pragma omp parallel for schedule(dynamic, 256)
	for (int i = 0; i < n; i++) { float a = 0, b = 0; int T = near_tri(&g, v, t, p[i], reach, &a, &b); ot[i] = T; ouv[2 * i] = a; ouv[2 * i + 1] = b; if (T < 0) { od[i] = reach; continue; } V A = v[t[3 * T]]; V q = add(A, add(mul(sub(v[t[3 * T + 1]], A), a), mul(sub(v[t[3 * T + 2]], A), b))); od[i] = len(sub(p[i], q)); }
	grid_free(&g);
}
