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
            @change="handleSearch"
          />
        </a-form-item>
        <a-form-item label="关键词">
          <a-input v-model:value="query.keywords" placeholder="商品名称 / 关键词" allow-clear style="width: 220px" @pressEnter="handleSearch" />
        </a-form-item>
        <a-form-item>
          <a-space>
            <a-button type="primary" @click="handleSearch">查询</a-button>
            <a-button @click="handleReset">重置</a-button>
            <a-button type="primary" ghost @click="openModal(null, false)">新增商品</a-button>
            <a-button @click="openImport">商品采集</a-button>
            <a-button @click="handleExport">导出 CSV</a-button>
          </a-space>
        </a-form-item>
      </a-form>

      <a-table :columns="columns" :data-source="list" :loading="loading" :pagination="pagination" row-key="id" @change="handleTableChange">
        <template #expandedRowRender="{ record }">
          <a-descriptions size="small" :column="4">
            <a-descriptions-item label="原价">¥{{ Number(record.otPrice || 0).toFixed(2) }}</a-descriptions-item>
            <a-descriptions-item label="成本价">¥{{ Number(record.cost || 0).toFixed(2) }}</a-descriptions-item>
            <a-descriptions-item label="虚拟销量">{{ record.ficti || 0 }}</a-descriptions-item>
            <a-descriptions-item label="创建时间">{{ record.createdAt ? String(record.createdAt).slice(0, 19).replace('T', ' ') : '-' }}</a-descriptions-item>
          </a-descriptions>
        </template>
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
              <a-button type="link" size="small" @click="openModal(record, true)">详情</a-button>
              <a-button type="link" size="small" @click="openModal(record, false)">编辑</a-button>
              <a-button type="link" size="small" @click="openStockModal(record)">改库存</a-button>
              <a-popconfirm title="确定删除该商品吗？" @confirm="handleDelete(record.id)">
                <a-button type="link" size="small" danger>删除</a-button>
              </a-popconfirm>
            </a-space>
          </template>
        </template>
      </a-table>
    </a-card>

    <!-- 新增/编辑/详情弹窗 -->
    <a-modal
      v-model:open="modalOpen"
      :title="readonly ? '商品详情' : (form.id ? '编辑商品' : '新增商品')"
      width="980px"
      :confirm-loading="saving"
      :footer="readonly ? null : undefined"
      destroy-on-close
      @ok="handleSave"
    >
      <a-form :model="form" :label-col="{ span: 4 }" :wrapper-col="{ span: 19 }" :disabled="readonly">
        <a-tabs v-model:activeKey="modalTab">
          <a-tab-pane key="base" tab="基础信息">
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
                <div v-if="mainImageList.length < 1 && !readonly">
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
                <div v-if="sliderImageList.length < 5 && !readonly">
                  <LoadingOutlined v-if="uploadingSlider" />
                  <PlusOutlined v-else />
                  <div style="margin-top: 8px">上传轮播图</div>
                </div>
              </a-upload>
            </a-form-item>
            <a-form-item label="商品简介"><a-input v-model:value="form.storeInfo" /></a-form-item>
            <a-row :gutter="12">
              <a-col :span="12"><a-form-item label="关键词" :label-col="{ span: 8 }" :wrapper-col="{ span: 16 }"><a-input v-model:value="form.keyword" /></a-form-item></a-col>
              <a-col :span="12"><a-form-item label="单位" :label-col="{ span: 8 }" :wrapper-col="{ span: 16 }"><a-input v-model:value="form.unitName" /></a-form-item></a-col>
              <a-col :span="12"><a-form-item label="排序" :label-col="{ span: 8 }" :wrapper-col="{ span: 16 }"><a-input-number v-model:value="form.sort" :min="0" style="width: 100%" /></a-form-item></a-col>
              <a-col :span="12"><a-form-item label="虚拟销量" :label-col="{ span: 8 }" :wrapper-col="{ span: 16 }"><a-input-number v-model:value="form.ficti" :min="0" style="width: 100%" /></a-form-item></a-col>
            </a-row>
            <a-form-item label="标签">
              <a-space wrap>
                <a-checkbox v-model:checked="form.isShow">上架</a-checkbox>
                <a-checkbox v-model:checked="form.isHot">热卖</a-checkbox>
                <a-checkbox v-model:checked="form.isNew">新品</a-checkbox>
                <a-checkbox v-model:checked="form.isBest">精品</a-checkbox>
                <a-checkbox v-model:checked="form.isBenefit">优惠</a-checkbox>
                <a-checkbox v-model:checked="form.isGood">优品推荐</a-checkbox>
                <a-checkbox v-model:checked="form.isPostage">包邮</a-checkbox>
              </a-space>
            </a-form-item>
          </a-tab-pane>

          <a-tab-pane key="spec" tab="规格与库存">
            <a-form-item label="规格类型">
              <a-radio-group v-model:value="form.specType">
                <a-radio :value="0">单规格</a-radio>
                <a-radio :value="1">多规格</a-radio>
              </a-radio-group>
            </a-form-item>

            <template v-if="form.specType === 0">
              <a-row :gutter="12">
                <a-col :span="12"><a-form-item label="售价" :label-col="{ span: 8 }" :wrapper-col="{ span: 16 }"><a-input-number v-model:value="form.price" :min="0" :precision="2" style="width: 100%" /></a-form-item></a-col>
                <a-col :span="12"><a-form-item label="原价" :label-col="{ span: 8 }" :wrapper-col="{ span: 16 }"><a-input-number v-model:value="form.otPrice" :min="0" :precision="2" style="width: 100%" /></a-form-item></a-col>
                <a-col :span="12"><a-form-item label="成本价" :label-col="{ span: 8 }" :wrapper-col="{ span: 16 }"><a-input-number v-model:value="form.cost" :min="0" :precision="2" style="width: 100%" /></a-form-item></a-col>
                <a-col :span="12"><a-form-item label="会员价" :label-col="{ span: 8 }" :wrapper-col="{ span: 16 }"><a-input-number v-model:value="form.vipPrice" :min="0" :precision="2" style="width: 100%" /></a-form-item></a-col>
                <a-col :span="12"><a-form-item label="库存" :label-col="{ span: 8 }" :wrapper-col="{ span: 16 }"><a-input-number v-model:value="form.stock" :min="0" style="width: 100%" /></a-form-item></a-col>
                <a-col :span="12"><a-form-item label="邮费" :label-col="{ span: 8 }" :wrapper-col="{ span: 16 }"><a-input-number v-model:value="form.postage" :min="0" :precision="2" style="width: 100%" /></a-form-item></a-col>
                <a-col :span="12"><a-form-item label="赠送积分" :label-col="{ span: 8 }" :wrapper-col="{ span: 16 }"><a-input-number v-model:value="form.giveIntegral" :min="0" style="width: 100%" /></a-form-item></a-col>
                <a-col :span="12"><a-form-item label="条形码" :label-col="{ span: 8 }" :wrapper-col="{ span: 16 }"><a-input v-model:value="form.barCode" /></a-form-item></a-col>
              </a-row>
            </template>

            <template v-else>
              <a-form-item label="选择规格模板">
                <a-space>
                  <a-select v-model:value="selectedRuleId" placeholder="选择已有规格模板" style="width: 240px" allow-clear>
                    <a-select-option v-for="r in ruleList" :key="r.id" :value="r.id">{{ r.ruleName }}</a-select-option>
                  </a-select>
                  <a-button @click="applyRuleTemplate">套用模板</a-button>
                  <a-button type="dashed" @click="addAttrRow">添加规格项</a-button>
                  <a-button type="primary" ghost @click="generateSkus">生成 SKU</a-button>
                </a-space>
              </a-form-item>

              <a-form-item label="规格项">
                <div v-for="(attrItem, idx) in form.attr" :key="idx" style="display: flex; gap: 8px; margin-bottom: 8px;">
                  <a-input v-model:value="attrItem.attrName" placeholder="规格名 (如 颜色)" style="width: 160px" />
                  <a-input v-model:value="attrItem.attrValues" placeholder="规格值逗号分隔 (如 红,蓝)" style="flex: 1" />
                  <a-button danger @click="form.attr.splice(idx, 1)">删除</a-button>
                </div>
              </a-form-item>

              <a-form-item label="SKU 明细">
                <a-table :columns="skuColumns" :data-source="form.attrValue" :pagination="false" size="small" row-key="suk" bordered>
                  <template #bodyCell="{ column, record }">
                    <template v-if="column.key === 'price'">
                      <a-input-number v-model:value="record.price" :min="0" :precision="2" size="small" style="width: 85px" />
                    </template>
                    <template v-else-if="column.key === 'otPrice'">
                      <a-input-number v-model:value="record.otPrice" :min="0" :precision="2" size="small" style="width: 85px" />
                    </template>
                    <template v-else-if="column.key === 'cost'">
                      <a-input-number v-model:value="record.cost" :min="0" :precision="2" size="small" style="width: 85px" />
                    </template>
                    <template v-else-if="column.key === 'stock'">
                      <a-input-number v-model:value="record.stock" :min="0" size="small" style="width: 75px" />
                    </template>
                  </template>
                </a-table>
              </a-form-item>
            </template>
          </a-tab-pane>

          <a-tab-pane key="detail" tab="商品详情">
            <a-form-item label="商品详情" :label-col="{ span: 3 }" :wrapper-col="{ span: 20 }">
              <RichEditor v-model="form.description" />
            </a-form-item>
          </a-tab-pane>
        </a-tabs>
      </a-form>
    </a-modal>

    <!-- 快速改库存弹窗 -->
    <a-modal v-model:open="stockOpen" title="快速调整库存" @ok="submitStock">
      <a-form :model="stockForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="商品名称">{{ stockForm.storeName }}</a-form-item>
        <a-form-item label="调整方式">
          <a-radio-group v-model:value="stockForm.type">
            <a-radio :value="1">增加库存</a-radio>
            <a-radio :value="2">减少库存</a-radio>
          </a-radio-group>
        </a-form-item>
        <a-form-item label="数量">
          <a-input-number v-model:value="stockForm.num" :min="1" style="width: 100%" />
        </a-form-item>
      </a-form>
    </a-modal>

    <!-- 商品采集弹窗 -->
    <a-modal v-model:open="importOpen" title="商品采集" :confirm-loading="importing" @ok="submitImport">
      <a-form :label-col="{ span: 5 }" :wrapper-col="{ span: 18 }">
        <a-form-item label="商品链接" required>
          <a-input v-model:value="importUrl" placeholder="输入电商平台商品详情页 URL" />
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
  deleteProduct, putOnShell, offShell, getCategoryTree, exportProductsCsv,
  updateProductStock, importProduct, getRuleList
} from '@/api/shop/product'
import { uploadAdminImage } from '@/api/shop/content'
import RichEditor from '@/components/RichEditor.vue'

