import request from '../request'

// 分类管理
export const getCategoryList = (params) => request({ url: '/api/admin/category/list', method: 'get', params })
export const getCategoryTree = (params) => request({ url: '/api/admin/category/list/tree', method: 'get', params })
export const saveCategory = (params) => request({ url: '/api/admin/category/save', method: 'post', params })
export const updateCategory = (params) => request({ url: '/api/admin/category/update', method: 'post', params })
export const deleteCategory = (id) => request({ url: '/api/admin/category/delete', method: 'get', params: { id } })

// 商品管理
export const getProductList = (params) => request({ url: '/api/admin/store/product/list', method: 'get', params })
export const getProductHeaders = () => request({ url: '/api/admin/store/product/tabs/headers', method: 'get' })
export const getProductInfo = (id) => request({ url: `/api/admin/store/product/info/${id}`, method: 'get' })
export const saveProduct = (data) => request({ url: '/api/admin/store/product/save', method: 'post', data })
export const updateProduct = (data) => request({ url: '/api/admin/store/product/update', method: 'post', data })
export const deleteProduct = (id) => request({ url: `/api/admin/store/product/delete/${id}`, method: 'get' })
export const putOnShell = (id) => request({ url: `/api/admin/store/product/putOnShell/${id}`, method: 'get' })
export const offShell = (id) => request({ url: `/api/admin/store/product/offShell/${id}`, method: 'get' })
export const updateProductStock = (params) => request({ url: '/api/admin/store/product/stock', method: 'get', params })
export const updateProductFicti = (id, num) => request({ url: `/api/admin/store/product/ficti/${id}/${num}`, method: 'get' })
export const importProduct = (url) => request({ url: '/api/admin/store/product/importProduct', method: 'post', params: { url } })
export const exportProductsCsv = () => request({ url: '/api/admin/export/excel/product', method: 'get', responseType: 'blob' })

// 规格模板
export const getRuleList = (params) => request({ url: '/api/admin/store/product/rule/list', method: 'get', params })
export const saveRule = (data) => request({ url: '/api/admin/store/product/rule/save', method: 'post', data })
export const updateRule = (data) => request({ url: '/api/admin/store/product/rule/update', method: 'post', data })
export const deleteRules = (ids) => request({ url: `/api/admin/store/product/rule/delete/${ids}`, method: 'get' })

// 商品评论
export const getReplyList = (params) => request({ url: '/api/admin/store/product/reply/list', method: 'get', params })
export const saveReply = (data) => request({ url: '/api/admin/store/product/reply/save', method: 'post', data })
export const commentReply = (data) => request({ url: '/api/admin/store/product/reply/comment', method: 'post', data })
export const deleteReply = (id) => request({ url: `/api/admin/store/product/reply/delete/${id}`, method: 'get' })
