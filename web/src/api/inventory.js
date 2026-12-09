import request from './request'
import { mockInventoryItems } from './mockData'

/**
 * 分页获取库存物料列表
 * @param {object} params { page, size, search }
 */
export async function getInventoryList(params) {
  try {
    return await request({
      url: '/api/inventory',
      method: 'get',
      params
    })
  } catch (error) {
    if (import.meta.env.VITE_USE_MOCK_FALLBACK === 'true') {
      let filtered = [...mockInventoryItems]
      if (params?.search) {
        const keyword = params.search.toLowerCase()
        filtered = filtered.filter(item =>
          item.name.toLowerCase().includes(keyword) ||
          item.sku.toLowerCase().includes(keyword)
        )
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

/**
 * 根据 ID 获取物料明细
 * @param {string} id
 */
export async function getInventoryItem(id) {
  try {
    return await request({
      url: `/api/inventory/${id}`,
      method: 'get'
    })
  } catch (error) {
    if (import.meta.env.VITE_USE_MOCK_FALLBACK === 'true') {
      return mockInventoryItems.find(item => item.id === id) || null
    }
    throw error
  }
}

/**
 * 创建新物料条目
 * @param {object} data { sku, name, quantity, unitPrice, deptId }
 */
export async function createInventoryItem(data) {
  try {
    return await request({
      url: '/api/inventory',
      method: 'post',
      data
    })
  } catch (error) {
    if (import.meta.env.VITE_USE_MOCK_FALLBACK === 'true') {
      const newItem = {
        ...data,
        id: 'inv-' + Math.random().toString(36).substring(2, 10),
        status: true,
        version: 1,
        createdAt: new Date().toISOString()
      }
      mockInventoryItems.unshift(newItem)
      return newItem
    }
    throw error
  }
}

/**
 * 更新物料条目
 * @param {string} id
 * @param {object} data { name, quantity, unitPrice, deptId, status, version }
 */
export async function updateInventoryItem(id, data) {
  try {
    return await request({
      url: `/api/inventory/${id}`,
      method: 'put',
      data
    })
  } catch (error) {
    if (import.meta.env.VITE_USE_MOCK_FALLBACK === 'true') {
      const index = mockInventoryItems.findIndex(item => item.id === id)
      if (index !== -1) {
        mockInventoryItems[index] = {
          ...mockInventoryItems[index],
          ...data,
          version: (mockInventoryItems[index].version || 1) + 1
        }
        return mockInventoryItems[index]
      }
    }
    throw error
  }
}

/**
 * 删除物料条目
 * @param {string} id
 */
export async function deleteInventoryItem(id) {
  try {
    return await request({
      url: `/api/inventory/${id}`,
      method: 'delete'
    })
  } catch (error) {
    if (import.meta.env.VITE_USE_MOCK_FALLBACK === 'true') {
      const index = mockInventoryItems.findIndex(item => item.id === id)
      if (index !== -1) {
        mockInventoryItems.splice(index, 1)
      }
      return 'OK'
    }
    throw error
  }
}
