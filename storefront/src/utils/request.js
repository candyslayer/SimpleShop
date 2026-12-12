import axios from 'axios'
import { message } from 'ant-design-vue'

const TOKEN_KEY = 'shop_front_token'

export const getFrontToken = () => localStorage.getItem(TOKEN_KEY) || ''
export const setFrontToken = (t) => localStorage.setItem(TOKEN_KEY, t)
export const clearFrontToken = () => localStorage.removeItem(TOKEN_KEY)

const rawBaseURL = import.meta.env.VITE_API_BASE_URL || ''
const service = axios.create({
  baseURL: rawBaseURL === '/api' ? '' : rawBaseURL,
  timeout: 15000,
  headers: { 'Content-Type': 'application/json;charset=utf-8' }
})

service.interceptors.request.use((config) => {
  const token = getFrontToken()
  if (token) {
    config.headers['Authorization'] = `Bearer ${token}`
  }
  return config
})

service.interceptors.response.use(
  (response) => {
    const res = response.data
    if (res && typeof res === 'object' && 'code' in res) {
      if (res.code === 0 || res.code === 200) {
        return res.data !== undefined ? res.data : res
      }
      const msg = res.message || '请求失败'
      message.error(msg)
      return Promise.reject(new Error(msg))
    }
    return res
  },
  (error) => {
    if (error.response?.status === 401) {
      clearFrontToken()
      if (!location.pathname.startsWith('/login')) {
        location.href = `/login?redirect=${encodeURIComponent(location.pathname + location.search)}`
      }
    } else {
      const msg = error.response?.data?.message || error.message || '网络异常'
      message.error(msg)
    }
    return Promise.reject(error)
  }
)

export default service
