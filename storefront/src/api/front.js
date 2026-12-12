import request from '@/utils/request'

// 首页与商品
export const getHomeIndex = () => request({ url: '/api/front/index', method: 'get' })
export const getGroomList = (type, params) => request({ url: `/api/front/groom/list/${type}`, method: 'get', params })
export const getHotKeywords = () => request({ url: '/api/front/search/keyword', method: 'get' })
export const getCategoryTree = () => request({ url: '/api/front/category', method: 'get' })
export const getProducts = (params) => request({ url: '/api/front/products', method: 'get', params })
export const getHotProducts = (params) => request({ url: '/api/front/product/hot', method: 'get', params })
export const getProductDetail = (id) => request({ url: `/api/front/product/detail/${id}`, method: 'get' })
export const getReplySummary = (id) => request({ url: `/api/front/reply/config/${id}`, method: 'get' })
export const getReplyList = (id, params) => request({ url: `/api/front/reply/list/${id}`, method: 'get', params })

// 购物车
export const getCartList = (params) => request({ url: '/api/front/cart/list', method: 'get', params })
export const getCartCount = (numType = false) => request({ url: '/api/front/cart/count', method: 'get', params: { numType } })
export const addToCart = (params) => request({ url: '/api/front/cart/save', method: 'post', params })
export const updateCartNum = (id, number) => request({ url: '/api/front/cart/num', method: 'post', params: { id, number } })
export const deleteCart = (ids) => request({ url: '/api/front/cart/delete', method: 'post', params: { ids } })

// 收藏
export const getCollectList = (params) => request({ url: '/api/front/collect/user', method: 'get', params })
export const addCollect = (data) => request({ url: '/api/front/collect/add', method: 'post', data })
export const delCollect = (data) => request({ url: '/api/front/collect/del', method: 'post', data })

// 认证与用户
export const sendSmsCode = (phone) => request({ url: '/api/front/sendCode', method: 'post', params: { phone } })
export const loginPassword = (data) => request({ url: '/api/front/login', method: 'post', data })
export const loginMobile = (data) => request({ url: '/api/front/login/mobile', method: 'post', data })
export const logoutFront = () => request({ url: '/api/front/logout', method: 'get' })
export const resetPassword = (data) => request({ url: '/api/front/register/reset', method: 'post', data })
export const getUserProfile = () => request({ url: '/api/front/user', method: 'get' })
export const updateUserProfile = (data) => request({ url: '/api/front/user/edit', method: 'post', data })
export const bindPhone = (data) => request({ url: '/api/front/binding', method: 'post', data })
export const getUserBalance = () => request({ url: '/api/front/user/balance', method: 'get' })
export const getUserLevels = () => request({ url: '/api/front/user/level/grade', method: 'get' })
export const getIntegralList = (params) => request({ url: '/api/front/integral/list', method: 'get', params })
export const getExpList = (params) => request({ url: '/api/front/user/expList', method: 'get', params })

// 地址
export const getAddressList = (params) => request({ url: '/api/front/address/list', method: 'get', params })
export const getAddressDetail = (id) => request({ url: `/api/front/address/detail/${id}`, method: 'get' })
export const setDefaultAddress = (id) => request({ url: '/api/front/address/default/set', method: 'post', data: { id } })
export const saveAddress = (data) => request({ url: '/api/front/address/edit', method: 'post', data })
export const deleteAddress = (id) => request({ url: '/api/front/address/del', method: 'post', data: { id } })

