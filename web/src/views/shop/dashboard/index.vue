<template>
  <div class="shop-dashboard">
    <a-row :gutter="16">
      <a-col :xs="24" :sm="12" :lg="6">
        <a-card :bordered="false">
          <a-statistic title="今日销售额 (元)" :value="sales.today" :precision="2" />
          <div class="stat-sub">昨日: ¥{{ Number(sales.yesterday || 0).toFixed(2) }} · 累计: ¥{{ Number(sales.total || 0).toFixed(2) }}</div>
        </a-card>
      </a-col>
      <a-col :xs="24" :sm="12" :lg="6">
        <a-card :bordered="false">
          <a-statistic title="今日订单量" :value="orders.today" />
          <div class="stat-sub">昨日: {{ orders.yesterday }} · 累计: {{ orders.total }}</div>
        </a-card>
      </a-col>
      <a-col :xs="24" :sm="12" :lg="6">
        <a-card :bordered="false">
          <a-statistic title="今日新增会员" :value="users.today" />
          <div class="stat-sub">昨日: {{ users.yesterday }} · 累计: {{ users.total }}</div>
        </a-card>
      </a-col>
      <a-col :xs="24" :sm="12" :lg="6">
        <a-card :bordered="false">
          <a-statistic title="今日访问量" :value="views.today" />
          <div class="stat-sub">昨日: {{ views.yesterday }} · 累计: {{ views.total }}</div>
        </a-card>
      </a-col>
    </a-row>

    <a-card :bordered="false" style="margin-top: 16px;" title="订单与销售额趋势">
      <template #extra>
        <a-radio-group v-model:value="range" button-style="solid" size="small" @change="loadChart">
          <a-radio-button value="week">近7天</a-radio-button>
          <a-radio-button value="month">近30天</a-radio-button>
          <a-radio-button value="year">近1年</a-radio-button>
        </a-radio-group>
      </template>
      <div ref="chartRef" style="height: 360px; width: 100%;" />
    </a-card>
  </div>
</template>

<script setup>
import { ref, onMounted, onBeforeUnmount } from 'vue'
import * as echarts from 'echarts'
import { getHomeSales, getHomeOrder, getHomeUser, getHomeViews, getHomeOrderChart } from '@/api/shop/order'

const sales = ref({ today: 0, yesterday: 0, total: 0 })
const orders = ref({ today: 0, yesterday: 0, total: 0 })
const users = ref({ today: 0, yesterday: 0, total: 0 })
const views = ref({ today: 0, yesterday: 0, total: 0 })
const range = ref('month')
const chartRef = ref(null)
let chart = null

async function loadMetrics() {
  const [s, o, u, v] = await Promise.all([getHomeSales(), getHomeOrder(), getHomeUser(), getHomeViews()])
  sales.value = s || sales.value
  orders.value = o || orders.value
  users.value = u || users.value
  views.value = v || views.value
}

async function loadChart() {
  const data = await getHomeOrderChart(range.value)
  if (!chartRef.value) return
  if (!chart) chart = echarts.init(chartRef.value)
  const list = Array.isArray(data) ? data : []
  chart.setOption({
    tooltip: { trigger: 'axis' },
    legend: { data: ['销售额', '订单数'] },
    xAxis: { type: 'category', data: list.map(i => i.label) },
    yAxis: [{ type: 'value', name: '金额' }, { type: 'value', name: '订单数' }],
    series: [
      { name: '销售额', type: 'bar', data: list.map(i => i.value), itemStyle: { color: '#1677ff' } },
      { name: '订单数', type: 'line', yAxisIndex: 1, smooth: true, data: list.map(i => i.count), itemStyle: { color: '#52c41a' } }
    ]
  })
}

const onResize = () => chart?.resize()

onMounted(async () => {
  await Promise.all([loadMetrics(), loadChart()])
  window.addEventListener('resize', onResize)
})

onBeforeUnmount(() => {
  window.removeEventListener('resize', onResize)
  chart?.dispose()
})
</script>

<style scoped>
.stat-sub {
  margin-top: 8px;
  font-size: 12px;
  color: rgba(0, 0, 0, 0.45);
}
</style>
