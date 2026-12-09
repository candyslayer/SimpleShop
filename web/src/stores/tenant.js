import { defineStore } from 'pinia'
import { getCurrentTenant } from '@/api/tenant'
import { getTenantCode, setTenantCode } from '@/utils/token'

export const useTenantStore = defineStore('tenant', {
  state: () => ({
    currentTenantCode: getTenantCode() || 'default',
    currentTenantInfo: null,
    tenantList: [
      { code: 'default', name: '默认租户 (Default)', status: true }
    ],
    loading: false
  }),

  getters: {
    currentTenant: state => {
      if (state.currentTenantInfo && state.currentTenantInfo.code === state.currentTenantCode) {
        return state.currentTenantInfo
      }
      return state.tenantList.find(t => t.code === state.currentTenantCode) || {
        code: state.currentTenantCode,
        name: `租户 (${state.currentTenantCode})`
      }
    }
  },

  actions: {
    async fetchTenantList() {
      try {
        this.loading = true
        const tenant = await getCurrentTenant()
        if (tenant && tenant.code) {
          this.currentTenantInfo = tenant
          this.currentTenantCode = tenant.code
          this.tenantList = [tenant]
        }
      } catch (error) {
        console.warn('获取当前租户信息失败:', error)
      } finally {
        this.loading = false
      }
    },

    setTenant(tenantCode) {
      this.currentTenantCode = tenantCode
      setTenantCode(tenantCode)
    }
  }
})
