// Medición de rendimiento contra una API real (Kestrel + SQLite en disco), no en memoria.
// Uso:  node rendimiento/medir.mjs [urlBase] [concurrencia]
// Requiere la API arrancada con Datos__ViajesRendimiento=21 y Datos__HistorialRecolecciones=40000 (ver README).
//
// Objetivos del enunciado (6): POST p95 <= 300 ms y GET p95 <= 250 ms, con 20 solicitudes concurrentes,
// viajes de 70 recolecciones y 40.000 en el historial.

const base = process.argv[2] ?? 'http://localhost:5155';
const concurrencia = Number(process.argv[3] ?? 20);
const token = process.env.TOKEN ?? 'dev-recolector-r07';
const POR_VIAJE = 70;

const percentil = (ms, p) => ms.slice().sort((a, b) => a - b)[Math.min(ms.length - 1, Math.ceil((p / 100) * ms.length) - 1)];

function resumen(nombre, tiempos, estados, objetivo) {
  const p95 = percentil(tiempos, 95);
  const conteo = Object.entries(estados).map(([k, v]) => `${k}:${v}`).join(' ');
  const veredicto = p95 <= objetivo ? 'CUMPLE' : 'NO CUMPLE';
  console.log(
    `${nombre.padEnd(34)} n=${String(tiempos.length).padStart(4)}  p50=${percentil(tiempos, 50).toFixed(1)}ms  ` +
      `p95=${p95.toFixed(1)}ms  p99=${percentil(tiempos, 99).toFixed(1)}ms  max=${Math.max(...tiempos).toFixed(1)}ms  ` +
      `[${conteo}]  objetivo p95<=${objetivo}ms → ${veredicto}`);
  return p95 <= objetivo;
}

const instante = (ms) => new Date(ms - 5 * 3600e3).toISOString().slice(0, 19) + '-05:00';

async function medir(url, init) {
  const t0 = performance.now();
  const r = await fetch(url, { ...init, headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' } });
  await r.arrayBuffer();
  return { ms: performance.now() - t0, status: r.status };
}

// Ejecuta `total` tareas con `concurrencia` trabajadores en paralelo.
async function enParalelo(total, tarea) {
  const resultados = [];
  let siguiente = 0;
  await Promise.all(Array.from({ length: concurrencia }, async () => {
    while (siguiente < total) resultados.push(await tarea(siguiente++));
  }));
  return resultados;
}

function agrupar(resultados) {
  const estados = {};
  for (const r of resultados) estados[r.status] = (estados[r.status] ?? 0) + 1;
  return { tiempos: resultados.map((r) => r.ms), estados };
}

// Cada trabajador registra en SU viaje (flota real: 9 carrotanques a la vez). Cada envío usa un fin de medición distinto.
const inicio = Date.now();
const porViaje = {};
function postViaje(viaje) {
  const n = (porViaje[viaje] = (porViaje[viaje] ?? -1) + 1);
  const fin = inicio - 60_000 - n * 1000; // distinto por viaje y dentro de los 20 min de vigencia
  const cuerpo = {
    tanque: 'T-0412', altura_cm: 15.0, temperatura_c: 4.5, antibiotico: 'NEGATIVO',
    medicion_fin: instante(fin), registrada_en: instante(Date.now()),
  };
  return medir(`${base}/api/v1/viajes/${viaje}/recolecciones`, { method: 'POST', body: JSON.stringify(cuerpo) });
}

let ok = true;
console.log(`API: ${base} · concurrencia: ${concurrencia} · viajes de ${POR_VIAJE} recolecciones`);

// 1) POST repartido: viaje V-PERF-01..N, uno por trabajador.
const viajes = Array.from({ length: concurrencia }, (_, i) => `V-PERF-${String(i + 1).padStart(2, '0')}`);
const posts = await enParalelo(concurrencia * POR_VIAJE, (i) => postViaje(viajes[i % concurrencia]));
let a = agrupar(posts);
ok = resumen('POST repartido en 20 viajes', a.tiempos, a.estados, 300) && ok;

// 2) POST en el peor caso: todos los trabajadores sobre la misma fila del viaje (contención del acumulado).
//    Se usa un solo viaje y se piden solo los envíos que caben (196 × 98 L ≈ 19.2 mil L en TUB-209).
const caliente = `V-PERF-${String(concurrencia + 1).padStart(2, '0')}`; // viaje vacío reservado para este caso
const preCalentamiento = (await (await fetch(`${base}/api/v1/viajes/${caliente}/recolecciones?tamano=1`, { headers: { Authorization: `Bearer ${token}` } })).json()).carga;
const cabenAun = Math.floor(preCalentamiento.restante_l / 98);
const hot = await enParalelo(Math.min(cabenAun, 200), () => postViaje(caliente));
a = agrupar(hot);
ok = resumen('POST concurrente sobre 1 viaje', a.tiempos, a.estados, 300) && ok;

// 3) GET de la primera página (50) de viajes de 70 recolecciones, y con filtro.
const gets = await enParalelo(concurrencia * 25, (i) =>
  medir(`${base}/api/v1/viajes/${viajes[i % concurrencia]}/recolecciones?pagina=${1 + (i % 2)}&tamano=50`, { method: 'GET' }));
a = agrupar(gets);
ok = resumen('GET página (viaje de 70)', a.tiempos, a.estados, 250) && ok;

const filtrados = await enParalelo(concurrencia * 10, (i) =>
  medir(`${base}/api/v1/viajes/${viajes[i % concurrencia]}/recolecciones?estado=RECOLECTADA&tamano=50`, { method: 'GET' }));
a = agrupar(filtrados);
ok = resumen('GET página filtrada por estado', a.tiempos, a.estados, 250) && ok;

process.exit(ok ? 0 : 1);


