/* Exact questions to the triangles of a stop, answered fast: rays, nearest point, distance from a bar, and distance fields.
   Built and called by crawl_geo.py. Everything in metres, float32. */
#include <math.h>
#include <stdint.h>
#include <stdlib.h>
#include <string.h>
#define MIN(a, b) ((a) < (b) ? (a) : (b))
#define MAX(a, b) ((a) > (b) ? (a) : (b))
typedef struct { float x, y, z; } V;
static inline V v3(const float *p) { V v = {p[0], p[1], p[2]}; return v; }
static inline V sub(V a, V b) { V v = {a.x - b.x, a.y - b.y, a.z - b.z}; return v; }
static inline V add(V a, V b) { V v = {a.x + b.x, a.y + b.y, a.z + b.z}; return v; }
static inline V mul(V a, float k) { V v = {a.x * k, a.y * k, a.z * k}; return v; }
static inline float dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
static inline V cross(V a, V b) { V v = {a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x}; return v; }
static inline float clamp01(float t) { return t < 0 ? 0 : t > 1 ? 1 : t; }

typedef struct { float lo[3], hi[3]; int32_t a, n; } Node;          /* n = 0: children at a and a + 1. Else triangles a .. a + n - 1 */
typedef struct { int32_t nt, nn; float *tri; int32_t *id; Node *nd; } Bvh;

static void grow(float *lo, float *hi, const float *p) { for (int k = 0; k < 3; k++) { if (p[k] < lo[k]) lo[k] = p[k]; if (p[k] > hi[k]) hi[k] = p[k]; } }
static float area(const float *lo, const float *hi) { float a = hi[0] - lo[0], b = hi[1] - lo[1], c = hi[2] - lo[2]; return a < 0 ? 0 : a * b + b * c + c * a; }
Bvh *bvh_new(const float *tri, int32_t nt) {
  Bvh *B = calloc(1, sizeof(Bvh)); B->nt = nt; B->nd = malloc(sizeof(Node) * (2 * (size_t)nt + 2)); int32_t *id = malloc(4 * (size_t)nt); float *bb = malloc(sizeof(float) * 9 * (size_t)nt);
  for (int32_t i = 0; i < nt; i++) { id[i] = i; float *b = bb + 9 * (size_t)i; for (int k = 0; k < 3; k++) { const float *t = tri + 9 * (size_t)i; b[k] = MIN(t[k], MIN(t[3 + k], t[6 + k])); b[3 + k] = MAX(t[k], MAX(t[3 + k], t[6 + k])); b[6 + k] = .5f * (b[k] + b[3 + k]); } }
  int32_t *st = malloc(4 * 4096), sp = 0; B->nn = 1; B->nd[0].a = 0; B->nd[0].n = nt; st[sp++] = 0;
  while (sp) {
    Node *N = B->nd + st[--sp]; int32_t a = N->a, n = N->n; float clo[3] = {1e30f, 1e30f, 1e30f}, chi[3] = {-1e30f, -1e30f, -1e30f}; for (int k = 0; k < 3; k++) N->lo[k] = 1e30f, N->hi[k] = -1e30f;
    for (int32_t i = a; i < a + n; i++) { float *b = bb + 9 * (size_t)id[i]; grow(N->lo, N->hi, b); grow(N->lo, N->hi, b + 3); grow(clo, chi, b + 6); }
    if (n <= 4) continue;
    int ax = 0; for (int k = 1; k < 3; k++) if (chi[k] - clo[k] > chi[ax] - clo[ax]) ax = k; float w = chi[ax] - clo[ax]; int32_t m = a;
    if (w > 1e-7f) {
      enum { K = 16 }; int c[K] = {0}; float lo[K][3], hi[K][3]; for (int q = 0; q < K; q++) for (int k = 0; k < 3; k++) lo[q][k] = 1e30f, hi[q][k] = -1e30f;
      for (int32_t i = a; i < a + n; i++) { float *b = bb + 9 * (size_t)id[i]; int q = MIN(K - 1, (int)((b[6 + ax] - clo[ax]) / w * K)); c[q]++; grow(lo[q], hi[q], b); grow(lo[q], hi[q], b + 3); }
      float best = 1e30f; int cut = 0; float L[K]; float l[3] = {1e30f, 1e30f, 1e30f}, h[3] = {-1e30f, -1e30f, -1e30f}; int s = 0;
      for (int q = 0; q < K - 1; q++) { s += c[q]; if (c[q]) grow(l, h, lo[q]), grow(l, h, hi[q]); L[q] = s * area(l, h); }
      for (int k = 0; k < 3; k++) { l[k] = 1e30f; h[k] = -1e30f; }
      s = 0;
      for (int q = K - 1; q > 0; q--) { s += c[q]; if (c[q]) grow(l, h, lo[q]), grow(l, h, hi[q]); float e = L[q - 1] + s * area(l, h); if (s && s < n && e < best) best = e, cut = q; }
      if (cut) { int32_t i = a, j = a + n - 1; while (i <= j) { int q = MIN(K - 1, (int)((bb[9 * (size_t)id[i] + 6 + ax] - clo[ax]) / w * K)); if (q < cut) i++; else { int32_t t = id[i]; id[i] = id[j]; id[j--] = t; } } m = i; }
    }
    if (m <= a || m >= a + n) m = a + n / 2;
    int32_t c = B->nn; B->nn += 2; N->a = c; N->n = 0; B->nd[c].a = a; B->nd[c].n = m - a; B->nd[c + 1].a = m; B->nd[c + 1].n = a + n - m; st[sp++] = c; st[sp++] = c + 1;
  }
  B->tri = malloc(sizeof(float) * 9 * (size_t)nt); for (int32_t i = 0; i < nt; i++) memcpy(B->tri + 9 * (size_t)i, tri + 9 * (size_t)id[i], 36); B->id = id; free(bb); free(st); return B;
}
void bvh_free(Bvh *B) { free(B->tri); free(B->id); free(B->nd); free(B); }

