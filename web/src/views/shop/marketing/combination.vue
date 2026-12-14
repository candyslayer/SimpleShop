<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="handleTabChange">
      <template #rightExtra>
        <a-button v-if="activeTab === 'goods'" type="primary" @click="openModal(null)">添加拼团商品</a-button>
      </template>

      <a-tab-pane key="goods" tab="拼团商品">
        <a-form layout="inline" style="margin-bottom: 16px;">
          <a-form-item label="拼团状态">
            <a-select v-model:value="query.isShow" allow-clear placeholder="全部" style="width: 120px" @change="loadData">
              <a-select-option :value="true">开启</a-select-option>
              <a-select-option :value="false">关闭</a-select-option>
            </a-select>
          </a-form-item>
          <a-form-item><a-button @click="() => { query.isShow = undefined; loadData() }">重置</a-button></a-form-item>
        </a-form>

        <a-table :data-source="list" :columns="columns" :loading="loading" :pagination="pagination" row-key="id" @change="p => { pagination.current = p.current; loadData() }">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'image'">
              <a-image :width="40" :height="40" :src="record.image" style="object-fit: cover; border-radius: 4px;" />
            </template>
            <template v-else-if="column.key === 'price'">
              <span style="color: #cf1322; font-weight: 600;">¥{{ Number(record.price).toFixed(2) }}</span>
              <span style="margin-left: 6px; color: #999; text-decoration: line-through; font-size: 12px;">¥{{ Number(record.otPrice).toFixed(2) }}</span>
            </template>
            <template v-else-if="column.key === 'isShow'">
              <a-tag :color="record.isShow ? 'green' : 'default'">{{ record.isShow ? '开启' : '关闭' }}</a-tag>
            </template>
            <template v-else-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openModal(record)">编辑</a-button>
                <a-popconfirm title="确定删除？" @confirm="remove(record.id)">
                  <a-button type="link" size="small" danger>删除</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>

      <a-tab-pane key="pinks" tab="拼团记录">
        <a-form layout="inline" style="margin-bottom: 16px;">
          <a-form-item label="成团状态">
            <a-select v-model:value="pinkQuery.status" allow-clear placeholder="全部" style="width: 130px" @change="loadPinks">
              <a-select-option :value="1">进行中</a-select-option>
              <a-select-option :value="2">已完成</a-select-option>
              <a-select-option :value="3">已取消</a-select-option>
            </a-select>
          </a-form-item>
          <a-form-item><a-button @click="() => { pinkQuery.status = undefined; loadPinks() }">重置</a-button></a-form-item>
        </a-form>

        <a-table :data-source="pinkList" :columns="pinkCols" :loading="loading" :pagination="pinkPag" row-key="id" @change="p => { pinkPag.current = p.current; loadPinks() }">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'leader'">
              <a-space>
                <a-avatar :src="record.avatar" :size="28">{{ (record.nickname || '团').slice(0, 1) }}</a-avatar>
                <span>{{ record.nickname || '团长' }}</span>
              </a-space>
            </template>
            <template v-else-if="column.key === 'progress'">
              <span>{{ record.people - record.lackCount }} / {{ record.people }} 人</span>
            </template>
            <template v-else-if="column.key === 'stopTime'">
              {{ record.stopTime ? String(record.stopTime).slice(0, 19).replace('T', ' ') : '-' }}
            </template>
            <template v-else-if="column.key === 'status'">
              <a-tag :color="record.status === 2 ? 'green' : record.status === 3 ? 'default' : 'blue'">
                {{ record.status === 2 ? '已成团' : record.status === 3 ? '已取消' : '进行中' }}
              </a-tag>
            </template>
          </template>
        </a-table>
      </a-tab-pane>
    </a-tabs>

    <a-modal v-model:open="modalOpen" :title="form.id ? '编辑拼团商品' : '添加拼团商品'" width="640px" @ok="submit">
      <a-form :model="form" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="关联商品" required>
          <a-select v-model:value="form.productId" show-search option-filter-prop="label" placeholder="选择商城商品" :options="productOptions" @change="onPickProduct" />
        </a-form-item>
        <a-form-item label="拼团名称" required><a-input v-model:value="form.title" /></a-form-item>
        <a-form-item label="拼团价" required><a-input-number v-model:value="form.price" :min="0.01" :precision="2" style="width: 100%" /></a-form-item>
        <a-form-item label="原价"><a-input-number v-model:value="form.otPrice" :min="0" :precision="2" style="width: 100%" /></a-form-item>
        <a-form-item label="成团人数" required><a-input-number v-model:value="form.people" :min="2" style="width: 100%" /></a-form-item>
        <a-form-item label="成团有效(小时)"><a-input-number v-model:value="form.effectiveTime" :min="1" style="width: 100%" /></a-form-item>
        <a-form-item label="库存"><a-input-number v-model:value="form.stock" :min="1" style="width: 100%" /></a-form-item>
        <a-form-item label="活动时间" required><a-range-picker v-model:value="timeRange" show-time style="width: 100%" /></a-form-item>
        <a-form-item label="状态"><a-switch v-model:checked="form.isShow" /></a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import dayjs from 'dayjs'
