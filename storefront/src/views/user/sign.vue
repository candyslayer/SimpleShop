<template>
  <div class="page-container">
    <div class="card-box" style="text-align: center; margin-bottom: 14px;">
      <h2>每日签到</h2>
      <p>累计签到 {{ summary?.sumSignDay || 0 }} 天 · 连续签到 {{ summary?.signNum || 0 }} 天</p>
      <a-button type="primary" danger size="large" :disabled="summary?.isDaySign" @click="signNow">
        {{ summary?.isDaySign ? '今日已签到' : '立即签到领积分' }}
      </a-button>
    </div>

    <div class="card-box">
      <h4>签到记录</h4>
      <a-list :data-source="records">
        <template #renderItem="{ item }">
          <a-list-item>
            <a-list-item-meta :title="item.title || '每日签到'" :description="item.createDay || item.createdAt" />
            <span class="price-text">+{{ item.number || 0 }} 积分</span>
          </a-list-item>
        </template>
      </a-list>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getSignSummary, doSign, getSignList } from '@/api/front'

const summary = ref(null)
const records = ref([])

async function loadData() {
  const [s, r] = await Promise.all([
    getSignSummary().catch(() => null),
    getSignList({ page: 1, size: 20 }).catch(() => ({ items: [] }))
  ])
  summary.value = s
  records.value = r?.items || r?.list || []
}

async function signNow() {
  await doSign()
  message.success('签到成功')
  loadData()
}

onMounted(loadData)
</script>
