import request from '../request'

// 文章管理
export const getArticleList = (params) => request({ url: '/api/admin/article/list', method: 'get', params })
export const getArticleInfo = (id) => request({ url: '/api/admin/article/info', method: 'get', params: { id } })
export const saveArticle = (data) => request({ url: '/api/admin/article/save', method: 'post', data })
export const deleteArticle = (id) => request({ url: '/api/admin/article/delete', method: 'get', params: { id } })

// 提货点 & 核销
export const getStoreList = (params) => request({ url: '/api/admin/system/store/list', method: 'get', params })
export const saveStore = (data) => request({ url: '/api/admin/system/store/save', method: 'post', data })
export const deleteStore = (id) => request({ url: '/api/admin/system/store/delete', method: 'get', params: { id } })
export const updateStoreStatus = (id, status) => request({ url: '/api/admin/system/store/update/status', method: 'get', params: { id, status } })
export const getStoreCount = () => request({ url: '/api/admin/system/store/getCount', method: 'get' })
export const getStoreStaffList = (params) => request({ url: '/api/admin/system/store/staff/list', method: 'get', params })
export const saveStoreStaff = (data) => request({ url: '/api/admin/system/store/staff/save', method: 'post', data })
export const deleteStoreStaff = (id) => request({ url: '/api/admin/system/store/staff/delete', method: 'get', params: { id } })
export const updateStoreStaffStatus = (id, status) => request({ url: '/api/admin/system/store/staff/update/status', method: 'get', params: { id, status } })
export const getStoreOrderList = (params) => request({ url: '/api/admin/system/store/order/list', method: 'post', params })

// 物流公司 & 运费模板
export const getExpressList = (params) => request({ url: '/api/admin/express/list', method: 'get', params })
export const saveExpress = (data) => request({ url: '/api/admin/express/save', method: 'post', data })
export const deleteExpress = (id) => request({ url: '/api/admin/express/delete', method: 'get', params: { id } })
export const getShippingTemplates = (params) => request({ url: '/api/admin/express/shipping/templates/list', method: 'get', params })
export const saveShippingTemplate = (data) => request({ url: '/api/admin/express/shipping/templates/save', method: 'post', data })
export const deleteShippingTemplate = (id) => request({ url: '/api/admin/express/shipping/templates/delete', method: 'get', params: { id } })
export const getShippingRegionList = (tempId) => request({ url: '/api/admin/express/shipping/region/list', method: 'get', params: { tempId } })
export const getShippingFreeList = (tempId) => request({ url: '/api/admin/express/shipping/free/list', method: 'get', params: { tempId } })
export const getCityTree = () => request({ url: '/api/admin/system/city/list/tree', method: 'get' })

// 附件与上传
export const getAttachmentList = (params) => request({ url: '/api/admin/system/attachment/list', method: 'get', params })
export const deleteAttachments = (ids) => request({ url: `/api/admin/system/attachment/delete/${ids}`, method: 'get' })
export const uploadAdminImage = (formData) => request({ url: '/api/admin/upload/image', method: 'post', data: formData, headers: { 'Content-Type': 'multipart/form-data' } })

// 客服
export const getServiceStaffList = (params) => request({ url: '/api/admin/store-service/list', method: 'get', params })
export const saveServiceStaff = (data) => request({ url: '/api/admin/store-service/save', method: 'post', data })
export const deleteServiceStaff = (id) => request({ url: '/api/admin/store-service/delete', method: 'get', params: { id } })
