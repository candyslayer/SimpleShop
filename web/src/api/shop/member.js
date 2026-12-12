import request from '../request'

// 会员管理
export const getMemberList = (params) => request({ url: '/api/admin/user/list', method: 'get', params })
export const getMemberInfo = (id) => request({ url: '/api/admin/user/info', method: 'get', params: { id } })
export const updateMember = (id, data) => request({ url: '/api/admin/user/update', method: 'post', params: { id }, data })
export const setMemberGroup = (id, groupId) => request({ url: '/api/admin/user/group', method: 'post', params: { id, groupId } })
export const setMemberTag = (id, tagId) => request({ url: '/api/admin/user/tag', method: 'post', params: { id, tagId } })
export const setMemberLevel = (userId, levelId) => request({ url: '/api/admin/user/level/level', method: 'post', params: { userId, levelId } })
export const operateMemberFunds = (params) => request({ url: '/api/admin/user/operate/founds', method: 'get', params })
export const getMemberBills = (params) => request({ url: '/api/admin/user/infobycondition', method: 'get', params })
export const getMemberTopDetail = (userId) => request({ url: '/api/admin/user/topdetail', method: 'get', params: { userId } })

// 分组 / 标签 / 等级
export const getUserGroupList = (params) => request({ url: '/api/admin/user/group/list', method: 'get', params })
export const saveUserGroup = (data) => request({ url: '/api/admin/user/group/save', method: 'post', data })
export const updateUserGroup = (id, data) => request({ url: '/api/admin/user/group/update', method: 'post', params: { id }, data })
export const deleteUserGroup = (id) => request({ url: '/api/admin/user/group/delete', method: 'get', params: { id } })

export const getUserTagList = (params) => request({ url: '/api/admin/user/tag/list', method: 'get', params })
export const saveUserTag = (data) => request({ url: '/api/admin/user/tag/save', method: 'post', data })
export const updateUserTag = (id, data) => request({ url: '/api/admin/user/tag/update', method: 'post', params: { id }, data })
export const deleteUserTag = (id) => request({ url: '/api/admin/user/tag/delete', method: 'get', params: { id } })

export const getSystemLevelList = (params) => request({ url: '/api/admin/system/user/level/list', method: 'get', params })
export const saveSystemLevel = (data) => request({ url: '/api/admin/system/user/level/save', method: 'post', data })
export const deleteSystemLevel = (id) => request({ url: '/api/admin/system/user/level/delete', method: 'get', params: { id } })
export const setSystemLevelUse = (id, isShow) => request({ url: '/api/admin/system/user/level/use', method: 'get', params: { id, isShow } })

// 财务管理
export const getRechargeLogList = (params) => request({ url: '/api/admin/user/topUpLog/list', method: 'get', params })
export const deleteRechargeLog = (id) => request({ url: '/api/admin/user/topUpLog/delete', method: 'get', params: { id } })
export const getRechargeBalance = () => request({ url: '/api/admin/user/topUpLog/balance', method: 'post' })
export const getExtractApplyList = (params) => request({ url: '/api/admin/finance/apply/list', method: 'get', params })
export const updateExtractApply = (data) => request({ url: '/api/admin/finance/apply/update', method: 'post', data })
export const getExtractBalance = () => request({ url: '/api/admin/finance/apply/balance', method: 'post' })
export const getFundsMonitorList = (params) => request({ url: '/api/admin/finance/founds/monitor/list', method: 'get', params })

// 分销管理
export const getRetailList = (params) => request({ url: '/api/admin/store/retail/list', method: 'get', params })
export const getRetailStatistics = (params) => request({ url: '/api/admin/store/retail/statistics', method: 'get', params })
export const getRetailConfig = () => request({ url: '/api/admin/store/retail/spread/manage/get', method: 'get' })
export const setRetailConfig = (data) => request({ url: '/api/admin/store/retail/spread/manage/set', method: 'post', data })
export const getRetailSpreadUsers = (data) => request({ url: '/api/admin/store/retail/spread/userlist', method: 'post', data })
export const getRetailSpreadOrders = (data) => request({ url: '/api/admin/store/retail/spread/orderlist', method: 'post', data })
export const saveSpreadRelation = (params) => request({ url: '/api/admin/store/retail/spread/save', method: 'get', params })
export const cleanSpreadRelation = (id) => request({ url: `/api/admin/store/retail/spread/clean/${id}`, method: 'get' })
