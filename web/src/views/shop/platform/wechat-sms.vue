<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="loadData">
      <template #rightExtra>
        <a-button v-if="activeTab === 'template'" type="primary" @click="openWxModal('template', null)">新增消息模板</a-button>
        <a-button v-else-if="activeTab === 'reply'" type="primary" @click="openWxModal('reply', null)">新增关键字回复</a-button>
        <a-button v-else type="primary" @click="smsModal = true">发送测试短信</a-button>
      </template>
      <a-tab-pane key="template" tab="微信消息模板">
        <a-table :data-source="templates" :columns="wxCols" :loading="loading" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openWxModal('template', record)">编辑</a-button>
                <a-popconfirm title="确定删除？" @confirm="removeWx('template', record.id)">
                  <a-button type="link" danger size="small">删除</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>

      <a-tab-pane key="reply" tab="微信关键字回复">
        <a-table :data-source="replies" :columns="wxCols" :loading="loading" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openWxModal('reply', record)">编辑</a-button>
                <a-popconfirm title="确定删除？" @confirm="removeWx('reply', record.id)">
                  <a-button type="link" danger size="small">删除</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>

      <a-tab-pane key="sms" tab="短信记录">
        <a-table :data-source="smsRecords" :columns="smsCols" :loading="loading" row-key="id" :pagination="false" />
      </a-tab-pane>
    </a-tabs>

    <a-modal v-model:open="wxModal" :title="wxForm.id ? '编辑' : '新增'" :confirm-loading="saving" @ok="submitWx">
      <a-form :model="wxForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item :label="wxCategory === 'template' ? '模板 Key' : '关键字'" required>
          <a-input v-model:value="wxForm.keyName" :placeholder="wxCategory === 'template' ? '如: order_paid' : '如: 客服'" />
        </a-form-item>
        <a-form-item label="标题" required><a-input v-model:value="wxForm.title" /></a-form-item>
        <a-form-item label="内容 / JSON"><a-textarea v-model:value="wxForm.content" :rows="4" /></a-form-item>
        <a-form-item label="启用"><a-switch v-model:checked="wxForm.status" /></a-form-item>
      </a-form>
    </a-modal>

    <a-modal v-model:open="smsModal" title="发送测试短信" :confirm-loading="saving" @ok="handleSendSms">
      <a-form :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="手机号" required><a-input v-model:value="phone" placeholder="请输入接收手机号" /></a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import {
  getWechatTemplateList, saveWechatTemplate, deleteWechatTemplate,
  getWechatReplyList, saveWechatReply, deleteWechatReply,
  getSmsRecords, sendSms
} from '@/api/shop/platform'

const activeTab = ref('template')
const loading = ref(false)
const saving = ref(false)
const templates = ref([])
const replies = ref([])
const smsRecords = ref([])

const wxModal = ref(false)
const wxCategory = ref('template')
const wxForm = reactive({ id: null, keyName: '', title: '', content: '', status: true })
const smsModal = ref(false)
const phone = ref('')

const wxCols = [
  { title: 'Key / 关键字', dataIndex: 'keyName' },
  { title: '标题', dataIndex: 'title' },
  { title: '内容', dataIndex: 'content' },
  { title: '操作', key: 'action', width: 140 }
]
const smsCols = [
  { title: '手机号', dataIndex: 'phone' },
  { title: '内容', dataIndex: 'content' },
  { title: '结果', dataIndex: 'memo' }
]

async function loadData() {
  loading.value = true
  try {
    if (activeTab.value === 'template') templates.value = (await getWechatTemplateList({ page: 1, size: 50 }))?.items || []
    else if (activeTab.value === 'reply') replies.value = (await getWechatReplyList({ page: 1, size: 50 }))?.items || []
    else smsRecords.value = (await getSmsRecords({ page: 1, size: 50 }))?.items || []
  } finally {
    loading.value = false
  }
}

function openWxModal(category, record) {
  wxCategory.value = category
  Object.assign(wxForm, record ? { ...record } : { id: null, keyName: '', title: '', content: '', status: true })
  wxModal.value = true
}

async function submitWx() {
  if (!wxForm.keyName?.trim() || !wxForm.title?.trim()) return message.warning('请填写 Key 和标题')
  saving.value = true
  try {
    if (wxCategory.value === 'template') await saveWechatTemplate(wxForm)
    else await saveWechatReply(wxForm)
    message.success('保存成功')
    wxModal.value = false
    await loadData()
  } finally {
    saving.value = false
  }
}

async function removeWx(category, id) {
  if (category === 'template') await deleteWechatTemplate(id)
  else await deleteWechatReply(id)
  message.success('删除成功')
  await loadData()
}

async function handleSendSms() {
  if (!phone.value?.trim()) return message.warning('请输入手机号')
  saving.value = true
  try {
    await sendSms(phone.value.trim())
    message.success('Mock 短信已发送')
    smsModal.value = false
    phone.value = ''
    await loadData()
  } finally {
    saving.value = false
  }
}

onMounted(loadData)
</script>
