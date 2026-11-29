const baseUrl = process.argv[2] ?? 'http://localhost:5155';
const concurrency = Number(process.argv[3] ?? 20);
const username = process.env.COLLECTOR_USER ?? 'recolector.r07';
const password = process.env.COLLECTOR_PASSWORD ?? 'Recolector.R07!';
const COLLECTIONS_PER_TRIP = 70;
const LITERS_PER_REQUEST = 98;

const percentile = (values, p) =>
  values.slice().sort((a, b) => a - b)[Math.min(values.length - 1, Math.ceil((p / 100) * values.length) - 1)];

function report(name, durations, statuses, targetMs) {
  const p95 = percentile(durations, 95);
  const counts = Object.entries(statuses).map(([code, n]) => `${code}:${n}`).join(' ');
  const verdict = p95 <= targetMs ? 'CUMPLE' : 'NO CUMPLE';
  console.log(
    `${name.padEnd(34)} n=${String(durations.length).padStart(4)}  p50=${percentile(durations, 50).toFixed(1)}ms  ` +
      `p95=${p95.toFixed(1)}ms  p99=${percentile(durations, 99).toFixed(1)}ms  max=${Math.max(...durations).toFixed(1)}ms  ` +
      `[${counts}]  objetivo p95<=${targetMs}ms → ${verdict}`);
  return p95 <= targetMs;
}

const colombiaInstant = (ms) => new Date(ms - 5 * 3600e3).toISOString().slice(0, 19) + '-05:00';

const login = await fetch(`${baseUrl}/api/v1/sesiones`, {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({ usuario: username, contrasena: password }),
});
if (!login.ok) {
  console.error(`No se pudo iniciar sesión: HTTP ${login.status}`);
  process.exit(2);
}
const { token } = await login.json();

async function timed(url, init) {
  const start = performance.now();
  const response = await fetch(url, {
    ...init,
    headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
  });
  await response.arrayBuffer();
  return { ms: performance.now() - start, status: response.status };
}

async function inParallel(total, task) {
  const results = [];
  let next = 0;
  await Promise.all(Array.from({ length: concurrency }, async () => {
    while (next < total) results.push(await task(next++));
  }));
  return results;
}

function summarize(results) {
  const statuses = {};
  for (const r of results) statuses[r.status] = (statuses[r.status] ?? 0) + 1;
  return { durations: results.map((r) => r.ms), statuses };
}

const startedAt = Date.now();
const sentPerTrip = {};

function postCollection(tripId) {
  const n = (sentPerTrip[tripId] = (sentPerTrip[tripId] ?? -1) + 1);
  const body = {
    tanque: 'T-0412',
    altura_cm: 15.0,
    temperatura_c: 4.5,
    antibiotico: 'NEGATIVO',
    medicion_fin: colombiaInstant(startedAt - 60_000 - n * 1000),
    registrada_en: colombiaInstant(Date.now()),
  };
  return timed(`${baseUrl}/api/v1/viajes/${tripId}/recolecciones`, { method: 'POST', body: JSON.stringify(body) });
}

let allPassed = true;
console.log(`API: ${baseUrl} · concurrencia: ${concurrency} · viajes de ${COLLECTIONS_PER_TRIP} recolecciones`);

const trips = Array.from({ length: concurrency }, (_, i) => `V-PERF-${String(i + 1).padStart(2, '0')}`);
let s = summarize(await inParallel(concurrency * COLLECTIONS_PER_TRIP, (i) => postCollection(trips[i % concurrency])));
allPassed = report('POST repartido en 20 viajes', s.durations, s.statuses, 300) && allPassed;

const hotTrip = `V-PERF-${String(concurrency + 1).padStart(2, '0')}`;
const hotLoad = (await (await fetch(`${baseUrl}/api/v1/viajes/${hotTrip}/recolecciones?tamano=1`, {
  headers: { Authorization: `Bearer ${token}` },
})).json()).carga;
const fitting = Math.min(Math.floor(hotLoad.restante_l / LITERS_PER_REQUEST), 200);
s = summarize(await inParallel(fitting, () => postCollection(hotTrip)));
allPassed = report('POST concurrente sobre 1 viaje', s.durations, s.statuses, 300) && allPassed;

s = summarize(await inParallel(concurrency * 25, (i) =>
  timed(`${baseUrl}/api/v1/viajes/${trips[i % concurrency]}/recolecciones?pagina=${1 + (i % 2)}&tamano=50`, { method: 'GET' })));
allPassed = report('GET página (viaje de 70)', s.durations, s.statuses, 250) && allPassed;

s = summarize(await inParallel(concurrency * 10, (i) =>
  timed(`${baseUrl}/api/v1/viajes/${trips[i % concurrency]}/recolecciones?estado=RECOLECTADA&tamano=50`, { method: 'GET' })));
allPassed = report('GET página filtrada por estado', s.durations, s.statuses, 250) && allPassed;

process.exit(allPassed ? 0 : 1);
