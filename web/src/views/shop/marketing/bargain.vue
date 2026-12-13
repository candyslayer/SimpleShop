<template>
  <a-card :bordered="false" title="砍价商品管理">
    <template #extra>
      <a-button type="primary" @click="openModal(null)">添加砍价商品</a-button>
    </template>

    <a-form layout="inline" style="margin-bottom: 16px;">
      <a-form-item label="砍价状态">
        <a-select v-model:value="query.status" allow-clear placeholder="全部" style="width: 120px" @change="loadData">
          <a-select-option :value="true">开启</a-select-option>
          <a-select-option :value="false">关闭</a-select-option>
        </a-select>
      </a-form-item>
      <a-form-item><a-button @click="() => { query.status = undefined; loadData() }">重置</a-button></a-form-item>
    </a-form>

    <a-table :data-source="list" :columns="columns" :loading="loading" :pagination="pagination" row-key="id" @change="p => { pagination.current = p.current; loadData() }">
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'image'">
          <a-image :width="40" :height="40" :src="record.image" style="object-fit: cover; border-radius: 4px;" />
        </template>
        <template v-else-if="column.key === 'price'">
          <span>原价 ¥{{ Number(record.price).toFixed(2) }}</span>
          <span style="margin-left: 8px; color: #cf1322; font-weight: 600;">最低 ¥{{ Number(record.minPrice).toFixed(2) }}</span>
        </template>
        <template v-else-if="column.key === 'status'">
          <a-tag :color="record.status ? 'green' : 'default'">{{ record.status ? '开启' : '关闭' }}</a-tag>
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

    <a-modal v-model:open="modalOpen" :title="form.id ? '编辑砍价商品' : '添加砍价商品'" width="640px" @ok="submit">
      <a-form :model="form" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="关联商品" required>
          <a-select v-model:value="form.productId" show-search option-filter-prop="label" placeholder="选择商城商品" :options="productOptions" @change="onPickProduct" />
        </a-form-item>
        <a-form-item label="砍价名称" required><a-input v-model:value="form.title" /></a-form-item>
        <a-form-item label="原价" required><a-input-number v-model:value="form.price" :min="0.01" :precision="2" style="width: 100%" /></a-form-item>
        <a-form-item label="最低价" required><a-input-number v-model:value="form.minPrice" :min="0" :precision="2" style="width: 100%" /></a-form-item>
        <a-form-item label="单次最小砍价"><a-input-number v-model:value="form.bargainMinPrice" :min="0.01" :precision="2" style="width: 100%" /></a-form-item>
        <a-form-item label="单次最大砍价"><a-input-number v-model:value="form.bargainMaxPrice" :min="0.01" :precision="2" style="width: 100%" /></a-form-item>
        <a-form-item label="帮砍人数/次数"><a-input-number v-model:value="form.bargainNum" :min="1" style="width: 100%" /></a-form-item>
        <a-form-item label="库存"><a-input-number v-model:value="form.stock" :min="1" style="width: 100%" /></a-form-item>
        <a-form-item label="活动时间" required><a-range-picker v-model:value="timeRange" show-time style="width: 100%" /></a-form-item>
        <a-form-item label="砍价规则"><a-textarea v-model:value="form.rule" :rows="2" /></a-form-item>
        <a-form-item label="状态"><a-switch v-model:checked="form.status" /></a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import dayjs from 'dayjs'
import { getBargainList, saveBargain, deleteBargain } from '@/api/shop/marketing'
import { getProductList } from '@/api/shop/product'

const loading = ref(false)
const list = ref([])
const productList = ref([])
const productOptions = ref([])
const query = reactive({ status: undefined })
const pagination = reactive({ current: 1, pageSize: 20, total: 0 })

const modalOpen = ref(false)
const timeRange = ref([dayjs(), dayjs().add(14, 'day')])
const form = reactive({
  id: null, productId: undefined, title: '', info: '', image: '', images: '[]',
  price: 100, minPrice: 10, bargainMaxPrice: 20, bargainMinPrice: 1, bargainNum: 5,
  stock: 100, status: true, sort: 0, rule: '', description: ''
})

const columns = [
  { title: '砍价图片', key: 'image', width: 80 },
  { title: '砍价名称', dataIndex: 'title' },
  { title: '原价 / 最低价', key: 'price', width: 200 },
  { title: '帮砍次数', dataIndex: 'bargainNum', width: 95 },
  { title: '库存', dataIndex: 'stock', width: 80 },
  { title: '状态', key: 'status', width: 85 },
  { title: '操作', key: 'action', width: 130 }
]

async function loadData() {
  loading.value = true
  try {
    const res = await getBargainList({ status: query.status, page: pagination.current, size: pagination.pageSize })
    list.value = res?.items || []
    pagination.total = res?.total || 0
  } finally {
    loading.value = false
  }
}

function onPickProduct(pid) {
  const p = productList.value.find(x => x.id === pid)
  if (p) {
    form.title = p.storeName
    form.image = p.image || ''
    form.price = p.price
    form.minPrice = Math.max(1, Number((p.price * 0.5).toFixed(2)))
    form.stock = p.stock || 100
  }
}

function openModal(r) {
  if (r) {
    Object.assign(form, { ...r, bargainMaxPrice: r.bargainMaxPrice ?? 20, bargainMinPrice: r.bargainMinPrice ?? 1 })
    timeRange.value = [dayjs(r.startTime), dayjs(r.stopTime)]
  } else {
    Object.assign(form, {
      id: null, productId: undefined, title: '', info: '', image: '', images: '[]',
      price: 100, minPrice: 10, bargainMaxPrice: 20, bargainMinPrice: 1, bargainNum: 5,
      stock: 100, status: true, sort: 0, rule: '', description: ''
    })
    timeRange.value = [dayjs(), dayjs().add(14, 'day')]
  }
  modalOpen.value = true
}

async function submit() {
  if (!form.productId || !form.title) return message.warning('请填写完整信息')
  await saveBargain({
    ...form,
    startTime: timeRange.value[0].toISOString(),
    stopTime: timeRange.value[1].toISOString()
  })
  message.success('保存成功')
  modalOpen.value = false
  loadData()
}

async function remove(id) {
  await deleteBargain(id)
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
