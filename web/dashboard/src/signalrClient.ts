import * as signalR from '@microsoft/signalr'

const BACKEND = import.meta.env.VITE_API_URL

class SignalRClient {
  private static _instance: SignalRClient
  private conn: signalR.HubConnection
  private started = false
  private startPromise: Promise<void> | null = null

  private constructor() {
    this.conn = new signalR.HubConnectionBuilder()
      .withUrl(`${BACKEND}/hubs/telemetry`, {
        transport: signalR.HttpTransportType.WebSockets,
        skipNegotiation: true,
        withCredentials: true,
      })
      .withAutomaticReconnect()
      .build()
  }

  static instance() {
    if (!this._instance) this._instance = new SignalRClient()
    return this._instance
  }

  on<T = unknown>(event: string, handler: (payload: T) => void) {
    this.conn.off(event)
    this.conn.on(event, handler)
  }

  async start() {
    if (this.started) return
    if (!this.startPromise) {
      this.startPromise = this.conn.start().then(() => {
        this.started = true
      }).catch(err => {
        this.startPromise = null // permite reintentar
        throw err
      })
    }
    return this.startPromise
  }

  async stop() {
    if (!this.started) return
    await this.conn.stop()
    this.started = false
    this.startPromise = null
  }

  get connection() {
    return this.conn
  }
}

export const signalr = SignalRClient.instance()
export const API_BASE = BACKEND
