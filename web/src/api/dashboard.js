import request from './request'
import { mockUsers, mockDepartments, mockRoles, mockTenants, mockInventoryItems } from './mockData'

/**
 * 静默请求：不触发全局错误提示，失败直接返回 null
 */
function silentRequest(config) {
  return request({ ...config, _silent: true }).catch(() => null)
}

/**
 * 获取首页概览统计指标
 * 聚合各模块真实数据，接口不可用时降级为 mock 数据
 */
export async function getDashboardStats() {
  const [usersRes, deptsRes, rolesRes, invRes] = await Promise.allSettled([
    silentRequest({ url: '/api/users', method: 'get', params: { page: 1, size: 1 } }),
    silentRequest({ url: '/api/depts/tree', method: 'get' }),
    silentRequest({ url: '/api/roles', method: 'get' }),
    silentRequest({ url: '/api/inventory', method: 'get', params: { page: 1, size: 1 } })
  ])

  const userTotal = usersRes.status === 'fulfilled' && usersRes.value?.total !== undefined
    ? usersRes.value.total
    : mockUsers.length
  const deptTotal = deptsRes.status === 'fulfilled' && Array.isArray(deptsRes.value)
    ? deptsRes.value.length
    : mockDepartments.length
  const roleTotal = rolesRes.status === 'fulfilled' && Array.isArray(rolesRes.value)
    ? rolesRes.value.length
    : mockRoles.length
  const invTotal = invRes.status === 'fulfilled' && invRes.value?.total !== undefined
    ? invRes.value.total
    : mockInventoryItems.length

  return {
    userCount: userTotal,
    deptCount: deptTotal,
    roleCount: roleTotal,
    inventoryCount: invTotal,
    tenantCount: mockTenants.length,
    todayRequests: 48920,
    systemUptime: '99.99%',
    avgResponseMs: 25
  }
}

/**
 * 获取访问和吞吐量趋势
 */
export async function getVisitTrend() {
  return {
    dates: ['周一', '周二', '周三', '周四', '周五', '周六', '周日'],
    pv: [3200, 4800, 4200, 6800, 7900, 5100, 6200],
    apiCalls: [18000, 24000, 29000, 36000, 48000, 22000, 31000]
  }
}

/**
 * 获取操作日志与模块分布
 */
export async function getAuditDistribution() {
  return [
    { value: 35, name: '用户管理 / Users' },
    { value: 25, name: '物料库存 / Inventory' },
    { value: 20, name: '组织权限 / Perms' },
    { value: 12, name: '认证授权 / Auth' },
    { value: 8, name: '租户调度 / Tenant' }
  ]
}

