<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="typeTab" @change="loadData">
      <template #rightExtra>
        <a-button type="primary" @click="openNoticeModal(null)">新增通知模板</a-button>
      </template>
      <a-tab-pane key="all" tab="全部通知" />
      <a-tab-pane key="1" tab="站内/微信通知" />
      <a-tab-pane key="2" tab="短信通知" />
    </a-tabs>

    <a-table :data-source="notices" :columns="noticeCols" :loading="loading" row-key="id" :pagination="pagination" @change="handleTableChange">
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'type'">
          <a-tag :color="record.type === 2 ? 'orange' : 'blue'">{{ record.type === 2 ? '短信' : '通知' }}</a-tag>
        </template>
        <template v-else-if="column.key === 'status'">
          <a-switch :checked="record.status" checked-children="启用" un-checked-children="禁用" @change="(val) => toggleStatus(record, val)" />
        </template>
        <template v-else-if="column.key === 'action'">
          <a-space>
            <a-button type="link" size="small" @click="openNoticeModal(record)">编辑</a-button>
            <a-popconfirm title="确定删除该通知模板吗？" @confirm="removeNotice(record.id)">
              <a-button type="link" danger size="small">删除</a-button>
            </a-popconfirm>
          </a-space>
        </template>
      </template>
    </a-table>

    <a-modal v-model:open="noticeModal" :title="noticeForm.id ? '编辑通知模板' : '新增通知模板'" :confirm-loading="saving" @ok="submitNotice">
      <a-form :model="noticeForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="场景标识" required>
          <a-input v-model:value="noticeForm.mark" placeholder="如: order_pay_success" />
        </a-form-item>
        <a-form-item label="通知标题" required>
          <a-input v-model:value="noticeForm.title" placeholder="如: 订单支付成功通知" />
        </a-form-item>
        <a-form-item label="通知类型">
          <a-select v-model:value="noticeForm.type">
            <a-select-option :value="1">站内/微信通知</a-select-option>
            <a-select-option :value="2">短信通知</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item label="模板内容">
          <a-textarea v-model:value="noticeForm.content" :rows="4" placeholder="请输入通知内容或模板变量" />
        </a-form-item>
        <a-form-item label="启用状态">
          <a-switch v-model:checked="noticeForm.status" checked-children="启用" un-checked-children="禁用" />
        </a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getNoticeList, saveNotice, deleteNotice } from '@/api/shop/platform'

const loading = ref(false)
const saving = ref(false)
const typeTab = ref('all')
const notices = ref([])
const pagination = reactive({ current: 1, pageSize: 20, total: 0 })

const noticeModal = ref(false)
const noticeForm = reactive({ id: null, mark: '', title: '', content: '', type: 1, status: true })

const noticeCols = [
  { title: '场景标识', dataIndex: 'mark', width: 200 },
  { title: '通知标题', dataIndex: 'title', width: 200 },
  { title: '通知类型', key: 'type', width: 110 },
  { title: '模板内容', dataIndex: 'content', ellipsis: true },
  { title: '启用状态', key: 'status', width: 110 },
  { title: '操作', key: 'action', width: 130 }
]

async function loadData() {
  loading.value = true
  try {
    const type = typeTab.value === 'all' ? undefined : Number(typeTab.value)
    const res = await getNoticeList({ type, page: pagination.current, size: pagination.pageSize })
    notices.value = res?.items || []
    pagination.total = res?.total || 0
  } finally {
    loading.value = false
  }
}

function handleTableChange(pag) {
  pagination.current = pag.current
  pagination.pageSize = pag.pageSize
  loadData()
}

function openNoticeModal(r) {
  Object.assign(noticeForm, r ? { ...r } : { id: null, mark: '', title: '', content: '', type: typeTab.value === '2' ? 2 : 1, status: true })
  noticeModal.value = true
}

async function submitNotice() {
  if (!noticeForm.mark?.trim() || !noticeForm.title?.trim()) return message.warning('请输入场景标识和通知标题')
  saving.value = true
  try {
    await saveNotice(noticeForm)
    message.success('保存成功')
    noticeModal.value = false
    await loadData()
  } finally {
    saving.value = false
  }
}

async function toggleStatus(record, val) {
  await saveNotice({ ...record, status: val })
  record.status = val
  message.success(val ? '已启用' : '已禁用')
}

async function removeNotice(id) {
  await deleteNotice(id)
  message.success('删除成功')
  await loadData()
}

onMounted(loadData)
</script>