/* ---- rays: distance and triangle, both faces */
static float ray1(const Bvh *B, V o, V d, float far, int32_t *hit) {
  float inv[3] = {1 / (fabsf(d.x) < 1e-12f ? 1e-12f : d.x), 1 / (fabsf(d.y) < 1e-12f ? 1e-12f : d.y), 1 / (fabsf(d.z) < 1e-12f ? 1e-12f : d.z)}, O[3] = {o.x, o.y, o.z}; int32_t st[96], sp = 0; *hit = -1; if (!B->nt) return far; st[sp++] = 0;
  while (sp) {
    const Node *N = B->nd + st[--sp]; float a = 0, b = far; for (int k = 0; k < 3; k++) { float p = (N->lo[k] - O[k]) * inv[k], q = (N->hi[k] - O[k]) * inv[k]; if (p > q) { float t = p; p = q; q = t; } if (p > a) a = p; if (q < b) b = q; } if (a > b * 1.0000005f + 1e-6f) continue;
    if (!N->n) { st[sp++] = N->a; st[sp++] = N->a + 1; continue; }
    for (int32_t i = N->a; i < N->a + N->n; i++) {
      const float *t = B->tri + 9 * (size_t)i; V p0 = v3(t), e1 = sub(v3(t + 3), p0), e2 = sub(v3(t + 6), p0), p = cross(d, e2); float det = dot(e1, p); if (fabsf(det) < 1e-14f) continue; float f = 1 / det; V s = sub(o, p0); float u = f * dot(s, p); if (u < -1e-6f || u > 1.000001f) continue; V q = cross(s, e1); float v = f * dot(d, q); if (v < -1e-6f || u + v > 1.000001f) continue; float z = f * dot(e2, q); if (z > 1e-6f && z < far) far = z, *hit = B->id[i];
    }
  }
  return far;
}
void bvh_rays(const Bvh *B, int64_t n, const float *o, const float *d, const float *far, float *t, int32_t *hit) {
#pragma omp parallel for schedule(dynamic, 256)
  for (int64_t i = 0; i < n; i++) t[i] = ray1(B, v3(o + 3 * i), v3(d + 3 * i), far[i], hit + i);
}

/* ---- nearest point on a triangle (Ericson) */
static V near_tri(V p, const float *t) {
  V a = v3(t), b = v3(t + 3), c = v3(t + 6), ab = sub(b, a), ac = sub(c, a), ap = sub(p, a); float d1 = dot(ab, ap), d2 = dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a;
  V bp = sub(p, b); float d3 = dot(ab, bp), d4 = dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b; float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return add(a, mul(ab, d1 / (d1 - d3)));
  V cp = sub(p, c); float d5 = dot(ab, cp), d6 = dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c; float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return add(a, mul(ac, d2 / (d2 - d6)));
  float va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return add(b, mul(sub(c, b), (d4 - d3) / ((d4 - d3) + (d5 - d6)))); float k = 1 / (va + vb + vc); return add(a, add(mul(ab, vb * k), mul(ac, vc * k)));
}
static float box2(const Node *N, V p) { float s = 0, q[3] = {p.x, p.y, p.z}; for (int k = 0; k < 3; k++) { float d = q[k] < N->lo[k] ? N->lo[k] - q[k] : q[k] > N->hi[k] ? q[k] - N->hi[k] : 0; s += d * d; } return s; }
void bvh_near(const Bvh *B, int64_t n, const float *P, const float *most, float *D, float *Q, int32_t *T) {
#pragma omp parallel for schedule(dynamic, 256)
  for (int64_t i = 0; i < n; i++) {
    V p = v3(P + 3 * i), q = p; float b = most[i] * most[i]; int32_t id = -1, st[128], sp = 0; if (B->nt) st[sp++] = 0;
    while (sp) {
      const Node *N = B->nd + st[--sp]; if (box2(N, p) >= b) continue;
      if (!N->n) { float e = box2(B->nd + N->a, p), f = box2(B->nd + N->a + 1, p); if (e < f) { if (f < b) st[sp++] = N->a + 1; if (e < b) st[sp++] = N->a; } else { if (e < b) st[sp++] = N->a; if (f < b) st[sp++] = N->a + 1; } continue; }
      for (int32_t k = N->a; k < N->a + N->n; k++) { V r = near_tri(p, B->tri + 9 * (size_t)k), d = sub(p, r); float e = dot(d, d); if (e < b) b = e, q = r, id = B->id[k]; }
    }
    D[i] = sqrtf(b); if (Q) Q[3 * i] = q.x, Q[3 * i + 1] = q.y, Q[3 * i + 2] = q.z; if (T) T[i] = id;
  }
}

