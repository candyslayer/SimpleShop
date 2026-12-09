<template>
  <a-card :bordered="false">
    <div style="margin-bottom: 16px; display: flex; justify-content: space-between; align-items: center">
      <a-space>
        <a-input-search v-model:value="keywords" placeholder="搜索数据组名称" style="width: 240px" allow-clear @search="loadGroups" />
      </a-space>
      <a-button type="primary" @click="openGroupModal(null)">添加数据组</a-button>
    </div>

    <a-table :data-source="groups" :columns="groupCols" :loading="loading" row-key="id" :pagination="pagination" @change="handleTableChange">
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'action'">
          <a-space>
            <a-button type="link" size="small" @click="openDataDrawer(record)">数据列表</a-button>
            <a-button type="link" size="small" @click="openGroupModal(record)">编辑</a-button>
            <a-popconfirm title="确定删除该数据组吗？" @confirm="removeGroup(record.id)">
              <a-button type="link" danger size="small">删除</a-button>
            </a-popconfirm>
          </a-space>
        </template>
      </template>
    </a-table>

    <a-modal v-model:open="groupModal" :title="groupForm.id ? '编辑数据组' : '添加数据组'" :confirm-loading="saving" @ok="submitGroup">
      <a-form :model="groupForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="数据组名称" required>
          <a-input v-model:value="groupForm.name" placeholder="如: 首页轮播图" />
        </a-form-item>
        <a-form-item label="简介说明">
          <a-textarea v-model:value="groupForm.info" :rows="3" placeholder="请输入组合数据说明" />
        </a-form-item>
      </a-form>
    </a-modal>

    <a-drawer v-model:open="dataDrawer" :title="`组合数据列表 - ${currentGroup?.name || ''}`" width="780" destroy-on-close>
      <div style="margin-bottom: 12px; display: flex; justify-content: space-between">
        <span style="color: #8c8c8c">{{ currentGroup?.info || '管理该组合数据下的明细项' }}</span>
        <a-button type="primary" @click="openDataModal(null)">添加数据</a-button>
      </div>
      <a-table :data-source="groupDataList" :columns="dataCols" :loading="dataLoading" row-key="id" :pagination="false" size="small">
        <template #bodyCell="{ column, record }">
          <template v-if="column.key === 'status'">
            <a-switch :checked="record.status" @change="(checked) => toggleDataStatus(record, checked)" />
          </template>
          <template v-else-if="column.key === 'action'">
            <a-space>
              <a-button type="link" size="small" @click="openDataModal(record)">编辑</a-button>
              <a-popconfirm title="确定删除该条数据吗？" @confirm="removeGroupData(record.id)">
                <a-button type="link" danger size="small">删除</a-button>
              </a-popconfirm>
            </a-space>
          </template>
        </template>
      </a-table>

      <a-modal v-model:open="dataModal" :title="dataForm.id ? '编辑数据' : '添加数据'" :confirm-loading="saving" @ok="submitGroupData">
        <a-form :model="dataForm" :label-col="{ span: 5 }" :wrapper-col="{ span: 17 }">
          <a-form-item label="数据内容" required extra="支持 JSON 对象，如 {&quot;name&quot;:&quot;首页&quot;,&quot;pic&quot;:&quot;/uploads/...&quot;,&quot;url&quot;:&quot;/pages/index/index&quot;}">
            <a-textarea v-model:value="dataForm.value" :rows="6" placeholder='{"title":"","pic":"","url":""}' />
          </a-form-item>
          <a-form-item label="排序">
            <a-input-number v-model:value="dataForm.sort" :min="0" style="width: 140px" />
          </a-form-item>
          <a-form-item label="状态">
            <a-switch v-model:checked="dataForm.status" checked-children="显示" un-checked-children="隐藏" />
          </a-form-item>
        </a-form>
      </a-modal>
    </a-drawer>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import {
  getGroupList, saveGroup, deleteGroup,
  getGroupDataList, saveGroupData, deleteGroupData
} from '@/api/shop/platform'

const loading = ref(false)
const dataLoading = ref(false)
const saving = ref(false)
const keywords = ref('')
const groups = ref([])
const pagination = reactive({ current: 1, pageSize: 20, total: 0 })

const groupModal = ref(false)
const groupForm = reactive({ id: null, name: '', info: '', formId: null })

const dataDrawer = ref(false)
const currentGroup = ref(null)
const groupDataList = ref([])
const dataModal = ref(false)
const dataForm = reactive({ id: null, gid: null, value: '{}', sort: 0, status: true })

const groupCols = [
  { title: '数据组名称', dataIndex: 'name', width: 220 },
  { title: '简介说明', dataIndex: 'info' },
  { title: '操作', key: 'action', width: 200 }
]

const dataCols = [
  { title: '排序', dataIndex: 'sort', width: 70 },
  { title: '数据内容 (JSON)', dataIndex: 'value', ellipsis: true },
  { title: '状态', key: 'status', width: 90 },
  { title: '操作', key: 'action', width: 120 }
]

async function loadGroups() {
  loading.value = true
  try {
    const res = await getGroupList({ keywords: keywords.value || undefined, page: pagination.current, size: pagination.pageSize })
    groups.value = res?.items || []
    pagination.total = res?.total || 0
  } finally {
    loading.value = false
  }
}

function handleTableChange(pag) {
  pagination.current = pag.current
  pagination.pageSize = pag.pageSize
  loadGroups()
}

function openGroupModal(r) {
  Object.assign(groupForm, r ? { ...r } : { id: null, name: '', info: '', formId: null })
  groupModal.value = true
}

async function submitGroup() {
  if (!groupForm.name?.trim()) return message.warning('请输入数据组名称')
  saving.value = true
  try {
    await saveGroup({ ...groupForm, name: groupForm.name.trim() })
    message.success('保存成功')
    groupModal.value = false
    await loadGroups()
  } finally {
    saving.value = false
  }
}

async function removeGroup(id) {
  await deleteGroup(id)
  message.success('删除成功')
  await loadGroups()
}

async function openDataDrawer(group) {
  currentGroup.value = group
  dataDrawer.value = true
  await loadGroupData()
}

async function loadGroupData() {
  if (!currentGroup.value) return
  dataLoading.value = true
  try {
    const res = await getGroupDataList({ gid: currentGroup.value.id, page: 1, size: 100 })
    groupDataList.value = res?.items || []
  } finally {
    dataLoading.value = false
  }
}

function openDataModal(r) {
  Object.assign(
    dataForm,
    r ? { ...r } : { id: null, gid: currentGroup.value.id, value: '{}', sort: 0, status: true }
  )
  dataModal.value = true
}

async function submitGroupData() {
  if (!dataForm.value?.trim()) return message.warning('请输入数据内容')
  saving.value = true
  try {
    await saveGroupData({ ...dataForm, gid: currentGroup.value.id })
    message.success('保存成功')
    dataModal.value = false
    await loadGroupData()
  } finally {
    saving.value = false
  }
}

async function toggleDataStatus(record, checked) {
  await saveGroupData({ ...record, status: checked })
  record.status = checked
  message.success(checked ? '已启用' : '已隐藏')
}

async function removeGroupData(id) {
  await deleteGroupData(id)
  message.success('删除成功')
  await loadGroupData()
}

onMounted(loadGroups)
</script>
