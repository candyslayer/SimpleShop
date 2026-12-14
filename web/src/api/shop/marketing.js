import request from '../request'

export const getCouponList = (params) => request({ url: '/api/admin/marketing/coupon/list', method: 'get', params })
export const getCouponInfo = (id) => request({ url: '/api/admin/marketing/coupon/info', method: 'post', params: { id } })
export const saveCoupon = (data) => request({ url: '/api/admin/marketing/coupon/save', method: 'post', data })
export const updateCouponStatus = (id, status) => request({ url: '/api/admin/marketing/coupon/update/status', method: 'post', params: { id, status } })
export const getCouponUserList = (params) => request({ url: '/api/admin/marketing/coupon/user/list', method: 'get', params })
export const sendCouponToUser = (couponId, uid) => request({ url: '/api/admin/marketing/coupon/user/receive', method: 'post', params: { couponId, uid } })

// 秒杀管理
export const getSeckillSlots = (params) => request({ url: '/api/admin/store/seckill/manger/list', method: 'get', params })
export const saveSeckillSlot = (data) => request({ url: '/api/admin/store/seckill/manger/save', method: 'post', data })
export const deleteSeckillSlot = (id) => request({ url: '/api/admin/store/seckill/manger/delete', method: 'get', params: { id } })
export const getSeckillList = (params) => request({ url: '/api/admin/store/seckill/list', method: 'get', params })
export const saveSeckill = (data) => request({ url: '/api/admin/store/seckill/save', method: 'post', data })
export const deleteSeckill = (id) => request({ url: '/api/admin/store/seckill/delete', method: 'get', params: { id } })

// 拼团管理
export const getCombinationList = (params) => request({ url: '/api/admin/store/combination/list', method: 'get', params })
export const getCombinationPinkList = (params) => request({ url: '/api/admin/store/combination/pink/list', method: 'get', params })
export const saveCombination = (data) => request({ url: '/api/admin/store/combination/save', method: 'post', data })
export const deleteCombination = (id) => request({ url: '/api/admin/store/combination/delete', method: 'get', params: { id } })

// 砍价管理
export const getBargainList = (params) => request({ url: '/api/admin/store/bargain/list', method: 'get', params })
export const saveBargain = (data) => request({ url: '/api/admin/store/bargain/save', method: 'post', data })
export const deleteBargain = (id) => request({ url: '/api/admin/store/bargain/delete', method: 'get', params: { id } })