/* ---- distance from a bar (a to b) to the nearest triangle, no more than `most` */
static float segseg2(V p1, V q1, V p2, V q2) {
  V d1 = sub(q1, p1), d2 = sub(q2, p2), r = sub(p1, p2); float a = dot(d1, d1), e = dot(d2, d2), f = dot(d2, r), s, t; if (a < 1e-12f && e < 1e-12f) return dot(r, r);
  if (a < 1e-12f) s = 0, t = clamp01(f / e); else { float c = dot(d1, r); if (e < 1e-12f) t = 0, s = clamp01(-c / a); else { float b = dot(d1, d2), den = a * e - b * b; s = den > 1e-12f ? clamp01((b * f - c * e) / den) : 0; t = (b * s + f) / e; if (t < 0) t = 0, s = clamp01(-c / a); else if (t > 1) t = 1, s = clamp01((b - c) / a); } }
  V d = sub(add(p1, mul(d1, s)), add(p2, mul(d2, t))); return dot(d, d);
}
static float segtri2(V a, V b, const float *t) {
  V p0 = v3(t), p1 = v3(t + 3), p2 = v3(t + 6), e1 = sub(p1, p0), e2 = sub(p2, p0), n = cross(e1, e2), ab = sub(b, a); float da = dot(sub(a, p0), n), db = dot(sub(b, p0), n);
  if (da * db < 0) { V x = add(a, mul(ab, da / (da - db))); V c0 = cross(e1, sub(x, p0)), c1 = cross(sub(p2, p1), sub(x, p1)), c2 = cross(sub(p0, p2), sub(x, p2)); if (dot(c0, n) >= 0 && dot(c1, n) >= 0 && dot(c2, n) >= 0) return 0; }
  float m = segseg2(a, b, p0, p1); m = MIN(m, segseg2(a, b, p1, p2)); m = MIN(m, segseg2(a, b, p2, p0)); V q = sub(a, near_tri(a, t)); m = MIN(m, dot(q, q)); q = sub(b, near_tri(b, t)); return MIN(m, dot(q, q));
}
float bvh_bar1(const Bvh *B, V a, V b, float most, int32_t *who) {
  float m = most * most; int32_t st[128], sp = 0; if (who) *who = -1; if (B->nt) st[sp++] = 0; float lo[3] = {MIN(a.x, b.x), MIN(a.y, b.y), MIN(a.z, b.z)}, hi[3] = {MAX(a.x, b.x), MAX(a.y, b.y), MAX(a.z, b.z)};
  while (sp) {
    const Node *N = B->nd + st[--sp]; float s = 0; for (int k = 0; k < 3; k++) { float d = lo[k] > N->hi[k] ? lo[k] - N->hi[k] : N->lo[k] > hi[k] ? N->lo[k] - hi[k] : 0; s += d * d; } if (s >= m) continue;
    if (!N->n) { st[sp++] = N->a; st[sp++] = N->a + 1; continue; }
    for (int32_t k = N->a; k < N->a + N->n; k++) { float e = segtri2(a, b, B->tri + 9 * (size_t)k); if (e < m) { m = e; if (who) *who = B->id[k]; if (m <= 0) return 0; } }
  }
  return sqrtf(m);
}
void bvh_bars(const Bvh *B, int64_t n, const float *a, const float *b, const float *most, float *D, int32_t *T) {
#pragma omp parallel for schedule(dynamic, 256)
  for (int64_t i = 0; i < n; i++) D[i] = bvh_bar1(B, v3(a + 3 * i), v3(b + 3 * i), most[i], T ? T + i : 0);
}

/* ---- mark the cells of a grid that triangles run through; cell size h, origin o, x fastest */
void mark(const float *tri, int64_t nt, const float *M /* 3x4 or null */, const float *o, float h, const int32_t *n, uint8_t *g, uint8_t val) {
  for (int64_t i = 0; i < nt; i++) {
    V p[3]; for (int k = 0; k < 3; k++) { p[k] = v3(tri + 9 * i + 3 * k); if (M) { V q = p[k]; p[k].x = M[0] * q.x + M[1] * q.y + M[2] * q.z + M[3]; p[k].y = M[4] * q.x + M[5] * q.y + M[6] * q.z + M[7]; p[k].z = M[8] * q.x + M[9] * q.y + M[10] * q.z + M[11]; } }
    V e = sub(p[1], p[0]), f = sub(p[2], p[0]), gg = sub(p[2], p[1]); float L = sqrtf(MAX(dot(e, e), MAX(dot(f, f), dot(gg, gg)))); int m = (int)(L / (h * .6f)) + 1; if (m > 2000) m = 2000;
    for (int a = 0; a <= m; a++) for (int b = 0; b <= m - a; b++) { V q = add(p[0], add(mul(e, (float)a / m), mul(f, (float)b / m))); int x = (int)floorf((q.x - o[0]) / h), y = (int)floorf((q.y - o[1]) / h), z = (int)floorf((q.z - o[2]) / h); if (x >= 0 && y >= 0 && z >= 0 && x < n[0] && y < n[1] && z < n[2]) g[x + (size_t)n[0] * (y + (size_t)n[1] * z)] = val; }
  }
}
/* ---- squared distance (in cells) to the nearest marked cell: Felzenszwalb and Huttenlocher, one axis at a time */
static void dt1(const float *f, int n, float *d, int *v, float *z) {
  int k = 0; v[0] = 0; z[0] = -1e20f; z[1] = 1e20f; for (int q = 1; q < n; q++) { float s; for (;;) { int p = v[k]; s = ((f[q] + (float)q * q) - (f[p] + (float)p * p)) / (2 * q - 2 * p); if (s <= z[k] && k > 0) k--; else break; } if (s <= z[k]) { v[k] = q; z[k] = -1e20f; z[k + 1] = 1e20f; continue; } k++; v[k] = q; z[k] = s; z[k + 1] = 1e20f; }
  k = 0; for (int q = 0; q < n; q++) { while (z[k + 1] < q) k++; d[q] = (float)(q - v[k]) * (q - v[k]) + f[v[k]]; }
}
void field(const uint8_t *g, uint8_t val, const int32_t *n, float h, float *D) {
  size_t X = n[0], Y = n[1], Z = n[2]; for (size_t i = 0; i < X * Y * Z; i++) D[i] = g[i] == val ? 0 : 1e12f; int m = MAX(n[0], MAX(n[1], n[2]));
#pragma omp parallel
  {
    float *f = malloc(4 * m), *d = malloc(4 * m), *z = malloc(4 * (m + 2)); int *v = malloc(4 * m);
#pragma omp for
    for (size_t k = 0; k < Z; k++) for (size_t j = 0; j < Y; j++) { float *r = D + X * (j + Y * k); memcpy(f, r, 4 * X); dt1(f, X, r, v, z); }
#pragma omp for
    for (size_t k = 0; k < Z; k++) for (size_t i = 0; i < X; i++) { for (size_t j = 0; j < Y; j++) f[j] = D[i + X * (j + Y * k)]; dt1(f, Y, d, v, z); for (size_t j = 0; j < Y; j++) D[i + X * (j + Y * k)] = d[j]; }
#pragma omp for
    for (size_t j = 0; j < Y; j++) for (size_t i = 0; i < X; i++) { for (size_t k = 0; k < Z; k++) f[k] = D[i + X * (j + Y * k)]; dt1(f, Z, d, v, z); for (size_t k = 0; k < Z; k++) D[i + X * (j + Y * k)] = d[k]; }
    free(f); free(d); free(z); free(v);
  }
  for (size_t i = 0; i < X * Y * Z; i++) D[i] = sqrtf(D[i]) * h;
}

