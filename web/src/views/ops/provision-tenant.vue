<template>
  <div class="ops-provision-container">
    <a-card class="ops-card" :bordered="false">
      <div class="ops-header">
        <CloudServerOutlined class="ops-logo" />
        <div>
          <h2>Aether.Admin 运维租户开通台</h2>
          <p>仅供开发与运维人员使用 · 需验证服务端配置的运维开通密钥 (TenantProvisioning:ApiKey)</p>
        </div>
      </div>

      <a-alert
        v-if="provisionedResult"
        type="success"
        show-icon
        style="margin-bottom: 20px;"
        :message="`新租户「${provisionedResult.name}」开通成功`"
      >
        <template #description>
          <div>
            已自动完成根组织、根部门、管理员角色及全量权限初始化。可将以下凭据交付客户登录：
            <div style="margin-top: 8px; display: flex; gap: 12px; align-items: center; flex-wrap: wrap;">
              <span>租户编码：<a-tag color="blue">{{ provisionedResult.code }}</a-tag></span>
              <span>初始管理员：<a-tag color="green">{{ provisionedResult.adminUsername }}</a-tag></span>
              <a-button type="link" size="small" @click="goToLogin(provisionedResult.code)">
                前往登录页 →
              </a-button>
            </div>
          </div>
        </template>
      </a-alert>

      <a-form
        ref="formRef"
        :model="formState"
        :rules="rules"
        layout="vertical"
      >
        <a-form-item label="运维开通密钥 (X-Provisioning-Key)" name="provisioningKey">
          <a-input-password
            v-model:value="formState.provisioningKey"
            placeholder="请输入服务端配置的 TenantProvisioning:ApiKey（至少 16 位）"
          />
        </a-form-item>

        <a-divider style="margin: 12px 0 16px;" />

        <a-row :gutter="16">
          <a-col :xs="24" :sm="12">
            <a-form-item label="企业租户名称" name="name">
              <a-input v-model:value="formState.name" placeholder="如：华东区域子公司" />
            </a-form-item>
          </a-col>
          <a-col :xs="24" :sm="12">
            <a-form-item label="租户唯一编码 (Tenant Code)" name="code">
              <a-input v-model:value="formState.code" placeholder="字母/数字/下划线/短横线，如 tenant_east" />
            </a-form-item>
          </a-col>
        </a-row>

        <a-row :gutter="16">
          <a-col :xs="24" :sm="12">
            <a-form-item label="初始管理员账号" name="adminUsername">
              <a-input v-model:value="formState.adminUsername" placeholder="默认 admin" />
            </a-form-item>
          </a-col>
          <a-col :xs="24" :sm="12">
            <a-form-item label="初始管理员昵称" name="adminNickname">
              <a-input v-model:value="formState.adminNickname" placeholder="默认 Administrator" />
            </a-form-item>
          </a-col>
        </a-row>

        <a-row :gutter="16">
          <a-col :xs="24" :sm="12">
            <a-form-item label="初始管理员密码" name="adminPassword">
              <a-input-password v-model:value="formState.adminPassword" placeholder="请输入 12-256 位高强度密码" />
            </a-form-item>
          </a-col>
          <a-col :xs="24" :sm="12">
            <a-form-item label="有效期截止（可选，留空为长期有效）" name="expireTime">
              <a-date-picker
                v-model:value="formState.expireTime"
                style="width: 100%"
                placeholder="请选择有效期截止日期"
              />
            </a-form-item>
          </a-col>
        </a-row>

        <a-form-item style="margin-top: 8px; margin-bottom: 0;">
          <a-space>
            <a-button type="primary" :loading="submitLoading" @click="handleSubmit">
              一键开通新租户
            </a-button>
            <a-button @click="router.push('/login')">返回登录</a-button>
          </a-space>
        </a-form-item>
      </a-form>
    </a-card>
  </div>
</template>

<script setup>
import { ref, reactive } from 'vue'
import { useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { CloudServerOutlined } from '@ant-design/icons-vue'
import { provisionTenant } from '@/api/tenant'
import { useTenantStore } from '@/stores/tenant'

const router = useRouter()
const tenantStore = useTenantStore()

const formRef = ref(null)
const submitLoading = ref(false)
const provisionedResult = ref(null)

const formState = reactive({
  provisioningKey: '',
  name: '',
  code: '',
  adminUsername: 'admin',
  adminNickname: 'Administrator',
  adminPassword: '',
  expireTime: null
})

const rules = {
  provisioningKey: [{ required: true, message: '请输入运维开通密钥', trigger: 'blur' }],
  name: [{ required: true, message: '请输入企业租户名称', trigger: 'blur' }],
  code: [
    { required: true, message: '请输入租户编码', trigger: 'blur' },
    { pattern: /^[a-zA-Z0-9_-]+$/, message: '仅支持字母、数字、下划线或短横线', trigger: 'blur' }
  ],
  adminUsername: [{ required: true, message: '请输入初始管理员账号', trigger: 'blur' }],
  adminNickname: [{ required: true, message: '请输入初始管理员昵称', trigger: 'blur' }],
  adminPassword: [
    { required: true, message: '请输入初始管理员密码', trigger: 'blur' },
    { min: 12, max: 256, message: '密码长度需在 12-256 个字符之间', trigger: 'blur' }
  ]
}

const handleSubmit = async () => {
  try {
    await formRef.value.validate()
    submitLoading.value = true

    const res = await provisionTenant(
      {
        name: formState.name,
        code: formState.code,
        adminUsername: formState.adminUsername,
        adminNickname: formState.adminNickname,
        adminPassword: formState.adminPassword,
        expireTime: formState.expireTime ? formState.expireTime.toISOString() : null
      },
      formState.provisioningKey
    )

    provisionedResult.value = res
    message.success(`租户「${res.name}」开通成功`)
    formState.name = ''
    formState.code = ''
    formState.adminPassword = ''
    formState.expireTime = null
  } catch (err) {
    if (err.errorFields) return
    message.error(err.message || '开通新租户失败')
  } finally {
    submitLoading.value = false
  }
}

const goToLogin = (tenantCode) => {
  tenantStore.setTenant(tenantCode)
  router.push('/login')
}
</script>

<style scoped>
.ops-provision-container {
  min-height: 100vh;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 24px;
  background: linear-gradient(135deg, #f0f5ff 0%, #e6f4ff 100%);
}

.ops-card {
  width: 100%;
  max-width: 680px;
  border-radius: 12px;
  box-shadow: 0 12px 32px rgba(0, 0, 0, 0.08);
}

.ops-header {
  display: flex;
  align-items: center;
  gap: 14px;
  margin-bottom: 20px;
}

.ops-logo {
  font-size: 36px;
  color: #1677ff;
}

.ops-header h2 {
  margin: 0;
  font-size: 20px;
  font-weight: 600;
}

.ops-header p {
  margin: 4px 0 0;
  color: #64748b;
  font-size: 13px;
}
</style>
