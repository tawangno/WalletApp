import axios from 'axios'

const BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:8080'

const client = axios.create({
  baseURL: BASE_URL,
  headers: { 'Content-Type': 'application/json' },
})

// Attach access token from memory on every request
client.interceptors.request.use((config) => {
  const token = tokenStore.get()
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

// Single inflight refresh promise — prevents race condition when multiple
// requests get 401 simultaneously (e.g. page load fires wallet + transactions
// at the same time with an expired/missing token). All waiters share the same
// refresh call instead of each trying to rotate the refresh token independently.
let inflightRefresh: Promise<string> | null = null

// Auto-refresh on 401
client.interceptors.response.use(
  (res) => res,
  async (error) => {
    const original = error.config
    if (error.response?.status === 401 && !original._retry) {
      original._retry = true
      const refreshToken = localStorage.getItem('wallet_rt')
      if (refreshToken) {
        try {
          if (!inflightRefresh) {
            inflightRefresh = axios
              .post(`${BASE_URL}/api/auth/refresh`, { refreshToken })
              .then(({ data }) => {
                const { accessToken, refreshToken: newRt } = data.data
                tokenStore.set(accessToken)
                localStorage.setItem('wallet_rt', newRt)
                return accessToken
              })
              .finally(() => {
                inflightRefresh = null
              })
          }
          const accessToken = await inflightRefresh
          original.headers.Authorization = `Bearer ${accessToken}`
          return client(original)
        } catch {
          tokenStore.clear()
          localStorage.removeItem('wallet_rt')
          window.location.href = '/login'
        }
      } else {
        window.location.href = '/login'
      }
    }
    return Promise.reject(error)
  }
)

// In-memory token store — intentionally NOT localStorage (XSS protection)
export const tokenStore = (() => {
  let _token: string | null = null
  return {
    get: () => _token,
    set: (t: string) => { _token = t },
    clear: () => { _token = null },
  }
})()

export default client
