import request from './request'

/**
 * 获取当前登录租户信息（严格租户隔离，仅返回当前租户自身信息）
 */
export function getCurrentTenant() {
  return request({
    url: '/api/tenants/current',
    method: 'get'
  })
}

/**
 * 运维人员网页一键开通新租户（需服务端 TenantProvisioning:ApiKey 校验）
 * @param {object} data { name, code, adminUsername, adminNickname, adminPassword, expireTime }
 * @param {string} provisioningKey 运维开通密钥
 */
export function provisionTenant(data, provisioningKey) {
  return request({
    url: '/api/tenants/provision',
    method: 'post',
    data,
    headers: {
      'X-Provisioning-Key': provisioningKey
    }
  })
}
