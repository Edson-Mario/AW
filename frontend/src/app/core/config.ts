// Simple runtime configuration. You can set window.__env = { API_URL: 'http://...' } before loading the app.
declare global {
  interface Window { __env?: { API_URL?: string } }
}

export const API_URL = window.__env?.API_URL ?? 'http://localhost:5230/api/Auth';

export default { API_URL };
