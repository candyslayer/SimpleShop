<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="loadData">
      <template #rightExtra>
        <a-button v-if="activeTab === 'goods'" type="primary" @click="openGoodsModal(null)">添加秒杀商品</a-button>
        <a-button v-else type="primary" @click="openSlotModal(null)">添加秒杀时段</a-button>
      </template>

      <a-tab-pane key="goods" tab="秒杀商品">
        <a-form layout="inline" style="margin-bottom: 16px;">
          <a-form-item label="秒杀时段">
            <a-select v-model:value="goodsQuery.timeId" allow-clear placeholder="全部时段" style="width: 180px" @change="loadGoods">
              <a-select-option v-for="s in slots" :key="s.id" :value="s.id">{{ s.name }} ({{ s.timeText }})</a-select-option>
            </a-select>
          </a-form-item>
          <a-form-item label="状态">
            <a-select v-model:value="goodsQuery.status" allow-clear placeholder="全部" style="width: 120px" @change="loadGoods">
              <a-select-option :value="true">开启</a-select-option>
              <a-select-option :value="false">关闭</a-select-option>
            </a-select>
          </a-form-item>
          <a-form-item>
            <a-button @click="resetGoods">重置</a-button>
          </a-form-item>
        </a-form>

        <a-table :data-source="goodsList" :columns="goodsCols" :loading="loading" :pagination="goodsPag" row-key="id" @change="p => { goodsPag.current = p.current; loadGoods() }">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'image'">
              <a-image :width="40" :height="40" :src="record.image" style="object-fit: cover; border-radius: 4px;" />
            </template>
            <template v-else-if="column.key === 'price'">
              <span style="color: #cf1322; font-weight: 600;">¥{{ Number(record.price).toFixed(2) }}</span>
              <span style="margin-left: 6px; color: #999; text-decoration: line-through; font-size: 12px;">¥{{ Number(record.otPrice).toFixed(2) }}</span>
            </template>
            <template v-else-if="column.key === 'status'">
              <a-tag :color="record.status ? 'green' : 'default'">{{ record.status ? '开启' : '关闭' }}</a-tag>
            </template>
            <template v-else-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openGoodsModal(record)">编辑</a-button>
                <a-popconfirm title="确定删除？" @confirm="removeGoods(record.id)">
                  <a-button type="link" size="small" danger>删除</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>

      <a-tab-pane key="slots" tab="秒杀时段配置">
        <a-table :data-source="slots" :columns="slotCols" :loading="loading" :pagination="false" row-key="id">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'status'">
              <a-tag :color="record.status ? 'green' : 'default'">{{ record.status ? '开启' : '关闭' }}</a-tag>
            </template>
            <template v-else-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openSlotModal(record)">编辑</a-button>
                <a-popconfirm title="确定删除？" @confirm="removeSlot(record.id)">
                  <a-button type="link" size="small" danger>删除</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>
    </a-tabs>

    <!-- 秒杀商品弹窗 -->
    <a-modal v-model:open="goodsOpen" :title="goodsForm.id ? '编辑秒杀商品' : '添加秒杀商品'" width="640px" @ok="submitGoods">
      <a-form :model="goodsForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="关联商品" required>
          <a-select v-model:value="goodsForm.productId" show-search option-filter-prop="label" placeholder="选择商城商品" :options="productOptions" @change="onPickProduct" />
        </a-form-item>
        <a-form-item label="秒杀时段" required>
          <div style="display: flex; gap: 8px; align-items: center;">
            <a-select v-model:value="goodsForm.timeId" placeholder="请选择时段" style="flex: 1">
              <a-select-option v-for="s in slots" :key="s.id" :value="s.id">{{ s.name }} ({{ s.timeText }})</a-select-option>
            </a-select>
            <a-button @click="openSlotModal(null)">+ 新建时段</a-button>
          </div>
        </a-form-item>
        <a-form-item label="活动标题" required><a-input v-model:value="goodsForm.title" /></a-form-item>
        <a-form-item label="秒杀价" required><a-input-number v-model:value="goodsForm.price" :min="0.01" :precision="2" style="width: 100%" /></a-form-item>
        <a-form-item label="原价"><a-input-number v-model:value="goodsForm.otPrice" :min="0" :precision="2" style="width: 100%" /></a-form-item>
        <a-form-item label="库存 / 限量"><a-input-number v-model:value="goodsForm.stock" :min="1" style="width: 100%" /></a-form-item>
        <a-form-item label="单次限购"><a-input-number v-model:value="goodsForm.num" :min="1" style="width: 100%" /></a-form-item>
        <a-form-item label="活动时间" required>
          <a-range-picker v-model:value="goodsTimeRange" show-time style="width: 100%" />
        </a-form-item>
        <a-form-item label="状态"><a-switch v-model:checked="goodsForm.status" /></a-form-item>
      </a-form>
    </a-modal>

    <!-- 秒杀时段弹窗 -->
    <a-modal v-model:open="slotOpen" :title="slotForm.id ? '编辑秒杀时段' : '添加秒杀时段'" @ok="submitSlot">
      <a-form :model="slotForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="时段名称"><a-input v-model:value="slotForm.name" placeholder="如：上午场（留空则自动按时间命名）" /></a-form-item>
        <a-form-item label="时段范围" required extra="整点时段，结束时间选 00:00 表示 24:00">
          <a-time-range-picker v-model:value="slotTimeRange" format="HH:00" :order="false" :placeholder="['开始时间', '结束时间']" style="width: 100%" />
        </a-form-item>
        <a-form-item label="排序"><a-input-number v-model:value="slotForm.sort" :min="0" style="width: 100%" /></a-form-item>
        <a-form-item label="状态"><a-switch v-model:checked="slotForm.status" /></a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import dayjs from 'dayjs'
