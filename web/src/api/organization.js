import request from './request'
import { mockOrganizations } from './mockData'

/**
 * 获取组织列表
 */
export async function getOrganizationList(params) {
  try {
    const list = await request({
      url: '/api/organizations',
      method: 'get'
    })
    if (params?.search && Array.isArray(list)) {
      const keyword = params.search.toLowerCase()
      return list.filter(o =>
        o.name.toLowerCase().includes(keyword) ||
        o.code.toLowerCase().includes(keyword)
      )
    }
    return list
  } catch (error) {
    if (import.meta.env.VITE_USE_MOCK_FALLBACK === 'true') {
      let filtered = [...mockOrganizations]
      if (params?.search) {
        const keyword = params.search.toLowerCase()
        filtered = filtered.filter(o =>
          o.name.toLowerCase().includes(keyword) ||
          o.code.toLowerCase().includes(keyword)
        )
      }
      return filtered
    }
    throw error
  }
}

/**
 * 新增组织
 */
export async function createOrganization(data) {
  try {
    return await request({
      url: '/api/organizations',
      method: 'post',
      data
    })
  } catch (error) {
    if (import.meta.env.VITE_USE_MOCK_FALLBACK === 'true') {
      const newOrg = {
        ...data,
        id: 'org-' + Math.random().toString(36).substring(2, 10),
        version: 1
      }
      mockOrganizations.push(newOrg)
      return newOrg
    }
    throw error
  }
}

/**
 * 编辑组织
 */
export async function updateOrganization(id, data) {
  try {
    return await request({
      url: `/api/organizations/${id}`,
      method: 'put',
      data
    })
  } catch (error) {
    if (import.meta.env.VITE_USE_MOCK_FALLBACK === 'true') {
      const idx = mockOrganizations.findIndex(o => o.id === id)
      if (idx !== -1) {
        mockOrganizations[idx] = { ...mockOrganizations[idx], ...data }
        return mockOrganizations[idx]
      }
    }
    throw error
  }
}

/**
 * 删除组织
 */
export async function deleteOrganization(id) {
  try {
    return await request({
      url: `/api/organizations/${id}`,
      method: 'delete'
    })
  } catch (error) {
    if (import.meta.env.VITE_USE_MOCK_FALLBACK === 'true') {
      const idx = mockOrganizations.findIndex(o => o.id === id)
      if (idx !== -1) {
        mockOrganizations.splice(idx, 1)
      }
      return 'OK'
    }
    throw error
  }
}
