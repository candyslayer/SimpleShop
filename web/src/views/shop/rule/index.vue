<template>
  <a-card :bordered="false" title="商品规格模板">
    <a-form layout="inline" style="margin-bottom: 16px;">
      <a-form-item label="规格搜索">
        <a-input v-model:value="query.keywords" placeholder="请输入规格名称" allow-clear style="width: 220px" @pressEnter="handleSearch" />
      </a-form-item>
      <a-form-item>
        <a-space>
          <a-button type="primary" @click="handleSearch">搜索</a-button>
          <a-button @click="handleReset">重置</a-button>
          <a-button type="primary" ghost @click="openModal(null)">添加商品规格</a-button>
          <a-popconfirm title="确定批量删除选中的规格吗？" :disabled="!selectedRowKeys.length" @confirm="handleBatchDelete">
            <a-button danger :disabled="!selectedRowKeys.length">批量删除</a-button>
          </a-popconfirm>
        </a-space>
      </a-form-item>
    </a-form>

    <a-table
      :columns="columns"
      :data-source="list"
      :loading="loading"
      :pagination="pagination"
      :row-selection="{ selectedRowKeys, onChange: onSelectChange, preserveSelectedRowKeys: true }"
      row-key="id"
      @change="handleTableChange"
    >
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'specNames'">
          <a-tag v-for="(item, idx) in parseRuleValue(record.ruleValue)" :key="idx" color="blue">{{ item.value }}</a-tag>
        </template>
        <template v-else-if="column.key === 'specDetails'">
          <div v-for="(item, idx) in parseRuleValue(record.ruleValue)" :key="idx" style="line-height: 22px;">
            {{ (item.detail || []).join(', ') }}
          </div>
        </template>
        <template v-else-if="column.key === 'action'">
          <a-space>
            <a-button type="link" size="small" @click="openModal(record)">编辑</a-button>
            <a-popconfirm title="确定删除？" @confirm="handleDelete(record.id)">
              <a-button type="link" size="small" danger>删除</a-button>
            </a-popconfirm>
          </a-space>
        </template>
      </template>
    </a-table>

    <a-modal v-model:open="modalOpen" :title="form.id ? '编辑商品规格' : '添加商品规格'" width="680px" @ok="handleSave">
      <a-form :model="form" :label-col="{ span: 4 }" :wrapper-col="{ span: 19 }">
        <a-form-item label="规格名称" required>
          <a-input v-model:value="form.ruleName" placeholder="如：服装尺码颜色" />
        </a-form-item>
        <a-form-item label="规格设置" required>
          <div v-for="(attr, idx) in form.attrs" :key="idx" class="attr-card">
            <div class="attr-header">
              <a-input v-model:value="attr.value" placeholder="规格名 (如：颜色)" style="width: 180px" />
              <a-button type="link" danger size="small" @click="form.attrs.splice(idx, 1)">删除规格</a-button>
            </div>
            <div class="attr-tags">
              <a-tag v-for="(d, dIdx) in attr.detail" :key="dIdx" closable @close="attr.detail.splice(dIdx, 1)">
                {{ d }}
              </a-tag>
              <a-input-search
                v-model:value="attr.inputVal"
                placeholder="输入规格值后添加"
                enter-button="添加"
                size="small"
                style="width: 200px"
                @search="addDetail(attr)"
              />
            </div>
          </div>
          <a-button type="dashed" block @click="addAttrGroup">+ 添加新规格</a-button>
        </a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getRuleList, saveRule, updateRule, deleteRules } from '@/api/shop/product'

const list = ref([])
const loading = ref(false)
const modalOpen = ref(false)
const selectedRowKeys = ref([])
const query = reactive({ keywords: '' })
const pagination = reactive({ current: 1, pageSize: 20, total: 0 })
const form = reactive({ id: null, ruleName: '', attrs: [] })

const columns = [
  { title: '规格名称', dataIndex: 'ruleName', key: 'ruleName', width: 180 },
  { title: '商品规格', key: 'specNames', width: 200 },
  { title: '商品属性', key: 'specDetails' },
  { title: '操作', key: 'action', width: 130 }
]

function parseRuleValue(val) {
  try {
    const arr = JSON.parse(val || '[]')
    return Array.isArray(arr) ? arr : []
  } catch {
    return []
  }
}

async function loadData() {
  loading.value = true
  try {
    const res = await getRuleList({ keywords: query.keywords || undefined, page: pagination.current, size: pagination.pageSize })
    list.value = res?.items || []
    pagination.total = res?.total || 0
  } finally {
    loading.value = false
  }
}

const handleSearch = () => { pagination.current = 1; loadData() }
const handleReset = () => { query.keywords = ''; handleSearch() }
const handleTableChange = (p) => { pagination.current = p.current; loadData() }
const onSelectChange = (keys) => { selectedRowKeys.value = keys }

function addAttrGroup() {
  form.attrs.push({ value: '', detail: [], inputVal: '' })
}

function addDetail(attr) {
  const v = (attr.inputVal || '').trim()
  if (!v) return
  if (!attr.detail.includes(v)) attr.detail.push(v)
  attr.inputVal = ''
}

function openModal(r) {
  if (r) {
    form.id = r.id
    form.ruleName = r.ruleName
    form.attrs = parseRuleValue(r.ruleValue).map(item => ({
      value: item.value || '',
      detail: Array.isArray(item.detail) ? [...item.detail] : [],
      inputVal: ''
    }))
  } else {
    form.id = null
    form.ruleName = ''
    form.attrs = [{ value: '颜色', detail: ['红', '蓝'], inputVal: '' }]
  }
  modalOpen.value = true
}

async function handleSave() {
  if (!form.ruleName.trim()) return message.warning('请输入规格名称')
  const cleanAttrs = form.attrs
    .filter(a => a.value.trim() && a.detail.length > 0)
    .map(a => ({ value: a.value.trim(), detail: a.detail }))
  if (!cleanAttrs.length) return message.warning('请至少添加一个包含规格值的规格项')

  const payload = { id: form.id, ruleName: form.ruleName.trim(), ruleValue: JSON.stringify(cleanAttrs) }
  if (form.id) await updateRule(payload)
  else await saveRule(payload)
  message.success('保存成功')
  modalOpen.value = false
  loadData()
}

async function handleDelete(id) {
  await deleteRules(id)
  message.success('删除成功')
  loadData()
}

async function handleBatchDelete() {
  if (!selectedRowKeys.value.length) return
  await deleteRules(selectedRowKeys.value.join(','))
  message.success('批量删除成功')
  selectedRowKeys.value = []
  loadData()
}

onMounted(loadData)
</script>

<style scoped>
.attr-card {
  padding: 12px;
  border: 1px solid #f0f0f0;
  border-radius: 6px;
  margin-bottom: 10px;
  background: #fafafa;
}
.attr-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 8px;
}
.attr-tags {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
  align-items: center;
}
</style>
