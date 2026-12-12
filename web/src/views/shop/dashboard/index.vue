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

    <a-row :gutter="16" style="margin-top: 16px;">
      <a-col :xs="24" :lg="12">
        <a-card :bordered="false" title="快捷入口">
          <div class="quick-grid">
            <div v-for="item in quickEntries" :key="item.path" class="quick-item" @click="router.push(item.path)">
              <div class="quick-icon" :style="{ backgroundColor: item.color }">
                <component :is="item.icon" />
              </div>
              <div class="quick-title">{{ item.title }}</div>
            </div>
          </div>
        </a-card>
      </a-col>
      <a-col :xs="24" :lg="12">
        <a-card :bordered="false" title="经营数据">
          <div class="biz-grid">
            <div v-for="item in bizItems" :key="item.label" class="biz-item" @click="router.push(item.path)">
              <div class="biz-num">{{ item.count }}</div>
              <div class="biz-label">{{ item.label }}</div>
            </div>
          </div>
        </a-card>
      </a-col>
    </a-row>

    <a-card :bordered="false" style="margin-top: 16px;" title="订单与销售额趋势">
      <template #extra>
        <a-radio-group v-model:value="range" button-style="solid" size="small" @change="loadOrderChart">
          <a-radio-button value="week">近7天</a-radio-button>
          <a-radio-button value="month">近30天</a-radio-button>
          <a-radio-button value="year">近1年</a-radio-button>
        </a-radio-group>
      </template>
      <div ref="orderChartRef" style="height: 340px; width: 100%;" />
    </a-card>

    <a-row :gutter="16" style="margin-top: 16px;">
      <a-col :xs="24" :lg="12">
        <a-card :bordered="false" title="新增用户趋势">
          <div ref="userChartRef" style="height: 300px; width: 100%;" />
        </a-card>
      </a-col>
      <a-col :xs="24" :lg="12">
        <a-card :bordered="false" title="下单用户趋势">
          <div ref="userBuyChartRef" style="height: 300px; width: 100%;" />
        </a-card>
      </a-col>
    </a-row>
  </div>
</template>

<script setup>
import { ref, onMounted, onBeforeUnmount } from 'vue'
import { useRouter } from 'vue-router'
import * as echarts from 'echarts'
import {
  ShoppingOutlined, OrderedListOutlined, UserOutlined, GiftOutlined,
  ShareAltOutlined, FileTextOutlined, CarOutlined, SettingOutlined
} from '@ant-design/icons-vue'
import {
  getHomeSales, getHomeOrder, getHomeUser, getHomeViews,
  getHomeOrderChart, getHomeUserChart, getHomeUserBuyChart, getOrderList
} from '@/api/shop/order'
import { getProductHeaders } from '@/api/shop/product'

const router = useRouter()
const sales = ref({ today: 0, yesterday: 0, total: 0 })
const orders = ref({ today: 0, yesterday: 0, total: 0 })
const users = ref({ today: 0, yesterday: 0, total: 0 })
const views = ref({ today: 0, yesterday: 0, total: 0 })
const range = ref('month')

const orderChartRef = ref(null)
const userChartRef = ref(null)
const userBuyChartRef = ref(null)
let orderChart = null
let userChart = null
let userBuyChart = null

const quickEntries = [
  { title: '商品管理', path: '/shop/product', icon: ShoppingOutlined, color: '#ef9c20' },
  { title: '订单管理', path: '/shop/order', icon: OrderedListOutlined, color: '#f56c6c' },
  { title: '会员列表', path: '/shop/member', icon: UserOutlined, color: '#1890ff' },
  { title: '优惠券', path: '/shop/coupon', icon: GiftOutlined, color: '#722ed1' },
  { title: '分销管理', path: '/shop/retail', icon: ShareAltOutlined, color: '#13c2c2' },
  { title: '文章管理', path: '/shop/article', icon: FileTextOutlined, color: '#faad14' },
  { title: '物流运费', path: '/shop/express', icon: CarOutlined, color: '#52c41a' },
  { title: '商城设置', path: '/shop/config/mall', icon: SettingOutlined, color: '#2f54eb' }
]

const bizItems = ref([
  { label: '待发货订单', count: 0, path: '/shop/order' },
  { label: '退款中订单', count: 0, path: '/shop/order' },
  { label: '出售中商品', count: 0, path: '/shop/product' },
  { label: '仓库中商品', count: 0, path: '/shop/product' },
  { label: '已售罄商品', count: 0, path: '/shop/product' },
  { label: '库存警戒', count: 0, path: '/shop/product' }
])

