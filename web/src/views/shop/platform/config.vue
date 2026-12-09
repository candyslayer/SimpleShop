<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="loadData">
      <template #rightExtra>
        <a-button v-if="activeTab === 'config'" type="primary" @click="openCfgModal(null)">新增配置</a-button>
        <a-button v-else-if="activeTab === 'group'" type="primary" @click="openGroupModal(null)">新增组合数据</a-button>
        <a-button v-else type="primary" @click="openNoticeModal(null)">新增通知模板</a-button>
      </template>
      <a-tab-pane key="config" tab="系统键值配置">
        <a-table :data-source="configs" :columns="cfgCols" :loading="loading" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-button type="link" size="small" @click="openCfgModal(record)">编辑</a-button>
            </template>
          </template>
        </a-table>
      </a-tab-pane>

      <a-tab-pane key="group" tab="组合数据">
        <a-table :data-source="groups" :columns="groupCols" :loading="loading" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openGroupModal(record)">编辑</a-button>
                <a-popconfirm title="确定删除该组合数据吗？" @confirm="removeGroup(record.id)">
                  <a-button type="link" danger size="small">删除</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>

      <a-tab-pane key="notice" tab="通知模板">
        <a-table :data-source="notices" :columns="noticeCols" :loading="loading" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openNoticeModal(record)">编辑</a-button>
                <a-popconfirm title="确定删除该通知模板吗？" @confirm="removeNotice(record.id)">
                  <a-button type="link" danger size="small">删除</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>
    </a-tabs>

    <a-modal v-model:open="cfgModal" :title="cfgIsEdit ? '编辑配置' : '新增配置'" :confirm-loading="saving" @ok="saveCfg">
      <a-form :model="cfgForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="配置 Key" required>
          <a-input v-model:value="cfgForm.key" :disabled="cfgIsEdit" placeholder="如: site_name" />
        </a-form-item>
        <a-form-item label="配置 Value" required>
          <a-textarea v-model:value="cfgForm.value" :rows="3" placeholder="请输入配置值" />
        </a-form-item>
      </a-form>
    </a-modal>

    <a-modal v-model:open="groupModal" :title="groupForm.id ? '编辑组合数据' : '新增组合数据'" :confirm-loading="saving" @ok="submitGroup">
      <a-form :model="groupForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="名称" required><a-input v-model:value="groupForm.name" /></a-form-item>
        <a-form-item label="说明"><a-input v-model:value="groupForm.info" /></a-form-item>
      </a-form>
    </a-modal>

    <a-modal v-model:open="noticeModal" :title="noticeForm.id ? '编辑通知模板' : '新增通知模板'" :confirm-loading="saving" @ok="submitNotice">
      <a-form :model="noticeForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="标识" required><a-input v-model:value="noticeForm.mark" placeholder="如: order_pay_success" /></a-form-item>
        <a-form-item label="标题" required><a-input v-model:value="noticeForm.title" /></a-form-item>
        <a-form-item label="内容"><a-textarea v-model:value="noticeForm.content" :rows="3" /></a-form-item>
        <a-form-item label="类型">
          <a-select v-model:value="noticeForm.type">
            <a-select-option :value="1">通知</a-select-option>
            <a-select-option :value="2">短信</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item label="启用"><a-switch v-model:checked="noticeForm.status" /></a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import {
  getConfigInfo, saveConfigUniq,
  getGroupList, saveGroup, deleteGroup,
  getNoticeList, saveNotice, deleteNotice
} from '@/api/shop/platform'

const activeTab = ref('config')
const loading = ref(false)
const saving = ref(false)
const configs = ref([])
const groups = ref([])
const notices = ref([])

const cfgModal = ref(false)
const cfgIsEdit = ref(false)
const cfgForm = reactive({ key: '', value: '' })
const groupModal = ref(false)
const groupForm = reactive({ id: null, name: '', info: '', formId: null })
const noticeModal = ref(false)
const noticeForm = reactive({ id: null, mark: '', title: '', content: '', type: 1, status: true })

const cfgCols = [
  { title: '配置 Key', dataIndex: 'name' },
  { title: '配置 Value', dataIndex: 'value' },
  { title: '操作', key: 'action', width: 100 }
]
const groupCols = [
  { title: '名称', dataIndex: 'name' },
  { title: '说明', dataIndex: 'info' },
  { title: '操作', key: 'action', width: 140 }
]
const noticeCols = [
  { title: '标识', dataIndex: 'mark' },
  { title: '标题', dataIndex: 'title' },
  { title: '内容', dataIndex: 'content' },
  { title: '操作', key: 'action', width: 140 }
]

async function loadData() {
  loading.value = true
  try {
    if (activeTab.value === 'config') configs.value = (await getConfigInfo({})) || []
    else if (activeTab.value === 'group') groups.value = (await getGroupList({ page: 1, size: 50 }))?.items || []
    else notices.value = (await getNoticeList({ page: 1, size: 50 }))?.items || []
  } finally {
    loading.value = false
  }
}

function openCfgModal(record) {
  cfgIsEdit.value = !!record
  cfgForm.key = record?.name || ''
  cfgForm.value = record?.value || ''
  cfgModal.value = true
}

async function saveCfg() {
  if (!cfgForm.key?.trim()) return message.warning('请输入配置 Key')
  saving.value = true
  try {
    await saveConfigUniq(cfgForm.key.trim(), cfgForm.value ?? '')
    message.success('配置已保存')
    cfgModal.value = false
    await loadData()
  } finally {
    saving.value = false
  }
}

function openGroupModal(r) {
  Object.assign(groupForm, r ? { ...r } : { id: null, name: '', info: '', formId: null })
  groupModal.value = true
}

async function submitGroup() {
  if (!groupForm.name?.trim()) return message.warning('请输入名称')
  saving.value = true
  try {
    await saveGroup(groupForm)
    message.success('保存成功')
    groupModal.value = false
    await loadData()
  } finally {
    saving.value = false
  }
}

async function removeGroup(id) {
  await deleteGroup(id)
  message.success('删除成功')
  await loadData()
}

function openNoticeModal(r) {
  Object.assign(noticeForm, r ? { ...r } : { id: null, mark: '', title: '', content: '', type: 1, status: true })
  noticeModal.value = true
}

async function submitNotice() {
  if (!noticeForm.mark?.trim() || !noticeForm.title?.trim()) return message.warning('请输入标识和标题')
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

async function removeNotice(id) {
  await deleteNotice(id)
  message.success('删除成功')
  await loadData()
}

onMounted(loadData)
</script>
