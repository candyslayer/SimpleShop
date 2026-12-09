<template>
  <div class="shop-product">
    <a-card :bordered="false">
      <a-tabs v-model:activeKey="query.type" @change="handleSearch">
        <a-tab-pane v-for="h in headers" :key="h.type" :tab="`${h.name} (${h.count})`" />
      </a-tabs>

      <a-form layout="inline" style="margin-bottom: 16px;">
        <a-form-item label="分类">
          <a-tree-select
            v-model:value="query.cateId"
            :tree-data="categoryTree"
            :field-names="{ label: 'name', value: 'id', children: 'child' }"
            allow-clear
            placeholder="全部分类"
            style="width: 200px"
          />
        </a-form-item>
        <a-form-item label="关键词">
          <a-input v-model:value="query.keywords" placeholder="商品名称 / 关键词" allow-clear style="width: 220px" @pressEnter="handleSearch" />
        </a-form-item>
        <a-form-item>
          <a-space>
            <a-button type="primary" @click="handleSearch">查询</a-button>
            <a-button type="primary" ghost @click="openModal(null)">新增商品</a-button>
            <a-button @click="handleExport">导出 CSV</a-button>
          </a-space>
        </a-form-item>
      </a-form>

      <a-table :columns="columns" :data-source="list" :loading="loading" :pagination="pagination" row-key="id" @change="handleTableChange">
        <template #bodyCell="{ column, record }">
          <template v-if="column.key === 'image'">
            <a-image :width="44" :height="44" :src="record.image || '/assets/logo.png'" style="object-fit: cover; border-radius: 4px;" />
          </template>
          <template v-else-if="column.key === 'price'">
            <span style="color: #cf1322; font-weight: 600;">¥{{ Number(record.price).toFixed(2) }}</span>
          </template>
          <template v-else-if="column.key === 'isShow'">
            <a-switch :checked="record.isShow" checked-children="上架" un-checked-children="下架" @change="val => toggleShow(record, val)" />
          </template>
          <template v-else-if="column.key === 'action'">
            <a-space>
              <a-button type="link" size="small" @click="openModal(record)">编辑</a-button>
              <a-popconfirm title="确定删除该商品吗？" @confirm="handleDelete(record.id)">
                <a-button type="link" size="small" danger>删除</a-button>
              </a-popconfirm>
            </a-space>
          </template>
        </template>
      </a-table>
    </a-card>

    <a-modal v-model:open="modalOpen" :title="form.id ? '编辑商品' : '新增商品'" width="920px" :confirm-loading="saving" destroy-on-close @ok="handleSave">
      <a-form :model="form" :label-col="{ span: 4 }" :wrapper-col="{ span: 19 }">
        <a-form-item label="商品名称" required><a-input v-model:value="form.storeName" /></a-form-item>
        <a-form-item label="商品分类" required>
          <a-tree-select v-model:value="form.categoryId" :tree-data="categoryTree" :field-names="{ label: 'name', value: 'id', children: 'child' }" placeholder="请选择分类" />
        </a-form-item>
        <a-form-item label="商品主图">
          <a-upload
            v-model:file-list="mainImageList"
            list-type="picture-card"
            accept="image/*"
            :max-count="1"
            :custom-request="handleMainImageUpload"
            @remove="handleMainImageRemove"
          >
            <div v-if="mainImageList.length < 1">
              <LoadingOutlined v-if="uploadingMain" />
              <PlusOutlined v-else />
              <div style="margin-top: 8px">上传主图</div>
            </div>
          </a-upload>
        </a-form-item>
        <a-form-item label="商品轮播图">
          <a-upload
            v-model:file-list="sliderImageList"
            list-type="picture-card"
            accept="image/*"
            :max-count="5"
            :custom-request="handleSliderUpload"
            @remove="handleSliderRemove"
          >
            <div v-if="sliderImageList.length < 5">
              <LoadingOutlined v-if="uploadingSlider" />
              <PlusOutlined v-else />
              <div style="margin-top: 8px">上传轮播图</div>
            </div>
          </a-upload>
        </a-form-item>
        <a-form-item label="商品简介"><a-input v-model:value="form.storeInfo" /></a-form-item>
        <a-form-item label="关键词"><a-input v-model:value="form.keyword" /></a-form-item>
        <a-row :gutter="12">
          <a-col :span="12"><a-form-item label="售价" :label-col="{ span: 10 }" :wrapper-col="{ span: 14 }"><a-input-number v-model:value="form.price" :min="0" :precision="2" style="width: 100%" /></a-form-item></a-col>
          <a-col :span="12"><a-form-item label="原价" :label-col="{ span: 10 }" :wrapper-col="{ span: 14 }"><a-input-number v-model:value="form.otPrice" :min="0" :precision="2" style="width: 100%" /></a-form-item></a-col>
          <a-col :span="12"><a-form-item label="成本价" :label-col="{ span: 10 }" :wrapper-col="{ span: 14 }"><a-input-number v-model:value="form.cost" :min="0" :precision="2" style="width: 100%" /></a-form-item></a-col>
          <a-col :span="12"><a-form-item label="库存" :label-col="{ span: 10 }" :wrapper-col="{ span: 14 }"><a-input-number v-model:value="form.stock" :min="0" style="width: 100%" /></a-form-item></a-col>
        </a-row>
        <a-form-item label="标签">
          <a-space>
            <a-checkbox v-model:checked="form.isShow">上架</a-checkbox>
            <a-checkbox v-model:checked="form.isHot">热卖</a-checkbox>
            <a-checkbox v-model:checked="form.isNew">新品</a-checkbox>
            <a-checkbox v-model:checked="form.isBest">精品</a-checkbox>
            <a-checkbox v-model:checked="form.isBenefit">优惠</a-checkbox>
            <a-checkbox v-model:checked="form.isPostage">包邮</a-checkbox>
          </a-space>
        </a-form-item>
        <a-form-item label="商品详情">
          <RichEditor v-model="form.description" />
        </a-form-item>
      </a-form>
    </a-modal>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { PlusOutlined, LoadingOutlined } from '@ant-design/icons-vue'