import { getSeckillSlots, saveSeckillSlot, deleteSeckillSlot, getSeckillList, saveSeckill, deleteSeckill } from '@/api/shop/marketing'
import { getProductList } from '@/api/shop/product'

const activeTab = ref('goods')
const loading = ref(false)
const slots = ref([])
const goodsList = ref([])
const productList = ref([])
const productOptions = ref([])

const goodsQuery = reactive({ timeId: undefined, status: undefined })
const goodsPag = reactive({ current: 1, pageSize: 20, total: 0 })

const goodsOpen = ref(false)
const goodsTimeRange = ref([dayjs(), dayjs().add(7, 'day')])
const goodsForm = reactive({
  id: null, productId: undefined, timeId: undefined, title: '', info: '',
  image: '', images: '[]', price: 1, otPrice: 0, cost: 0, stock: 100, quota: 100, num: 1,
  status: true, sort: 0, description: ''
})

const slotOpen = ref(false)
const slotTimeRange = ref([dayjs().hour(8).minute(0).second(0), dayjs().hour(12).minute(0).second(0)])
const slotForm = reactive({ id: null, name: '', startTime: 8, endTime: 12, img: '', silderImgs: '', sort: 0, status: true })

const goodsCols = [
  { title: '商品图', key: 'image', width: 70 },
  { title: '活动标题', dataIndex: 'title' },
  { title: '秒杀价 / 原价', key: 'price', width: 170 },
  { title: '库存', dataIndex: 'stock', width: 80 },
  { title: '销量', dataIndex: 'sales', width: 80 },
  { title: '状态', key: 'status', width: 85 },
  { title: '操作', key: 'action', width: 130 }
]

const slotCols = [
  { title: '时段名称', dataIndex: 'name' },
  { title: '时间范围', dataIndex: 'timeText' },
  { title: '状态', key: 'status', width: 90 },
  { title: '操作', key: 'action', width: 130 }
]

async function loadSlots() {
  const res = await getSeckillSlots({ page: 1, size: 50 }).catch(() => ({ items: [] }))
  slots.value = res?.items || []
}

