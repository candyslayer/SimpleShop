import request from '../request'

// 系统配置 & 组合数据 & 通知模板
export const getConfigInfo = (params) => request({ url: '/api/admin/system/config/info', method: 'get', params })
export const saveConfigUniq = (key, value) => request({ url: '/api/admin/system/config/saveuniq', method: 'post', params: { key, value } })
export const getGroupList = (params) => request({ url: '/api/admin/system/group/list', method: 'get', params })
export const saveGroup = (data) => request({ url: '/api/admin/system/group/save', method: 'post', data })
export const deleteGroup = (id) => request({ url: '/api/admin/system/group/delete', method: 'get', params: { id } })
export const getNoticeList = (params) => request({ url: '/api/admin/system/notice/list', method: 'get', params })
export const saveNotice = (data) => request({ url: '/api/admin/system/notice/save', method: 'post', data })
export const deleteNotice = (id) => request({ url: '/api/admin/system/notice/delete', method: 'get', params: { id } })

// 微信 & 短信
export const getWechatTemplateList = (params) => request({ url: '/api/admin/wechat/template/list', method: 'get', params })
export const saveWechatTemplate = (data) => request({ url: '/api/admin/wechat/template/save', method: 'post', data })
export const deleteWechatTemplate = (id) => request({ url: `/api/admin/wechat/template/delete/${id}`, method: 'get' })
export const getWechatReplyList = (params) => request({ url: '/api/admin/wechat/keywords/reply/list', method: 'get', params })
export const saveWechatReply = (data) => request({ url: '/api/admin/wechat/keywords/reply/save', method: 'post', data })
export const deleteWechatReply = (id) => request({ url: '/api/admin/wechat/keywords/reply/delete', method: 'get', params: { id } })
export const sendSms = (phone) => request({ url: '/api/admin/sms/sendCode', method: 'post', params: { phone } })
export const getSmsRecords = (params) => request({ url: '/api/admin/sms/record/list', method: 'get', params })
