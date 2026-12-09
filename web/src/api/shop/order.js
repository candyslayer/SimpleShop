import request from '../request'

// 订单管理
export const getOrderList = (params) => request({ url: '/api/admin/store/order/list', method: 'get', params })
export const getOrderInfo = (id) => request({ url: '/api/admin/store/order/info', method: 'get', params: { id } })
export const updateOrder = (id, data) => request({ url: '/api/admin/store/order/update', method: 'post', params: { id }, data })
export const deleteOrder = (id) => request({ url: '/api/admin/store/order/delete', method: 'get', params: { id } })
export const sendOrder = (params) => request({ url: '/api/admin/store/order/send', method: 'get', params })
export const markOrder = (id, mark) => request({ url: '/api/admin/store/order/mark', method: 'post', params: { id, mark } })
export const getOrderLogistics = (id) => request({ url: '/api/admin/store/order/getLogisticsInfo', method: 'get', params: { id } })
export const refundOrder = (params) => request({ url: '/api/admin/store/order/refund', method: 'get', params })
export const refuseRefund = (params) => request({ url: '/api/admin/store/order/refund/refuse', method: 'get', params })
export const getOrderStatusList = (params) => request({ url: '/api/admin/store/order/status/list', method: 'get', params })

// 首页统计
export const getHomeSales = () => request({ url: '/api/admin/statistics/home/sales', method: 'get' })
export const getHomeOrder = () => request({ url: '/api/admin/statistics/home/order', method: 'get' })
export const getHomeUser = () => request({ url: '/api/admin/statistics/home/user', method: 'get' })
export const getHomeViews = () => request({ url: '/api/admin/statistics/home/views', method: 'get' })
export const getHomeOrderChart = (range = 'month') => {
  const url = range === 'week'
    ? '/api/admin/statistics/home/chart/order/week'
    : range === 'year'
      ? '/api/admin/statistics/home/chart/order/year'
      : '/api/admin/statistics/home/chart/order'
  return request({ url, method: 'get' })
}
export const getHomeUserChart = () => request({ url: '/api/admin/statistics/home/chart/user', method: 'get' })
export const getHomeUserBuyChart = () => request({ url: '/api/admin/statistics/home/chart/user/buy', method: 'get' })