async function loadGoods() {
  loading.value = true
  try {
    const res = await getSeckillList({ timeId: goodsQuery.timeId, status: goodsQuery.status, page: goodsPag.current, size: goodsPag.pageSize })
    goodsList.value = res?.items || []
    goodsPag.total = res?.total || 0
  } finally {
    loading.value = false
  }
}

function loadData() {
  loadSlots()
  if (activeTab.value === 'goods') loadGoods()
}

function resetGoods() {
  goodsQuery.timeId = undefined
  goodsQuery.status = undefined
  goodsPag.current = 1
  loadGoods()
}

function onPickProduct(pid) {
  const p = productList.value.find(x => x.id === pid)
  if (p) {
    goodsForm.title = p.storeName
    goodsForm.image = p.image || ''
    goodsForm.otPrice = p.otPrice || p.price
    goodsForm.price = p.price
    goodsForm.cost = p.cost || 0
    goodsForm.stock = p.stock || 100
  }
}

function openGoodsModal(r) {
  if (r) {
    Object.assign(goodsForm, { ...r })
    goodsTimeRange.value = [dayjs(r.startTime), dayjs(r.stopTime)]
  } else {
    Object.assign(goodsForm, {
      id: null, productId: undefined, timeId: slots.value[0]?.id, title: '', info: '',
      image: '', images: '[]', price: 1, otPrice: 0, cost: 0, stock: 100, quota: 100, num: 1,
      status: true, sort: 0, description: ''
    })
    goodsTimeRange.value = [dayjs(), dayjs().add(7, 'day')]
  }
  goodsOpen.value = true
}

async function submitGoods() {
  if (!goodsForm.productId || !goodsForm.timeId || !goodsForm.title) return message.warning('请填写完整信息')
  await saveSeckill({
    ...goodsForm,
    quota: goodsForm.stock,
    startTime: goodsTimeRange.value[0].toISOString(),
    stopTime: goodsTimeRange.value[1].toISOString()
  })
  message.success('保存成功')
  goodsOpen.value = false
  loadGoods()
}

async function removeGoods(id) {
  await deleteSeckill(id)
  message.success('已删除')
  loadGoods()
}

function openSlotModal(r) {
  Object.assign(slotForm, r ? { ...r, status: Boolean(r.status) } : { id: null, name: '', startTime: 8, endTime: 12, img: '', silderImgs: '', sort: 0, status: true })
  slotTimeRange.value = [
    dayjs().hour(slotForm.startTime ?? 8).minute(0).second(0),
    dayjs().hour((slotForm.endTime ?? 12) === 24 ? 0 : (slotForm.endTime ?? 12)).minute(0).second(0)
  ]
  slotOpen.value = true
}

async function submitSlot() {
  if (!slotTimeRange.value || slotTimeRange.value.length !== 2 || !slotTimeRange.value[0] || !slotTimeRange.value[1]) {
    return message.warning('请选择开始和结束时间')
  }
  const startHour = slotTimeRange.value[0].hour()
  const rawEndHour = slotTimeRange.value[1].hour()
  const endHour = rawEndHour === 0 ? 24 : rawEndHour
  if (endHour <= startHour) return message.warning('结束时间必须晚于开始时间')
  slotForm.startTime = startHour
  slotForm.endTime = endHour
  if (!slotForm.name?.trim()) {
    slotForm.name = `${String(startHour).padStart(2, '0')}:00-${String(endHour).padStart(2, '0')}:00`
  }
  const savedId = await saveSeckillSlot(slotForm)
  message.success('保存成功')
  slotOpen.value = false
  await loadSlots()
  if (goodsOpen.value && savedId) {
    goodsForm.timeId = savedId
  }
}

async function removeSlot(id) {
  await deleteSeckillSlot(id)
  message.success('已删除')
  loadSlots()
}

onMounted(async () => {
  const res = await getProductList({ type: 1, page: 1, size: 100 }).catch(() => ({ items: [] }))
  productList.value = res?.items || []
  productOptions.value = productList.value.map(p => ({ label: p.storeName, value: p.id }))
  loadData()
})
</script>