import {
  getProductList, getProductHeaders, getProductInfo, saveProduct, updateProduct,
  deleteProduct, putOnShell, offShell, getCategoryTree, exportProductsCsv
} from '@/api/shop/product'
import { uploadAdminImage } from '@/api/shop/content'
import RichEditor from '@/components/RichEditor.vue'

const headers = ref([])
const categoryTree = ref([])
const list = ref([])
const loading = ref(false)
const saving = ref(false)
const modalOpen = ref(false)
const uploadingMain = ref(false)
const uploadingSlider = ref(false)
const mainImageList = ref([])
const sliderImageList = ref([])

const query = reactive({ type: 1, cateId: undefined, keywords: '', page: 1, size: 20 })
const pagination = reactive({ current: 1, pageSize: 20, total: 0, showSizeChanger: true })

const defaultForm = () => ({
  id: null, image: '', sliderImage: '[]', storeName: '', storeInfo: '', keyword: '', barCode: '',
  categoryId: undefined, price: 0, vipPrice: 0, otPrice: 0, cost: 0, postage: 0, unitName: '件',
  sort: 0, stock: 100, isShow: true, isHot: false, isBenefit: false, isBest: false, isNew: false,
  isPostage: true, giveIntegral: 0, isGood: false, ficti: 0, videoLink: '', specType: 0, description: '',
  attr: [], attrValue: []
})
const form = reactive(defaultForm())

const columns = [
  { title: '主图', key: 'image', width: 70 },
  { title: '商品名称', dataIndex: 'storeName', key: 'storeName' },
  { title: '售价', key: 'price', width: 100 },
  { title: '销量', dataIndex: 'sales', key: 'sales', width: 80 },
  { title: '库存', dataIndex: 'stock', key: 'stock', width: 80 },
  { title: '排序', dataIndex: 'sort', key: 'sort', width: 80 },
  { title: '状态', key: 'isShow', width: 100 },
  { title: '操作', key: 'action', width: 130 }
]