import { getCombinationList, getCombinationPinkList, saveCombination, deleteCombination } from '@/api/shop/marketing'
import { getProductList } from '@/api/shop/product'

const activeTab = ref('goods')
const loading = ref(false)
const list = ref([])
const pinkList = ref([])
const productList = ref([])
const productOptions = ref([])
const query = reactive({ isShow: undefined })
const pagination = reactive({ current: 1, pageSize: 20, total: 0 })
const pinkQuery = reactive({ status: undefined })
const pinkPag = reactive({ current: 1, pageSize: 20, total: 0 })

const modalOpen = ref(false)
const timeRange = ref([dayjs(), dayjs().add(14, 'day')])
const form = reactive({
  id: null, productId: undefined, title: '', info: '', image: '', images: '[]',
  price: 1, otPrice: 0, cost: 0, stock: 100, people: 2, effectiveTime: 24,
  isHost: false, isShow: true, sort: 0, description: ''
})

const columns = [
  { title: '拼团图片', key: 'image', width: 80 },
  { title: '拼团名称', dataIndex: 'title' },
  { title: '拼团价 / 原价', key: 'price', width: 170 },
  { title: '成团人数', dataIndex: 'people', width: 95 },
  { title: '库存', dataIndex: 'stock', width: 80 },
  { title: '状态', key: 'isShow', width: 85 },
  { title: '操作', key: 'action', width: 130 }
]

const pinkCols = [
  { title: '团长', key: 'leader' },
  { title: '成团进度', key: 'progress', width: 130 },
  { title: '还差人数', dataIndex: 'lackCount', width: 100 },
  { title: '截止时间', key: 'stopTime', width: 170 },
  { title: '状态', key: 'status', width: 100 }
]

async function loadData() {
  loading.value = true
  try {
    const res = await getCombinationList({ isShow: query.isShow, page: pagination.current, size: pagination.pageSize })
    list.value = res?.items || []
    pagination.total = res?.total || 0
  } finally {
    loading.value = false
  }
}

async function loadPinks() {
  loading.value = true
  try {
    const res = await getCombinationPinkList({ status: pinkQuery.status, page: pinkPag.current, size: pinkPag.pageSize })
    pinkList.value = res?.items || []
    pinkPag.total = res?.total || 0
  } finally {
    loading.value = false
  }
}

function handleTabChange() {
  if (activeTab.value === 'goods') loadData()
  else loadPinks()
}

function onPickProduct(pid) {
  const p = productList.value.find(x => x.id === pid)
  if (p) {
    form.title = p.storeName
    form.image = p.image || ''
    form.otPrice = p.otPrice || p.price
    form.price = p.price
    form.cost = p.cost || 0
    form.stock = p.stock || 100
  }
}

function openModal(r) {
  if (r) {
    Object.assign(form, { ...r })
    timeRange.value = [dayjs(r.startTime), dayjs(r.stopTime)]
  } else {
    Object.assign(form, {
      id: null, productId: undefined, title: '', info: '', image: '', images: '[]',
      price: 1, otPrice: 0, cost: 0, stock: 100, people: 2, effectiveTime: 24,
      isHost: false, isShow: true, sort: 0, description: ''
    })
    timeRange.value = [dayjs(), dayjs().add(14, 'day')]
  }
  modalOpen.value = true
}

async function submit() {
  if (!form.productId || !form.title) return message.warning('请填写完整信息')
  await saveCombination({
    ...form,
    startTime: timeRange.value[0].toISOString(),
    stopTime: timeRange.value[1].toISOString()
  })
  message.success('保存成功')
  modalOpen.value = false
  loadData()
}

async function remove(id) {
  await deleteCombination(id)
  message.success('已删除')
  loadData()
}

onMounted(async () => {
  const res = await getProductList({ type: 1, page: 1, size: 100 }).catch(() => ({ items: [] }))
  productList.value = res?.items || []
  productOptions.value = productList.value.map(p => ({ label: p.storeName, value: p.id }))
  loadData()
})
</script>