// 订单与售后
export const confirmOrder = (cartIds, isNew = false) => request({ url: '/api/front/order/confirm', method: 'post', params: { cartIds, isNew } })
export const computedOrder = (key, data) => request({ url: `/api/front/order/computed/${key}`, method: 'post', data })
export const createOrder = (key, data) => request({ url: `/api/front/order/create/${key}`, method: 'post', data })
export const payOrder = (data) => request({ url: '/api/front/order/pay', method: 'post', data })
export const getOrderData = () => request({ url: '/api/front/order/data', method: 'get' })
export const getOrderList = (params) => request({ url: '/api/front/order/list', method: 'get', params })
export const getOrderDetail = (orderId) => request({ url: `/api/front/order/detail/${orderId}`, method: 'get' })
export const getOrderExpress = (orderId) => request({ url: `/api/front/order/express/${orderId}`, method: 'get' })
export const cancelOrder = (id) => request({ url: '/api/front/order/cancel', method: 'post', params: { id } })
export const deleteOrder = (id) => request({ url: '/api/front/order/del', method: 'post', params: { id } })
export const takeOrder = (id) => request({ url: '/api/front/order/take', method: 'post', params: { id } })
export const commentOrder = (data) => request({ url: '/api/front/order/comment', method: 'post', data })
export const getRefundReasons = () => request({ url: '/api/front/order/refund/reason', method: 'get' })
export const applyRefund = (data) => request({ url: '/api/front/order/refund', method: 'post', data })
export const againOrder = (data) => request({ url: '/api/front/order/again', method: 'post', data })

// 优惠券
export const getCouponCenter = (params) => request({ url: '/api/front/coupons', method: 'get', params })
export const getOrderCoupons = (cartId) => request({ url: '/api/front/coupons/order', method: 'get', params: { cartId } })
export const getMyCoupons = (params) => request({ url: '/api/front/coupon/list', method: 'get', params })
export const receiveCoupon = (couponId) => request({ url: '/api/front/coupon/receive', method: 'post', data: { couponId } })

// 签到 / 充值 / 分销
export const getSignConfig = () => request({ url: '/api/front/user/sign/config', method: 'get' })
export const getSignSummary = () => request({ url: '/api/front/user/sign/get', method: 'get' })
export const doSign = () => request({ url: '/api/front/user/sign/integral', method: 'get' })
export const getSignList = (params) => request({ url: '/api/front/user/sign/list', method: 'get', params })

export const getRechargeIndex = () => request({ url: '/api/front/recharge/index', method: 'get' })
export const rechargeBalance = (data) => request({ url: '/api/front/recharge/wechat', method: 'post', data })
export const transferBrokerage = (price) => request({ url: '/api/front/recharge/transferIn', method: 'post', params: { price } })

export const getCommissionSummary = () => request({ url: '/api/front/commission', method: 'get' })
export const getSpreadPeople = (params) => request({ url: '/api/front/spread/people', method: 'get', params })
export const getSpreadOrders = (params) => request({ url: '/api/front/spread/order', method: 'get', params })
export const getSpreadCommission = (type, params) => request({ url: `/api/front/spread/commission/${type}`, method: 'get', params })
export const getBrokerageRank = (params) => request({ url: '/api/front/brokerage_rank', method: 'get', params })
export const getSpreadRank = (params) => request({ url: '/api/front/rank', method: 'get', params })
export const getExtractBank = () => request({ url: '/api/front/extract/bank', method: 'get' })
export const applyExtractCash = (data) => request({ url: '/api/front/extract/cash', method: 'post', data })
export const getSpreadBanners = () => request({ url: '/api/front/user/spread/banner', method: 'get' })

// 资讯 / 门店 / 城市 / 客服 / 微信
export const getArticleCategories = () => request({ url: '/api/front/article/category/list', method: 'get' })
export const getArticleList = (cid, params) => request({ url: `/api/front/article/list/${cid}`, method: 'get', params })
export const getArticleHot = () => request({ url: '/api/front/article/hot/list', method: 'get' })
export const getArticleInfo = (id) => request({ url: '/api/front/article/info', method: 'get', params: { id } })
export const getStoreList = (params) => request({ url: '/api/front/store/list', method: 'post', params })
export const getCityList = () => request({ url: '/api/front/city/list', method: 'get' })
export const getQrCode = (data) => request({ url: '/api/front/qrcode/get', method: 'post', data })
export const getWechatAuthUrl = (redirectUri) => request({ url: '/api/front/wechat/authorize/get', method: 'get', params: { redirectUri } })
export const getServiceList = () => request({ url: '/api/front/user/service/lst', method: 'get' })
export const getServiceRecord = (toUid, params) => request({ url: `/api/front/user/service/record/${toUid}`, method: 'get', params })
export const uploadFrontImage = (formData) => request({ url: '/api/front/user/upload/image', method: 'post', data: formData, headers: { 'Content-Type': 'multipart/form-data' } })
