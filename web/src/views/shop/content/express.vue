<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="handleTabChange">
      <template #rightExtra>
        <a-button v-if="activeTab === 'express'" type="primary" @click="openExpressModal(null)">新增物流公司</a-button>
        <a-button v-else type="primary" @click="openTplDrawer(null)">添加运费模板</a-button>
      </template>

      <a-tab-pane key="express" tab="物流公司">
        <div style="margin-bottom: 14px">
          <a-input-search v-model:value="expKeywords" placeholder="搜索物流公司名称或编码" style="width: 260px" allow-clear @search="searchExpress" />
        </div>
        <a-table
          :data-source="expressList"
          :columns="expCols"
          :loading="loading"
          row-key="id"
          :pagination="expPag"
          @change="handleExpTableChange"
        >
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'isShow'">
              <a-switch :checked="record.isShow" checked-children="开启" un-checked-children="关闭" @change="(val) => toggleExpressShow(record, val)" />
            </template>
            <template v-else-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openExpressModal(record)">编辑</a-button>
                <a-popconfirm title="确定删除该物流公司？" @confirm="removeExpress(record.id)">
                  <a-button type="link" danger size="small">删除</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>

      <a-tab-pane key="template" tab="运费模板">
        <div style="margin-bottom: 14px">
          <a-input-search v-model:value="tplKeywords" placeholder="请输入模板名称" style="width: 260px" allow-clear @search="searchTpl" />
        </div>
        <a-table
          :data-source="tplList"
          :columns="tplCols"
          :loading="loading"
          row-key="id"
          :pagination="tplPag"
          @change="handleTplTableChange"
        >
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'type'">
              <span>{{ ['', '按件数', '按重量', '按体积'][record.type] || '按件数' }}</span>
            </template>
            <template v-else-if="column.key === 'appoint'">
              <a-tag :color="record.appoint ? 'blue' : 'green'">{{ record.appoint ? '指定条件包邮' : '全国包邮' }}</a-tag>
            </template>
            <template v-else-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openTplDrawer(record)">编辑</a-button>
                <a-popconfirm title="确定删除该运费模板？" @confirm="removeTpl(record.id)">
                  <a-button type="link" danger size="small">删除</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>
    </a-tabs>

    <!-- 物流公司编辑/新增弹窗 -->
    <a-modal v-model:open="expModal" :title="expForm.id ? '编辑物流公司' : '新增物流公司'" :confirm-loading="saving" @ok="submitExpress">
      <a-form :model="expForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="公司编码" required>
          <a-input v-model:value="expForm.code" placeholder="如: SF" />
        </a-form-item>
        <a-form-item label="公司名称" required>
          <a-input v-model:value="expForm.name" placeholder="如: 顺丰速运" />
        </a-form-item>
        <a-form-item label="排序">
          <a-input-number v-model:value="expForm.sort" :min="0" :max="9999" style="width: 160px" />
        </a-form-item>
        <a-form-item label="是否启用">
          <a-radio-group v-model:value="expForm.isShow">
            <a-radio :value="true">开启</a-radio>
            <a-radio :value="false">关闭</a-radio>
          </a-radio-group>
        </a-form-item>
      </a-form>
    </a-modal>

    <!-- 运费模板右侧抽屉 (对齐 CRMEB creatTemplates.vue) -->
    <a-drawer
      v-model:open="tplDrawer"
      :title="tplForm.id ? '编辑运费模板' : '添加运费模板'"
      width="920"
      destroy-on-close
    >
      <a-form :model="tplForm" :label-col="{ span: 4 }" :wrapper-col="{ span: 19 }">
        <a-form-item label="模板名称" required>
          <a-input v-model:value="tplForm.name" placeholder="请输入模板名称" style="width: 360px" />
        </a-form-item>
        <a-form-item label="包邮方式">
          <a-radio-group v-model:value="tplForm.appoint" @change="onAppointChange">
            <a-radio :value="false">全国包邮</a-radio>
            <a-radio :value="true">指定条件包邮</a-radio>
          </a-radio-group>
        </a-form-item>
        <a-form-item label="排序">
          <a-input-number v-model:value="tplForm.sort" :min="0" :max="9999" style="width: 160px" />
        </a-form-item>

        <template v-if="tplForm.appoint">
          <a-form-item label="计费方式">
            <a-radio-group v-model:value="tplForm.type">
              <a-radio :value="1">按件数</a-radio>
              <a-radio :value="2">按重量</a-radio>
              <a-radio :value="3">按体积</a-radio>
            </a-radio-group>
          </a-form-item>

          <a-form-item label="配送区域及运费">
            <a-table :data-source="tplForm.regions" :columns="regionCols" :pagination="false" size="small" bordered row-key="_key">
              <template #bodyCell="{ column, record, index }">
                <template v-if="column.key === 'city'">
                  <a-select
                    v-model:value="record.cityId"
                    show-search
                    option-filter-prop="label"
                    placeholder="选择省份/城市"
                    style="width: 100%"
                    :options="cityOptions"
                    @change="(val, opt) => (record.title = opt?.label || '默认区域')"
                  />
                </template>
                <template v-else-if="column.key === 'first'">
                  <a-input-number v-model:value="record.first" :min="tplForm.type === 1 ? 1 : 0.1" :precision="tplForm.type === 1 ? 0 : 2" style="width: 100%" />
                </template>
                <template v-else-if="column.key === 'firstPrice'">
                  <a-input-number v-model:value="record.firstPrice" :min="0" :precision="2" style="width: 100%" />
                </template>
                <template v-else-if="column.key === 'renewal'">
                  <a-input-number v-model:value="record.renewal" :min="tplForm.type === 1 ? 1 : 0.1" :precision="tplForm.type === 1 ? 0 : 2" style="width: 100%" />
                </template>
                <template v-else-if="column.key === 'renewalPrice'">
                  <a-input-number v-model:value="record.renewalPrice" :min="0" :precision="2" style="width: 100%" />
                </template>
                <template v-else-if="column.key === 'action'">
                  <a-button v-if="index > 0 || tplForm.regions.length > 1" type="link" danger size="small" @click="tplForm.regions.splice(index, 1)">删除</a-button>
                </template>
              </template>
            </a-table>
            <a-button type="dashed" block style="margin-top: 8px" @click="addRegionRow">添加配送区域</a-button>
          </a-form-item>

          <a-form-item label="指定包邮区域">
            <a-table :data-source="tplForm.frees" :columns="freeCols" :pagination="false" size="small" bordered row-key="_key">
              <template #bodyCell="{ column, record, index }">
                <template v-if="column.key === 'city'">
                  <a-select
                    v-model:value="record.cityId"
                    show-search
                    option-filter-prop="label"
                    placeholder="选择包邮地区"
                    style="width: 100%"
                    :options="cityOptions"
                    @change="(val, opt) => (record.title = opt?.label || '指定地区')"
                  />
                </template>
                <template v-else-if="column.key === 'number'">
                  <a-input-number v-model:value="record.number" :min="1" :precision="0" style="width: 100%" />
                </template>
                <template v-else-if="column.key === 'price'">
                  <a-input-number v-model:value="record.price" :min="0" :precision="2" style="width: 100%" />
                </template>
                <template v-else-if="column.key === 'action'">
                  <a-button type="link" danger size="small" @click="tplForm.frees.splice(index, 1)">删除</a-button>
                </template>
              </template>
            </a-table>
            <a-button type="dashed" block style="margin-top: 8px" @click="addFreeRow">添加包邮区域</a-button>
          </a-form-item>
        </template>
      </a-form>

      <template #footer>
        <a-space style="float: right">
          <a-button @click="tplDrawer = false">取消</a-button>
          <a-button type="primary" :loading="saving" @click="submitTpl">保存模板</a-button>
        </a-space>
      </template>
    </a-drawer>
  </a-card>