/* ==================================================================================================================
   The robot walking in numbers. Mirrors crawl_robot.py (geometry) and Crawler.cs (the line a foot takes).
   ================================================================================================================== */
#define NL 6
static struct { V hip[NL], out[NL], side[NL], home[NL]; float ride, coxa, femur, tibia, ball, rb[4]; int ns; V sa[32], sb[32]; float sr[32]; int nt; float tuck[8][2]; } Rb;
void robot(const float *hip, const float *out, const float *side, const float *home, const float *k /* ride coxa femur tibia ball, four bone radii */, int32_t ns, const float *sa, const float *sb, const float *sr, int32_t nt, const float *tuck) {
  for (int i = 0; i < NL; i++) Rb.hip[i] = v3(hip + 3 * i), Rb.out[i] = v3(out + 3 * i), Rb.side[i] = v3(side + 3 * i), Rb.home[i] = v3(home + 3 * i);
  Rb.ride = k[0]; Rb.coxa = k[1]; Rb.femur = k[2]; Rb.tibia = k[3]; Rb.ball = k[4]; for (int i = 0; i < 4; i++) Rb.rb[i] = k[5 + i]; Rb.ns = ns; for (int i = 0; i < ns; i++) Rb.sa[i] = v3(sa + 3 * i), Rb.sb[i] = v3(sb + 3 * i), Rb.sr[i] = sr[i]; Rb.nt = nt; for (int i = 0; i < nt; i++) Rb.tuck[i][0] = tuck[2 * i], Rb.tuck[i][1] = tuck[2 * i + 1];
}
typedef struct { V x, y, z, p; float ride, wide; } Pose;                    /* right, up, back, middle of the body; how high it rides and how far the legs are spread */
static inline V norm(V a) { return mul(a, 1 / sqrtf(dot(a, a) + 1e-20f)); }
static inline V lerp(V a, V b, float t) { return add(mul(a, 1 - t), mul(b, t)); }
static inline V to_w(const Pose *b, V q) { return add(add(mul(b->x, q.x), mul(b->y, q.y)), mul(b->z, q.z)); }
static inline V to_b(const Pose *b, V w) { V q = {dot(b->x, w), dot(b->y, w), dot(b->z, w)}; return q; }
typedef struct { int n; const float *P, *U, *W, *s, *low; } Way;            /* low: ride and spread at each sample, or null for the usual */
static int Climb = 0;                                                       /* in a burrow feet may press against walls */
static Pose at(const Way *w, float q) {
  int a = 0, b = w->n - 1; while (b - a > 1) { int m = (a + b) / 2; if (w->s[m] <= q) a = m; else b = m; } float t = clamp01((q - w->s[a]) / (w->s[a + 1] - w->s[a] + 1e-9f)); Pose r; r.p = lerp(v3(w->P + 3 * a), v3(w->P + 3 * a + 3), t); r.y = norm(lerp(v3(w->U + 3 * a), v3(w->U + 3 * a + 3), t)); V f = lerp(v3(w->W + 3 * a), v3(w->W + 3 * a + 3), t); f = norm(sub(f, mul(r.y, dot(f, r.y)))); r.x = cross(f, r.y); r.z = mul(f, -1); r.ride = Rb.ride; r.wide = 1; if (w->low) r.ride = w->low[2 * a] * (1 - t) + w->low[2 * a + 2] * t, r.wide = w->low[2 * a + 1] * (1 - t) + w->low[2 * a + 3] * t; return r;
}
static float acosc(float c) { return acosf(c < -1 ? -1 : c > 1 ? 1 : c); }
static float leg_joints(const Pose *b, int i, V foot, V *J) {
  V q = sub(to_b(b, sub(foot, b->p)), Rb.hip[i]); float x = dot(q, Rb.side[i]), z = dot(q, Rb.out[i]), y = q.y, yaw0 = atan2f(-x, z), yaw = yaw0 < -1.05f ? -1.05f : yaw0 > 1.05f ? 1.05f : yaw0, h = hypotf(x, z), r = MAX(-.045f, h - Rb.coxa), d0 = hypotf(r, y), F_ = Rb.femur, T = Rb.tibia, d = MIN(MAX(d0, T - F_ + .012f), F_ + T - .003f);
  float a = atan2f(y, r) + acosc((F_ * F_ + d * d - T * T) / (2 * F_ * d)), c = acosc((F_ * F_ + T * T - d * d) / (2 * F_ * T)) - 3.14159265f; V o = sub(mul(Rb.out[i], cosf(yaw)), mul(Rb.side[i], sinf(yaw))), Y = {0, 1, 0};
  V t = add(Rb.hip[i], mul(o, Rb.coxa)), k = add(t, add(mul(o, F_ * cosf(a)), mul(Y, F_ * sinf(a)))), f = add(k, add(mul(o, T * cosf(a + c)), mul(Y, T * sinf(a + c)))); J[0] = add(b->p, to_w(b, Rb.hip[i])); J[1] = add(b->p, to_w(b, t)); J[2] = add(b->p, to_w(b, k)); J[3] = add(b->p, to_w(b, f)); return MAX(MAX(fabsf(d0 - d), fabsf(yaw0 - yaw) * h), r - (h - Rb.coxa));
}
/* air round one leg; the ankle is allowed to be close, since the foot stands on something */
static float leg_air(const Bvh *B, const Pose *b, int i, V foot, float enough) {
  V J[4]; if (leg_joints(b, i, foot, J) > .002f) return -1; V u = norm(sub(J[3], J[2])); float m = 9; V A[4] = {J[0], J[1], J[2], sub(J[3], mul(u, .070f))}, E[4] = {sub(J[1], mul(norm(sub(J[1], J[0])), .003f)), J[2], add(J[2], mul(u, .130f)), sub(J[3], mul(u, .006f))};
  for (int k = 3; k >= 0; k--) { float r = Rb.rb[k], d = bvh_bar1(B, A[k], E[k], r + .03f, 0) - r + (k == 3 ? .009f : 0); if (d < m) m = d; if (m < enough) return m; } return m;
}
static float shell_air1(const Bvh *B, const Pose *b, float enough) { float m = 9; for (int k = 0; k < Rb.ns; k++) { float r = Rb.sr[k], d = bvh_bar1(B, add(b->p, to_w(b, Rb.sa[k])), add(b->p, to_w(b, Rb.sb[k])), r + .06f, 0) - r; if (d < m) m = d; if (m < enough) return m; } return m; }
static float near1(const Bvh *B, V p, float most) { float b = most * most; int32_t st[128], sp = 0; if (B->nt) st[sp++] = 0; while (sp) { const Node *N = B->nd + st[--sp]; if (box2(N, p) >= b) continue; if (!N->n) { st[sp++] = N->a; st[sp++] = N->a + 1; continue; } for (int32_t k = N->a; k < N->a + N->n; k++) { V d = sub(p, near_tri(p, B->tri + 9 * (size_t)k)); float e = dot(d, d); if (e < b) b = e; } } return sqrtf(b); }
void shell_airs(const Bvh *B, int64_t n, const float *R, const float *p, float *D) {
#pragma omp parallel for schedule(dynamic, 16)
  for (int64_t i = 0; i < n; i++) { const float *r = R + 9 * i; Pose b = {{r[0], r[3], r[6]}, {r[1], r[4], r[7]}, {r[2], r[5], r[8]}, v3(p + 3 * i), Rb.ride, 1}; D[i] = shell_air1(B, &b, -1); }
}
/* the air left when a standing body lowers itself by `down` over the feet it has (six of contact and normal) */
float crouch(const Bvh *B, const float *R, const float *p, const float *f, float down) {
  Pose b = {{R[0], R[3], R[6]}, {R[1], R[4], R[7]}, {R[2], R[5], R[8]}, v3(p), Rb.ride, 1}; b.p = sub(b.p, mul(b.y, down)); float m = shell_air1(B, &b, -1); for (int i = 0; i < NL; i++) m = MIN(m, leg_air(B, &b, i, add(v3(f + 6 * i), mul(v3(f + 6 * i + 3), Rb.ball)), -2)); return m;
}
typedef struct { V c, n; float cost; int held; } Spot;                     /* a place for a foot: contact, normal; or held up in tuck number held - 1 */
static V held_at(const Pose *b, int i, int k) { float e = Rb.tuck[k][0] * b->wide; V q = {Rb.home[i].x * e, Rb.tuck[k][1] - b->ride, Rb.home[i].z * e}; return add(b->p, to_w(b, q)); }
static V foot_at(const Spot *s, const Pose *b, int i) { return s->held ? held_at(b, i, s->held - 1) : add(s->c, mul(s->n, Rb.ball)); }
/* Real spots for one leg of a body that is at `mid` half way through the time the foot stands, and at `a` and `z` when it lands and lifts. */
static int spots(const Bvh *B, int32_t ns, const float *N, const Pose *a, const Pose *mid, const Pose *z, const Pose *q1, const Pose *q2, int i, float margin, int most, Spot *out) {
  static const float ring[5][3] = {{0, 1, 0}, {.026f, 6, .2f}, {.052f, 9, 0}, {.080f, 12, .1f}, {.115f, 15, 0}}, tilt[7] = {0, .55f, -.5f, 1.05f, -1.1f, -2.4f, 2.f}; V q = add(mid->p, to_w(mid, (V){Rb.home[i].x * mid->wide, -mid->ride, Rb.home[i].z * mid->wide})), out_ = to_w(mid, Rb.out[i]), up = mid->y, hip = add(mid->p, to_w(mid, Rb.hip[i])); Spot c[320]; int n = 0;
  for (int g = 0; g < 5; g++) for (int k = 0; k < (int)ring[g][1]; k++) { float w = ring[g][2] + 6.2831853f * k / ring[g][1]; V o = add(q, add(mul(mid->x, ring[g][0] * cosf(w)), mul(mid->z, ring[g][0] * sinf(w))));
    for (int t = 0; t < (Climb ? 7 : 4); t++) { V d = mul(norm(add(up, mul(out_, tilt[t]))), -1); float bk = Climb ? .06f : .135f; int32_t h; float s = ray1(B, sub(o, mul(d, bk)), d, Climb ? .42f : .30f, &h); if (h < 0 || h >= ns) continue; V nn = v3(N + 3 * (size_t)h); if (dot(nn, d) > 0) nn = mul(nn, -1); float ti = dot(nn, up); V p = add(o, mul(d, s - bk)); if (Climb) { ti = dot(nn, norm(sub(hip, p))); if (ti < .30f) continue; } else if (ti < .28f) continue; V off = sub(p, q); float hi = dot(off, up); V la = sub(off, mul(up, hi)); Spot e = {p, nn, dot(la, la) / .0040f + hi * hi / .0081f + 1.1f * (1 - ti), 0}; c[n++] = e; } }
  int m = 0; while (n && m < most) {
    int b = 0; for (int k = 1; k < n; k++) if (c[k].cost < c[b].cost) b = k; Spot e = c[b]; c[b] = c[--n]; int twin = 0; for (int k = 0; k < m; k++) { V d = sub(out[k].c, e.c); if (dot(d, d) < .00012f) twin = 1; } if (twin) continue;
    /* the round foot wants a patch about as wide as itself, and nothing else close by */
    V x = norm(cross(e.n, fabsf(e.n.y) < .9f ? (V){0, 1, 0} : (V){1, 0, 0})), y = cross(e.n, x); float ro = 0; for (int k = 0; k < 4; k++) { V o = add(e.c, add(mul(k < 2 ? x : y, k % 2 ? .011f : -.011f), mul(e.n, .03f))); int32_t h; ro = MAX(ro, fabsf(ray1(B, o, mul(e.n, -1), .06f, &h) - .03f)); } if (ro > .015f) continue; if (ro > .005f) e.cost += .6f + 50 * ro;
    V f = add(e.c, mul(e.n, Rb.ball)); if (near1(B, f, .03f) < Rb.ball - .0025f) continue; if (leg_air(B, mid, i, f, margin) < margin || leg_air(B, a, i, f, margin) < margin || leg_air(B, z, i, f, margin) < margin) continue; if (q1 && (leg_air(B, q1, i, f, margin * .7f) < margin * .7f || leg_air(B, q2, i, f, margin * .7f) < margin * .7f)) continue; out[m++] = e;
  }
  for (int k = 0, g = 0; k < Rb.nt && g < 2; k++) { int ok = 1; const Pose *b3[3] = {a, mid, z}; for (int w = 0; w < 3 && ok; w++) { V f = held_at(b3[w], i, k); ok = near1(B, f, .04f) > .022f && leg_air(B, b3[w], i, f, margin) >= margin; } if (ok) { Spot e = {{0, 0, 0}, {0, 0, 0}, 5 + .3f * k, k + 1}; out[m++] = e; g++; } }
  return m;
}
/* a foot is on its way during the middle of a half stride, and the body rests on all six before and after. The same numbers are in Crawler.cs */
#define GO .10f
#define DOWN .80f
/* the line a foot takes from one place to the next: k from 0 to 1. The same in Crawler.cs */
static V arc_at(V a, V na, V b, V nb, float lift, float k) { float e = k * k * (3 - 2 * k); V n = norm(lerp(na, nb, e)); return add(lerp(a, b, e), mul(n, lift * sinf(3.14159265f * powf(k, .85f)))); }
static int swing_ok(const Bvh *B, const Way *w, float e0, float e1, int i, V a, V na, V b, V nb, float lift, float margin) {
  static const float u[17] = {.5f, .25f, .75f, 1.f, .1f, .9f, .62f, .37f, .04f, .17f, .31f, .44f, .56f, .69f, .82f, .95f, .985f}; for (int k = 0; k < 17; k++) { V f = arc_at(a, na, b, nb, lift, u[k]); float d = near1(B, f, .05f); if (d < (k < 3 ? Rb.ball + .002f : Rb.ball - .003f)) return 0; Pose q = at(w, e0 + (e1 - e0) * (GO + (DOWN - GO) * u[k])); if (leg_air(B, &q, i, f, margin) < margin) return 0; } return 1;
}
/* Every footfall of a route: the cheapest chain of real spots for each leg. A and Z: feet it starts and ends on, six of contact and normal.
   out: K x 3 x 9 numbers: leg, tuck (0: stands), lift, contact, normal. Returns 0 when done, else 1 + leg + 10 * stride where it had to give up. */