async function loadMetrics() {
  const [s, o, u, v, headers, unShipped] = await Promise.all([
    getHomeSales(),
    getHomeOrder(),
    getHomeUser(),
    getHomeViews(),
    getProductHeaders().catch(() => []),
    getOrderList({ status: 0, isDel: false, page: 1, size: 1 }).catch(() => ({ total: 0 }))
  ])
  sales.value = s || sales.value
  orders.value = o || orders.value
  users.value = u || users.value
  views.value = v || views.value

  const headerMap = new Map((headers || []).map(h => [h.type, h.count]))
  bizItems.value[0].count = unShipped?.total || 0
  bizItems.value[1].count = 0
  bizItems.value[2].count = headerMap.get(1) || 0
  bizItems.value[3].count = headerMap.get(2) || 0
  bizItems.value[4].count = headerMap.get(3) || 0
  bizItems.value[5].count = headerMap.get(4) || 0
}

async function loadOrderChart() {
  const data = await getHomeOrderChart(range.value)
  if (!orderChartRef.value) return
  if (!orderChart) orderChart = echarts.init(orderChartRef.value)
  const list = Array.isArray(data) ? data : []
  orderChart.setOption({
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

async function loadUserCharts() {
  const [uData, bData] = await Promise.all([
    getHomeUserChart().catch(() => []),
    getHomeUserBuyChart().catch(() => [])
  ])
  if (userChartRef.value) {
    if (!userChart) userChart = echarts.init(userChartRef.value)
    const list = Array.isArray(uData) ? uData : []
    userChart.setOption({
      tooltip: { trigger: 'axis' },
      xAxis: { type: 'category', data: list.map(i => i.label) },
      yAxis: { type: 'value', name: '人数' },
      series: [{ name: '新增用户', type: 'line', smooth: true, areaStyle: { opacity: 0.15 }, data: list.map(i => i.count ?? i.value), itemStyle: { color: '#1890ff' } }]
    })
  }
  if (userBuyChartRef.value) {
    if (!userBuyChart) userBuyChart = echarts.init(userBuyChartRef.value)
    const list = Array.isArray(bData) ? bData : []
    userBuyChart.setOption({
      tooltip: { trigger: 'axis' },
      xAxis: { type: 'category', data: list.map(i => i.label) },
      yAxis: { type: 'value', name: '人数' },
      series: [{ name: '下单用户', type: 'bar', data: list.map(i => i.count ?? i.value), itemStyle: { color: '#722ed1' } }]
    })
  }
}

const onResize = () => {
  orderChart?.resize()
  userChart?.resize()
  userBuyChart?.resize()
}

onMounted(async () => {
  await Promise.all([loadMetrics(), loadOrderChart(), loadUserCharts()])
  window.addEventListener('resize', onResize)
})

onBeforeUnmount(() => {
  window.removeEventListener('resize', onResize)
  orderChart?.dispose()
  userChart?.dispose()
  userBuyChart?.dispose()
})
</script>

<style scoped>
.stat-sub {
  margin-top: 8px;
  font-size: 12px;
  color: rgba(0, 0, 0, 0.45);
}
.quick-grid {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: 12px;
}
.quick-item {
  display: flex;
  flex-direction: column;
  align-items: center;
  padding: 12px 8px;
  border-radius: 8px;
  cursor: pointer;
  transition: background-color 0.2s;
}
.quick-item:hover {
  background-color: rgba(0, 0, 0, 0.04);
}
.quick-icon {
  width: 40px;
  height: 40px;
  border-radius: 10px;
  display: flex;
  align-items: center;
  justify-content: center;
  color: #fff;
  font-size: 18px;
  margin-bottom: 8px;
}
.quick-title {
  font-size: 13px;
}
.biz-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 12px;
}
.biz-item {
  padding: 14px 12px;
  border-radius: 8px;
  background: #fafafa;
  cursor: pointer;
  text-align: center;
  transition: background-color 0.2s;
}
.biz-item:hover {
  background: #f0f5ff;
}
.biz-num {
  font-size: 22px;
  font-weight: 600;
  color: #1677ff;
}
.biz-label {
  margin-top: 4px;
  font-size: 12px;
  color: rgba(0, 0, 0, 0.55);
}
</style>
