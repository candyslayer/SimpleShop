import request from '../request'

export const getCouponList = (params) => request({ url: '/api/admin/marketing/coupon/list', method: 'get', params })
export const getCouponInfo = (id) => request({ url: '/api/admin/marketing/coupon/info', method: 'post', params: { id } })
export const saveCoupon = (data) => request({ url: '/api/admin/marketing/coupon/save', method: 'post', data })
export const updateCouponStatus = (id, status) => request({ url: '/api/admin/marketing/coupon/update/status', method: 'post', params: { id, status } })
export const getCouponUserList = (params) => request({ url: '/api/admin/marketing/coupon/user/list', method: 'get', params })
export const sendCouponToUser = (couponId, uid) => request({ url: '/api/admin/marketing/coupon/user/receive', method: 'post', params: { couponId, uid } })
