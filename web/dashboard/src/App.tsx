import { useEffect, useRef, useState } from 'react'
import { signalr, API_BASE } from './signalrClient'

type MotorMode = 'Eco' | 'Normal' | 'Sport'
type Telemetry = {
  timestamp: string
  speedKph: number
  rpm: number
  temperatureC: number
  mode: MotorMode
  isOverheated: boolean
}

const normalizeMode = (x: unknown): MotorMode => {
  if (typeof x === 'number') return (['Eco','Normal','Sport'][x] ?? 'Normal') as MotorMode;
  return (x as MotorMode) ?? 'Normal';
};


async function getJson(r: Response) {
  if (!r.ok) throw new Error(`HTTP ${r.status}: ${await r.text()}`)
  const ct = r.headers.get('content-type') ?? ''
  if (!ct.includes('application/json')) throw new Error(`Non-JSON response: ${ct}`)
  return r.json()
}

const api = {
  status: () => fetch(`${API_BASE}/api/motor/status`).then(getJson),
  setSpeed: (speedKph: number) =>
    fetch(`${API_BASE}/api/motor/speed`, {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ speedKph })
    }).then(getJson),
  setMode: (mode: MotorMode) =>
    fetch(`${API_BASE}/api/motor/mode`, {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ mode })
    }).then(getJson),
  stop: () => fetch(`${API_BASE}/api/motor/stop`, { method: 'POST' }).then(getJson),
}

export default function App() {
  const [telemetry, setTelemetry] = useState<Telemetry | null>(null)
  const [speed, setSpeed] = useState(0)
  const [mode, setMode] = useState<MotorMode>('Normal')
  const [connected, setConnected] = useState(false)
  const [overheatMsg, setOverheatMsg] = useState<string | null>(null)
  const modeLockUntil = useRef<number>(0);
  

  useEffect(() => {
    signalr.on<Telemetry>('telemetry', (t: Telemetry) => {
      const m = normalizeMode(t.mode);
      setTelemetry({ ...t, mode: m });
      if (Date.now() < modeLockUntil.current && m !== mode) {
        // 
      } else {
      setMode(m);
      } 
      setSpeed(Math.round(t.speedKph))
      setConnected(true)
    })
    signalr.on<{ temperatureC: number }>('overheat', p => {
      setOverheatMsg(`Overheat! T=${p.temperatureC.toFixed(1)}°C — Applying emergency stop...`)
      api.stop().catch(() => {})
      setTimeout(() => setOverheatMsg(null), 4000)
    })

    signalr.start().catch(err => {
      console.error('SignalR start error:', err)
      setConnected(false)
    })

    return () => { signalr.stop().catch(() => {}) }
  }, )

  useEffect(() => {
    let cancelled = false
    const load = async () => {
      try {
        const s = await api.status()
        if (cancelled) return
        setTelemetry({
          timestamp: new Date().toISOString(),
          speedKph: s.speedKph,
          rpm: s.rpm,
          temperatureC: s.temperatureC,
          mode: s.mode,
          isOverheated: s.isOverheated
        })
        setMode(s.mode)
        setSpeed(Math.round(s.speedKph))
      } catch { console.error("Failed to fetch status") }
    }
    load()
    const id = setInterval(() => { if (!connected) load() }, 2000)
    return () => { cancelled = true; clearInterval(id) }
  }, [connected])

  const sendSpeed = async (v: number) => {
    setSpeed(v)
    try { await api.setSpeed(v) } catch (e) { console.error(e) }
  }
  const sendMode = async (m: MotorMode) => {
  setMode(m);
  modeLockUntil.current = Date.now() + 1500;
  try { await api.setMode(m); }
  finally { setTimeout(() => { modeLockUntil.current = 0; }, 1500); }
};


 return (
  <div style={{
    minHeight: '100vh',               // ocupa toda la altura
    display: 'flex',
    justifyContent: 'center',         // centra horizontal
    alignItems: 'center',             // centra vertical
    background: '#222',               // opcional: fondo oscuro
    fontFamily: 'system-ui, Inter, Arial'
  }}>
    <div style={{
      maxWidth: 900,
      width: '100%',
      margin: '2rem',
      color: '#fff'                   // texto blanco sobre fondo oscuro
    }}>
      <h1 style={{ textAlign: 'center', marginBottom: '1rem' }}>
        TRA-EV Motor Dashboard
      </h1>
      <p style={{ textAlign: 'center', marginBottom: '1.5rem' }}>
        Status: <b>{connected ? '✅ Connected' : '⏳ Connecting…'}</b>
      </p>

      {overheatMsg && (
        <div style={{
          padding: '0.75rem 1rem',
          background: '#fff3cd',
          border: '1px solid #ffeeba',
          borderRadius: 8,
          margin: '0 auto 1.5rem auto',
          maxWidth: 500,
          textAlign: 'center',
          color: '#000'
        }}>
          {overheatMsg}
        </div>
      )}

      <section style={{
        display: 'grid',
        gridTemplateColumns: '1fr 1fr',
        gap: 24,
        textAlign: 'left'
      }}>
        {/* Controls */}
        <div style={{
          padding: 16,
          border: '1px solid #eee',
          borderRadius: 12,
          background: '#fff',
          color: '#000'
        }}>
          <h2 style={{ textAlign: 'center', marginBottom: 16 }}>Controls</h2>
          <label style={{ display: 'block', marginBottom: 8 }}>
            Speed: {speed} km/h
          </label>
          <input type="range" min={0} max={180} value={speed}
                 onChange={e => sendSpeed(Number(e.target.value))}
                 style={{ width: '100%' }} />
          <div style={{ marginTop: 16 }}>
            <label style={{ marginRight: 8 }}>Mode:</label>
            <select value={mode} onChange={e => sendMode(e.target.value as MotorMode)}>
              <option>Eco</option><option>Normal</option><option>Sport</option>
            </select>
          </div>
          <button onClick={() => api.stop()}
                  style={{
                    marginTop: 16,
                    padding: '10px 16px',
                    borderRadius: 8,
                    border: '1px solid #ddd',
                    background: '#000000',
                    color: '#fff',
                    cursor: 'pointer',
                    width: '100%'
                  }}>
            🚨 Emergency Stop
          </button>
        </div>

        {/* Telemetry */}
        <div style={{
          padding: 16,
          border: '1px solid #eee',
          borderRadius: 12,
          background: '#fff',
          color: '#000'
        }}>
          <h2 style={{ textAlign: 'center', marginBottom: 16 }}>Live Telemetry</h2>
          {telemetry ? (
            <ul style={{ listStyle: 'none', padding: 0, lineHeight: 1.8 }}>
              <li><b>Time:</b> {new Date(telemetry.timestamp).toLocaleTimeString()}</li>
              <li><b>Speed:</b> {telemetry.speedKph.toFixed(1)} km/h</li>
              <li><b>RPM:</b> {telemetry.rpm.toFixed(0)}</li>
              <li><b>Temp:</b> {telemetry.temperatureC.toFixed(1)} °C</li>
              <li><b>Mode:</b> {telemetry.mode}</li>
              <li><b>Overheated:</b> {telemetry.isOverheated ? 'Yes' : 'No'}</li>
            </ul>
          ) : <p>Waiting telemetry…</p>}
        </div>
      </section>
    </div>
  </div>
)


}