void climb(int32_t on) { Climb = on; }
int32_t lay(const Bvh *B, int32_t ns, const float *N, int32_t n, const float *P, const float *U, const float *W, const float *s, const float *low, int32_t K, const float *ev, const float *A, const float *Z, float margin, float *out) {
  enum { M = 8 }; Way w = {n, P, U, W, s, low}; int32_t bad = 0; char (*up)[2] = calloc(K + 2, 2);
  for (int turn = 0; turn < 3; turn++) {                       /* legs of both sets side by side; a held leg is seen by the ones after it */
#pragma omp parallel for reduction(max : bad)
    for (int par = 0; par < 2; par++) {
      int i = 2 * turn + par, m = 0; for (int j = par; j < K; j += 2) m++; if (!m) continue; Spot (*C)[M + 2] = malloc(sizeof(Spot) * (M + 2) * (m + 1)); float (*G)[M + 2] = malloc(4 * (M + 2) * (m + 1)), (*Lf)[M + 2] = malloc(4 * (M + 2) * (m + 1)); int (*From)[M + 2] = malloc(4 * (M + 2) * (m + 1)), *cn = malloc(4 * (m + 1)); int fail = 0;
      cn[0] = 1; C[0][0] = (Spot){v3(A + 6 * i), v3(A + 6 * i + 3), 0, 0}; G[0][0] = 0;
      for (int t = 1; t <= m && !fail; t++) {
        int j = par + 2 * (t - 1); float e0 = ev[j], e1 = ev[j + 1], e2 = ev[MIN(j + 2, K)];
        if (j >= K - 2) cn[t] = 1, C[t][0] = (Spot){v3(Z + 6 * i), v3(Z + 6 * i + 3), 0, 0};
        else { Pose a = at(&w, e1), b = at(&w, .5f * (e1 + e2)), z = at(&w, e2); Pose q1 = at(&w, .75f * e1 + .25f * e2), q2 = at(&w, .25f * e1 + .75f * e2); cn[t] = spots(B, ns, N, &a, &b, &z, &q1, &q2, i, margin, M, C[t]); if (up[j][0]) { int g = 0; for (int k = 0; k < cn[t]; k++) if (!C[t][k].held) C[t][g++] = C[t][k]; cn[t] = g; } }
        Pose a = at(&w, e0 + GO * (e1 - e0)), z = at(&w, e0 + DOWN * (e1 - e0)); int any = 0;
        for (int k = 0; k < cn[t]; k++) {
          G[t][k] = 1e9f; int done = 0;
          for (;;) {                                          /* try the cheapest way here first, so most are never tested */
            int b = -1; float best = 1e8f; for (int q = 0; q < cn[t - 1]; q++) if (!(done >> q & 1) && G[t - 1][q] < best) best = G[t - 1][q], b = q; if (b < 0) break; done |= 1 << b; const Spot *o = &C[t - 1][b], *e = &C[t][k]; V f0 = foot_at(o, &a, i), f1 = foot_at(e, &z, i), n0 = o->held ? a.y : o->n, n1 = e->held ? z.y : e->n; V dd = sub(f1, f0); static const float lift[4] = {.045f, .075f, .11f, .15f}; int g = -1;
            if (o->held && e->held) { G[t][k] = best + e->cost; From[t][k] = b; Lf[t][k] = .0f; break; }
            for (int l = 0; l < 4; l++) if (swing_ok(B, &w, e0, e1, i, f0, n0, f1, n1, o->held || e->held ? lift[l] - .03f : lift[l], margin * .6f)) { g = l; break; }
            if (g >= 0) { G[t][k] = best + e->cost + .35f * g; From[t][k] = b; Lf[t][k] = o->held || e->held ? lift[g] - .03f : lift[g]; break; } (void)dd;
          }
          any |= G[t][k] < 1e8f;
        }
        if (!any) fail = 1 + i + 10 * j;
      }
      if (!fail) { int k = 0; for (int t = m; t > 0; t--) { int j = par + 2 * (t - 1); Spot *e = &C[t][k]; float *o = out + 27 * (size_t)j + 9 * turn; o[0] = i; o[1] = e->held; o[2] = Lf[t][k]; o[3] = e->c.x; o[4] = e->c.y; o[5] = e->c.z; o[6] = e->n.x; o[7] = e->n.y; o[8] = e->n.z; if (e->held) up[j][0] = 1; k = From[t][k]; } }
      free(C); free(G); free(Lf); free(From); free(cn); if (fail > bad) bad = fail;
    }
    if (bad) break;
  }
  free(up); return bad;
}
/* Six feet for a body standing still. out: six of contact and normal. Returns 0 when every leg found one. */
int32_t stand(const Bvh *B, int32_t ns, const float *N, const float *R, const float *p, float ride, float wide, float margin, float *out) {
  Pose b = {{R[0], R[3], R[6]}, {R[1], R[4], R[7]}, {R[2], R[5], R[8]}, v3(p), ride, wide}; if (shell_air1(B, &b, margin) < margin) return 9; for (int i = 0; i < NL; i++) { Spot c[12]; int n = spots(B, ns, N, &b, &b, &b, 0, 0, i, margin, 1, c); if (!n || c[0].held) return 1 + i; float *o = out + 6 * i; o[0] = c[0].c.x; o[1] = c[0].c.y; o[2] = c[0].c.z; o[3] = c[0].n.x; o[4] = c[0].n.y; o[5] = c[0].n.z; } return 0;
}
/* Walk a finished route in small steps and measure. air: least for shell, for legs, and for the round feet (0 when they stand, less when they sink in). pose (or null): m x (body 12, joints 6 x 4 x 3) for whoever wants to look. */
void prove(const Bvh *B, int32_t n, const float *P, const float *U, const float *W, const float *s, const float *low, int32_t K, const float *ev, const float *A, const float *f, int32_t m, float *air, float *pose) {
  Way w = {n, P, U, W, s, low}; float sh = 9, lg = 9, fo = 9;
#pragma omp parallel for reduction(min : sh, lg, fo)
  for (int t = 0; t < m; t++) {
    float q = s[n - 1] * t / (m - 1); Pose b = at(&w, q); int j = 0; while (j < K - 1 && q > ev[j + 1]) j++; if (B) { float d = shell_air1(B, &b, -1); if (d < sh) sh = d; } if (pose) { float *o = pose + 84 * (size_t)t; V c[4] = {b.x, b.y, b.z, b.p}; memcpy(o, c, 48); }
    for (int i = 0; i < NL; i++) {
      Spot last = {v3(A + 6 * i), v3(A + 6 * i + 3), 0, 0}, next = last; float lift = 0; int mv = 0; for (int g = 0; g <= j; g++) if (g % 2 == i % 2) { const float *o = f + 27 * (size_t)g + 9 * (i / 2); Spot e = {v3(o + 3), v3(o + 6), 0, (int)o[1]}; last = next; next = e; lift = o[2]; mv = g == j; if (g < j) last = next; }
      V ft; if (!mv) ft = foot_at(&next, &b, i); else { Pose a = at(&w, ev[j] + GO * (ev[j + 1] - ev[j])), z = at(&w, ev[j] + DOWN * (ev[j + 1] - ev[j])); float k = clamp01(((q - ev[j]) / (ev[j + 1] - ev[j]) - GO) / (DOWN - GO)); if (k >= 1) ft = foot_at(&next, &b, i); else if (k <= 0) ft = foot_at(&last, &b, i); else ft = arc_at(foot_at(&last, &a, i), last.held ? a.y : last.n, foot_at(&next, &z, i), next.held ? z.y : next.n, lift, k); }
      if (B) { float d = leg_air(B, &b, i, ft, -2); if (d < lg) lg = d; d = near1(B, ft, .03f) - Rb.ball; if (d < fo) fo = d; } if (pose) leg_joints(&b, i, ft, (V *)(pose + 84 * (size_t)t + 12 + 12 * i));
    }
  }
  air[0] = sh; air[1] = lg; air[2] = fo;
}

