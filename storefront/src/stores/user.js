import { defineStore } from 'pinia'
import { getFrontToken, setFrontToken, clearFrontToken } from '@/utils/request'
import { loginPassword, loginMobile, logoutFront, getUserProfile, getCartCount } from '@/api/front'

export const useUserStore = defineStore('shopUser', {
  state: () => ({
    token: getFrontToken(),
    profile: null,
    cartCount: 0
  }),
  getters: {
    isLoggedIn: (state) => Boolean(state.token)
  },
  actions: {
    async loginByPassword(payload) {
      const res = await loginPassword(payload)
      const token = res?.token || res
      if (token) {
        this.token = token
        setFrontToken(token)
        await this.refreshUser()
      }
      return res
    },
    async loginByMobile(payload) {
      const res = await loginMobile(payload)
      const token = res?.token || res
      if (token) {
        this.token = token
        setFrontToken(token)
        await this.refreshUser()
      }
      return res
    },
    async refreshUser() {
      if (!this.token) return
      try {
        this.profile = await getUserProfile()
        const cnt = await getCartCount().catch(() => 0)
        this.cartCount = typeof cnt === 'number' ? cnt : (cnt?.count || 0)
      } catch {
        // handled by interceptor
      }
    },
    async refreshCartCount() {
      if (!this.token) {
        this.cartCount = 0
        return
      }
      const cnt = await getCartCount().catch(() => 0)
      this.cartCount = typeof cnt === 'number' ? cnt : (cnt?.count || 0)
    },
    async logout() {
      try {
        if (this.token) await logoutFront()
      } catch {
        // ignore
      } finally {
        this.token = ''
        this.profile = null
        this.cartCount = 0
        clearFrontToken()
      }
    }
  }
})