</template>

<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import {
  getExpressList, saveExpress, deleteExpress,
  getShippingTemplates, saveShippingTemplate, deleteShippingTemplate,
  getShippingRegionList, getShippingFreeList, getCityTree
} from '@/api/shop/content'

const activeTab = ref('express')
const loading = ref(false)
const saving = ref(false)
const expKeywords = ref('')
const tplKeywords = ref('')
const expressList = ref([])
const tplList = ref([])
const expPag = reactive({ current: 1, pageSize: 20, total: 0 })
const tplPag = reactive({ current: 1, pageSize: 20, total: 0 })

const expModal = ref(false)
const expForm = reactive({ id: null, code: '', name: '', sort: 0, isShow: true })

const tplDrawer = ref(false)
const tplForm = reactive({
  id: null,
  name: '',
  type: 1,
  appoint: false,
  sort: 0,
  regions: [],
  frees: []
})

const cityOptions = ref([{ value: 0, label: '全国默认' }])

const expCols = [
  { title: '物流公司名称', dataIndex: 'name' },
  { title: '编码', dataIndex: 'code', width: 160 },
  { title: '排序', dataIndex: 'sort', width: 90 },
  { title: '是否显示', key: 'isShow', width: 110 },
  { title: '操作', key: 'action', width: 130 }
]

