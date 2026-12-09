import request from './request'
import { mockAuditLogs } from './mockData'

/**
 * 分页获取审计操作日志
 * @param {object} params { page, size, method, endpoint, userId, startTime, endTime }
 */
export async function getAuditLogs(params) {
  try {
    return await request({
      url: '/api/audit-logs',
      method: 'get',
      params
    })
  } catch (error) {
    if (import.meta.env.VITE_USE_MOCK_FALLBACK === 'true') {
      let filtered = [...mockAuditLogs]
      if (params?.method) {
        filtered = filtered.filter(l => l.method === params.method)
      }
      if (params?.endpoint) {
        const kw = params.endpoint.toLowerCase()
        filtered = filtered.filter(l => l.endpoint?.toLowerCase().includes(kw))
      }
      if (params?.result !== undefined && params?.result !== null && params?.result !== '') {
        filtered = filtered.filter(l => l.result === Number(params.result))
      }
      if (params?.traceId) {
        const traceKw = params.traceId.toLowerCase()
        filtered = filtered.filter(l => l.traceId?.toLowerCase().includes(traceKw))
      }
      if (params?.ip) {
        filtered = filtered.filter(l => l.ip?.includes(params.ip))
      }
      if (params?.startTime) {
        const start = new Date(params.startTime).getTime()
        filtered = filtered.filter(l => new Date(l.createdAt).getTime() >= start)
      }
      if (params?.endTime) {
        const end = new Date(params.endTime).getTime()
        filtered = filtered.filter(l => new Date(l.createdAt).getTime() <= end)
      }
      return {
        items: filtered,
        total: filtered.length,
        pageNumber: params?.page || 1,
        pageSize: params?.size || 20
      }
    }
    throw error
  }
}