async function loadData() {
  loading.value = true
  try {
    const [h, res] = await Promise.all([
      getProductHeaders(),
      getProductList({ type: query.type, cateId: query.cateId, keywords: query.keywords, page: pagination.current, size: pagination.pageSize })
    ])
    headers.value = h || []
    list.value = res?.items || []
    pagination.total = res?.total || 0
  } finally {
    loading.value = false
  }
}

function handleSearch() {
  pagination.current = 1
  loadData()
}

function handleTableChange(pag) {
  pagination.current = pag.current
  pagination.pageSize = pag.pageSize
  loadData()
}

async function openModal(record) {
  Object.assign(form, defaultForm())
  mainImageList.value = []
  sliderImageList.value = []
  if (record?.id) {
    const detail = await getProductInfo(record.id)
    Object.assign(form, detail)
    if (detail?.image) {
      mainImageList.value = [{ uid: '-1', name: 'main', status: 'done', url: detail.image }]
    }
    try {
      const arr = JSON.parse(detail?.sliderImage || '[]')
      if (Array.isArray(arr)) {
        sliderImageList.value = arr.map((url, i) => ({ uid: `-${i + 2}`, name: `slider-${i + 1}`, status: 'done', url }))
      }
    } catch {
      sliderImageList.value = []
    }
  }
  modalOpen.value = true
}

async function handleMainImageUpload({ file, onSuccess, onError }) {
  uploadingMain.value = true
  try {
    const fd = new FormData()
    fd.append('multipart', file)
    const res = await uploadAdminImage(fd)
    if (res?.url) {
      form.image = res.url
      mainImageList.value = [{ uid: file.uid, name: file.name, status: 'done', url: res.url }]
      onSuccess?.(res)
    }
  } catch (e) {
    onError?.(e)
  } finally {
    uploadingMain.value = false
  }
}

function handleMainImageRemove() {
  form.image = ''
  mainImageList.value = []
}

async function handleSliderUpload({ file, onSuccess, onError }) {
  uploadingSlider.value = true
  try {
    const fd = new FormData()
    fd.append('multipart', file)
    const res = await uploadAdminImage(fd)
    if (res?.url) {
      const next = [...sliderImageList.value.filter(i => i.status === 'done'), { uid: file.uid, name: file.name, status: 'done', url: res.url }]
      sliderImageList.value = next
      form.sliderImage = JSON.stringify(next.map(i => i.url))
      onSuccess?.(res)
    }
  } catch (e) {
    onError?.(e)
  } finally {
    uploadingSlider.value = false
  }
}

function handleSliderRemove(file) {
  const next = sliderImageList.value.filter(i => i.uid !== file.uid)
  sliderImageList.value = next
  form.sliderImage = JSON.stringify(next.map(i => i.url))
}

async function handleSave() {
  if (!form.storeName || !form.categoryId) {
    message.warning('请填写商品名称并选择分类')
    return
  }
  saving.value = true
  try {
    if (form.id) await updateProduct(form)
    else await saveProduct(form)
    message.success('保存成功')
    modalOpen.value = false
    loadData()
  } finally {
    saving.value = false
  }
}

async function toggleShow(record, checked) {
  if (checked) await putOnShell(record.id)
  else await offShell(record.id)
  message.success('状态已更新')
  loadData()
}

async function handleDelete(id) {
  await deleteProduct(id)
  message.success('删除成功')
  loadData()
}

async function handleExport() {
  const blob = await exportProductsCsv()
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = 'products.csv'
  a.click()
  URL.revokeObjectURL(url)
}

onMounted(async () => {
  try {
    categoryTree.value = (await getCategoryTree({ type: 1 })) || []
    await loadData()
  } catch {
    // 错误提示已由 request.js 拦截器统一处理
  }
})
</script>