const tplCols = [
  { title: '模板名称', dataIndex: 'name' },
  { title: '计费方式', key: 'type', width: 120 },
  { title: '包邮方式', key: 'appoint', width: 140 },
  { title: '排序', dataIndex: 'sort', width: 90 },
  { title: '操作', key: 'action', width: 130 }
]

const unitLabel = computed(() => ['', '件', 'kg', 'm³'][tplForm.type] || '件')

const regionCols = computed(() => [
  { title: '送达到', key: 'city', width: 200 },
  { title: `首(${unitLabel.value})`, key: 'first', width: 110 },
  { title: '运费(元)', key: 'firstPrice', width: 110 },
  { title: `续(${unitLabel.value})`, key: 'renewal', width: 110 },
  { title: '续费(元)', key: 'renewalPrice', width: 110 },
  { title: '操作', key: 'action', width: 70 }
])

const freeCols = computed(() => [
  { title: '选择区域', key: 'city', width: 240 },
  { title: `包邮件数/量(${unitLabel.value})`, key: 'number', width: 150 },
  { title: '包邮金额(元)', key: 'price', width: 140 },
  { title: '操作', key: 'action', width: 70 }
])

async function loadData() {
  loading.value = true
  try {
    if (activeTab.value === 'express') {
      const res = await getExpressList({ keywords: expKeywords.value || undefined, page: expPag.current, size: expPag.pageSize })
      expressList.value = res?.items || []
      expPag.total = res?.total || 0
    } else {
      const res = await getShippingTemplates({ keywords: tplKeywords.value || undefined, page: tplPag.current, size: tplPag.pageSize })
      tplList.value = res?.items || []
      tplPag.total = res?.total || 0
    }
  } finally {
    loading.value = false
  }
}

function handleTabChange() {
  loadData()
}

function searchExpress() {
  expPag.current = 1
  loadData()
}

function searchTpl() {
  tplPag.current = 1
  loadData()
}

function handleExpTableChange(pag) {
  expPag.current = pag.current
  expPag.pageSize = pag.pageSize
  loadData()
}

function handleTplTableChange(pag) {
  tplPag.current = pag.current
  tplPag.pageSize = pag.pageSize
  loadData()
}

function openExpressModal(record) {
  Object.assign(
    expForm,
    record ? { ...record } : { id: null, code: '', name: '', sort: 0, isShow: true }
  )
  expModal.value = true
}