const headers = ref([])
const categoryTree = ref([])
const ruleList = ref([])
const selectedRuleId = ref(undefined)
const list = ref([])
const loading = ref(false)
const saving = ref(false)
const modalOpen = ref(false)
const readonly = ref(false)
const modalTab = ref('base')
const uploadingMain = ref(false)
const uploadingSlider = ref(false)
const mainImageList = ref([])
const sliderImageList = ref([])

const stockOpen = ref(false)
const stockForm = reactive({ id: null, storeName: '', type: 1, num: 10 })

const importOpen = ref(false)
const importing = ref(false)
const importUrl = ref('')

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
  { title: '操作', key: 'action', width: 220 }
]

const skuColumns = [
  { title: '规格值', dataIndex: 'suk', key: 'suk' },
  { title: '售价', key: 'price', width: 105 },
  { title: '原价', key: 'otPrice', width: 105 },
  { title: '成本价', key: 'cost', width: 105 },
  { title: '库存', key: 'stock', width: 95 }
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

function handleReset() {
  query.cateId = undefined
  query.keywords = ''
  handleSearch()
}

function handleTableChange(pag) {
  pagination.current = pag.current
  pagination.pageSize = pag.pageSize
  loadData()
}

async function openModal(record, isReadonly = false) {
  readonly.value = isReadonly
  modalTab.value = 'base'
  selectedRuleId.value = undefined
  Object.assign(form, defaultForm())
  mainImageList.value = []
  sliderImageList.value = []
  if (record?.id) {
    const detail = await getProductInfo(record.id)
    Object.assign(form, detail)
    form.attr = Array.isArray(detail?.attr) ? detail.attr.map(a => ({ ...a })) : []
    form.attrValue = Array.isArray(detail?.attrValue) ? detail.attrValue.map(v => ({ ...v })) : []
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

function applyRuleTemplate() {
  const rule = ruleList.value.find(r => r.id === selectedRuleId.value)
  if (!rule) return
  try {
    const parsed = JSON.parse(rule.ruleValue || '[]')
    if (Array.isArray(parsed)) {
      form.attr = parsed.map(item => ({
        attrName: item.value || '',
        attrValues: Array.isArray(item.detail) ? item.detail.join(',') : ''
      }))
      generateSkus()
    }
  } catch {
    message.warning('规格模板格式无效')
  }
}

function addAttrRow() {
  form.attr.push({ attrName: '', attrValues: '' })
}

function generateSkus() {
  const groups = form.attr
    .map(a => (a.attrValues || '').split(',').map(s => s.trim()).filter(Boolean))
    .filter(g => g.length > 0)
  if (!groups.length) {
    form.attrValue = []
    return
  }
  const combos = groups.reduce((acc, curr) => acc.flatMap(a => curr.map(b => `${a},${b}`)))
  const existing = new Map(form.attrValue.map(v => [v.suk, v]))
  form.attrValue = combos.map(suk => existing.get(suk) || ({
    suk,
    stock: form.stock || 0,
    price: form.price || 0,
    cost: form.cost || 0,
    otPrice: form.otPrice || 0,
    image: form.image || '',
    barCode: '',
    weight: 0,
    volume: 0
  }))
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

function openStockModal(record) {
  stockForm.id = record.id
  stockForm.storeName = record.storeName
  stockForm.type = 1
  stockForm.num = 10
  stockOpen.value = true
}

async function submitStock() {
  await updateProductStock({ idList: stockForm.id, num: stockForm.num, type: stockForm.type })
  message.success('库存已更新')
  stockOpen.value = false
  loadData()
}

function openImport() {
  importUrl.value = ''
  importOpen.value = true
}

async function submitImport() {
  if (!importUrl.value) return message.warning('请输入商品链接')
  importing.value = true
  try {
    const imported = await importProduct(importUrl.value)
    importOpen.value = false
    message.success('采集成功，请完善信息后保存')
    await openModal(null, false)
    if (imported) Object.assign(form, imported, { id: null })
  } finally {
    importing.value = false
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
    const [cats, rules] = await Promise.all([
      getCategoryTree({ type: 1 }),
      getRuleList({ page: 1, size: 100 }).catch(() => ({ items: [] }))
    ])
    categoryTree.value = cats || []
    ruleList.value = rules?.items || []
    await loadData()
  } catch {
    // 错误提示已由 request.js 拦截器统一处理
  }
})
</script>
