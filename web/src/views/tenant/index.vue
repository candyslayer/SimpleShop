<template>
  <div class="tenant-management">
    <a-alert
      message="多租户安全隔离架构说明"
      description="系统采用严格的租户隔离架构：当前后台仅只读展示本租户自身信息，无法查看、修改或删除其他租户，也不能在租户后台自行开通新租户。新租户开通由开发/运维人员通过运维 CLI 工具或专用运维开通入口统一完成。"
      type="info"
      show-icon
      style="margin-bottom: 16px;"
    />

    <!-- 当前租户信息（只读） -->
    <a-card :bordered="false" title="当前租户信息" :loading="loading">
      <template #extra>
        <a-button @click="fetchCurrentTenant">
          <template #icon><ReloadOutlined /></template>
          刷新
        </a-button>
      </template>

      <a-descriptions v-if="currentTenant" :column="{ xs: 1, sm: 2, md: 3 }" bordered>
        <a-descriptions-item label="企业租户名称">
          <CloudServerOutlined style="color: #1677ff; margin-right: 6px;" />
          <strong>{{ currentTenant.name }}</strong>
        </a-descriptions-item>
        <a-descriptions-item label="租户编码">
          <a-tag color="blue">{{ currentTenant.code }}</a-tag>
        </a-descriptions-item>
        <a-descriptions-item label="租户状态">
          <a-tag :color="currentTenant.status ? 'success' : 'error'">
            {{ currentTenant.status ? '正常' : '已冻结' }}
          </a-tag>
        </a-descriptions-item>
        <a-descriptions-item label="租户 ID">
          <code>{{ currentTenant.id }}</code>
        </a-descriptions-item>
        <a-descriptions-item label="有效期截止">
          {{ currentTenant.expireTime ? formatDate(currentTenant.expireTime, 'YYYY-MM-DD') : '长期有效' }}
        </a-descriptions-item>
        <a-descriptions-item label="权限版本">
          v{{ currentTenant.permissionVersion }}
        </a-descriptions-item>
        <a-descriptions-item label="创建时间">
          {{ formatDate(currentTenant.createdAt) }}
        </a-descriptions-item>
        <a-descriptions-item label="更新时间">
          {{ formatDate(currentTenant.updatedAt) }}
        </a-descriptions-item>
      </a-descriptions>
    </a-card>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { ReloadOutlined, CloudServerOutlined } from '@ant-design/icons-vue'
import { getCurrentTenant } from '@/api/tenant'
import { formatDate } from '@/utils/format'

const loading = ref(false)
const currentTenant = ref(null)

const fetchCurrentTenant = async () => {
  try {
    loading.value = true
    currentTenant.value = await getCurrentTenant()
  } catch (error) {
    message.error(error.message || '加载当前租户信息失败')
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  fetchCurrentTenant()
})
</script>

<style scoped>
.tenant-management {
  display: flex;
  flex-direction: column;
}
</style>