async function toggleExpressShow(record, val) {
  await saveExpress({ id: record.id, code: record.code, name: record.name, sort: record.sort ?? 0, isShow: val })
  record.isShow = val
  message.success(val ? '已开启' : '已关闭')
}

async function submitExpress() {
  if (!expForm.code?.trim() || !expForm.name?.trim()) return message.warning('请输入公司编码和名称')
  saving.value = true
  try {
    await saveExpress({ ...expForm, code: expForm.code.trim(), name: expForm.name.trim() })
    message.success('保存成功')
    expModal.value = false
    await loadData()
  } finally {
    saving.value = false
  }
}

async function removeExpress(id) {
  await deleteExpress(id)
  message.success('删除成功')
  await loadData()
}

async function ensureCitiesLoaded() {
  if (cityOptions.value.length > 1) return
  try {
    const tree = (await getCityTree()) || []
    const opts = [{ value: 0, label: '全国默认' }]
    for (const p of tree) {
      opts.push({ value: p.cityId, label: p.name })
      if (Array.isArray(p.child)) {
        for (const c of p.child) {
          opts.push({ value: c.cityId, label: `${p.name} / ${c.name}` })
        }
      }
    }
    cityOptions.value = opts
  } catch {
    // Fallback to default option
  }
}

function addRegionRow() {
  tplForm.regions.push({ _key: Date.now() + Math.random(), cityId: 0, title: '全国默认', first: 1, firstPrice: 0, renewal: 1, renewalPrice: 0 })
}

function addFreeRow() {
  tplForm.frees.push({ _key: Date.now() + Math.random(), cityId: 0, title: '全国默认', number: 1, price: 0 })
}

function onAppointChange(e) {
  if (e.target.value && tplForm.regions.length === 0) {
    addRegionRow()
  }
}

async function openTplDrawer(record) {
  await ensureCitiesLoaded()
  if (record) {
    const [regions, frees] = await Promise.all([
      getShippingRegionList(record.id),
      getShippingFreeList(record.id)
    ])
    Object.assign(tplForm, {
      id: record.id,
      name: record.name,
      type: record.type || 1,
      appoint: !!record.appoint,
      sort: record.sort ?? 0,
      regions: (regions || []).map((r, idx) => ({ ...r, _key: r.id || idx })),
      frees: (frees || []).map((f, idx) => ({ ...f, _key: f.id || idx }))
    })
  } else {
    Object.assign(tplForm, {
      id: null,
      name: '',
      type: 1,
      appoint: false,
      sort: 0,
      regions: [],
      frees: []
    })
  }
  tplDrawer.value = true
}

async function submitTpl() {
  if (!tplForm.name?.trim()) return message.warning('请输入模板名称')
  saving.value = true
  try {
    await saveShippingTemplate({
      id: tplForm.id,
      name: tplForm.name.trim(),
      type: tplForm.type,
      appoint: tplForm.appoint,
      sort: tplForm.sort,
      regions: tplForm.appoint
        ? tplForm.regions.map((r) => ({
            cityId: r.cityId ?? 0,
            first: Number(r.first ?? 1),
            firstPrice: Number(r.firstPrice ?? 0),
            renewal: Number(r.renewal ?? 1),
            renewalPrice: Number(r.renewalPrice ?? 0),
            title: r.title || '全国默认'
          }))
        : [],
      frees: tplForm.appoint
        ? tplForm.frees.map((f) => ({
            cityId: f.cityId ?? 0,
            number: Number(f.number ?? 1),
            price: Number(f.price ?? 0),
            title: f.title || '指定地区'
          }))
        : []
    })
    message.success('保存成功')
    tplDrawer.value = false
    await loadData()
  } finally {
    saving.value = false
  }
}

async function removeTpl(id) {
  await deleteShippingTemplate(id)
  message.success('删除成功')
  await loadData()
}

onMounted(loadData)
</script>
