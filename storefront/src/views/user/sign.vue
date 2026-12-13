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
      <a-tabs v-model:activeKey="tab">
        <a-tab-pane key="list" tab="签到记录">
          <a-list :data-source="records">
            <template #renderItem="{ item }">
              <a-list-item>
                <a-list-item-meta :title="item.title || '每日签到'" :description="item.createDay || item.createdAt" />
                <span class="price-text">+{{ item.number || 0 }} 积分</span>
              </a-list-item>
            </template>
          </a-list>
        </a-tab-pane>
        <a-tab-pane key="month" tab="月度汇总">
          <a-list :data-source="months">
            <template #renderItem="{ item }">
              <a-list-item>
                <a-list-item-meta :title="item.month || item.title || '本月签到'" :description="item.mark || ''" />
                <span>{{ item.count || item.number || 0 }}</span>
              </a-list-item>
            </template>
          </a-list>
        </a-tab-pane>
      </a-tabs>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getSignSummary, doSign, getSignList, getSignMonthList } from '@/api/front'

const tab = ref('list')
const summary = ref(null)
const records = ref([])
const months = ref([])

async function loadData() {
  const [s, r, m] = await Promise.all([
    getSignSummary().catch(() => null),
    getSignList({ page: 1, size: 20 }).catch(() => ({ items: [] })),
    getSignMonthList({ page: 1, size: 12 }).catch(() => ({ items: [] }))
  ])
  summary.value = s
  records.value = r?.items || r?.list || []
  months.value = m?.items || m?.list || []
}

async function signNow() {
  await doSign()
  message.success('签到成功')
  loadData()
}

onMounted(loadData)
</script>
