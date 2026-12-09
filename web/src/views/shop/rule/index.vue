<template>
  <a-card :bordered="false" title="商品规格模板">
    <template #extra><a-button type="primary" @click="openModal(null)">新增规格</a-button></template>
    <a-table :columns="columns" :data-source="list" :loading="loading" :pagination="pagination" row-key="id" @change="handleTableChange">
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'action'">
          <a-space>
            <a-button type="link" size="small" @click="openModal(record)">编辑</a-button>
            <a-popconfirm title="确定删除？" @confirm="handleDelete(record.id)">
              <a-button type="link" size="small" danger>删除</a-button>
            </a-popconfirm>
          </a-space>
        </template>
      </template>
    </a-table>
    <a-modal v-model:open="modalOpen" :title="form.id ? '编辑规格' : '新增规格'" @ok="handleSave">
      <a-form :model="form" :label-col="{ span: 5 }" :wrapper-col="{ span: 18 }">
        <a-form-item label="规格名称" required><a-input v-model:value="form.ruleName" /></a-form-item>
        <a-form-item label="规格值 JSON" required><a-textarea v-model:value="form.ruleValue" :rows="4" /></a-form-item>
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
const pagination = reactive({ current: 1, pageSize: 20, total: 0 })
const form = reactive({ id: null, ruleName: '', ruleValue: '[{"value":"颜色","detail":["红","蓝"]}]' })

const columns = [
  { title: '规格名称', dataIndex: 'ruleName', key: 'ruleName', width: 200 },
  { title: '规格值', dataIndex: 'ruleValue', key: 'ruleValue' },
  { title: '操作', key: 'action', width: 130 }
]

async function loadData() {
  loading.value = true
  try {
    const res = await getRuleList({ page: pagination.current, size: pagination.pageSize })
    list.value = res?.items || []
    pagination.total = res?.total || 0
  } finally { loading.value = false }
}

const handleTableChange = (p) => { pagination.current = p.current; loadData() }
function openModal(r) {
  Object.assign(form, r ? { ...r } : { id: null, ruleName: '', ruleValue: '[{"value":"颜色","detail":["红","蓝"]}]' })
  modalOpen.value = true
}
async function handleSave() {
  if (form.id) await updateRule(form)
  else await saveRule(form)
  message.success('保存成功')
  modalOpen.value = false
  loadData()
}
async function handleDelete(id) {
  await deleteRules(id)
  message.success('删除成功')
  loadData()
}
onMounted(loadData)
</script>