/* a standing robot moves its body a little, to breathe, to look: the least air over a set of such movements, scaled by k */
float sway(const Bvh *B, const float *R, const float *p, const float *f, float k) {
  static const float m[10][6] = {{0, 0, .09f, .010f, 0, 0}, {0, 0, -.09f, -.010f, 0, 0}, {.10f, 0, 0, 0, .008f, 0}, {-.08f, 0, 0, 0, -.012f, 0}, {0, .09f, 0, 0, 0, .010f}, {0, -.09f, 0, 0, 0, -.010f}, {.10f, .08f, 0, 0, 0, 0}, {.10f, -.08f, 0, 0, 0, 0}, {0, 0, .05f, 0, -.03f, 0}, {0, 0, -.05f, 0, -.03f, 0}}; float w = 9;      /* pitch, yaw, roll; right, up, back */
  for (int i = 0; i < 10; i++) {
    float a = m[i][0] * k, c = m[i][1] * k, d = m[i][2] * k; Pose b = {{R[0], R[3], R[6]}, {R[1], R[4], R[7]}, {R[2], R[5], R[8]}, v3(p), Rb.ride, 1}, q = b; q.y = norm(add(b.y, add(mul(b.z, a), mul(b.x, -d)))); V z = norm(add(b.z, add(mul(b.y, -a), mul(b.x, c)))); q.x = norm(cross(q.y, z)); q.z = cross(q.x, q.y); q.p = add(b.p, add(mul(b.x, m[i][3] * k), add(mul(b.y, m[i][4] * k), mul(b.z, m[i][5] * k))));
    w = MIN(w, shell_air1(B, &q, -1)); for (int j = 0; j < NL; j++) w = MIN(w, leg_air(B, &q, j, add(v3(f + 6 * j), mul(v3(f + 6 * j + 3), Rb.ball)), -2));
  } return w;
}
/* which feet of a standing robot can be lifted a little and tapped: one bit each */
int32_t taps(const Bvh *B, const float *R, const float *p, const float *f) {
  Pose b = {{R[0], R[3], R[6]}, {R[1], R[4], R[7]}, {R[2], R[5], R[8]}, v3(p), Rb.ride, 1}; int32_t m = 0; for (int i = 0; i < NL; i++) { int ok = 1; for (int k = 1; k <= 3 && ok; k++) ok = leg_air(B, &b, i, add(v3(f + 6 * i), mul(v3(f + 6 * i + 3), Rb.ball + .016f * k)), -2) > .003f; m |= ok << i; } return m;
}
