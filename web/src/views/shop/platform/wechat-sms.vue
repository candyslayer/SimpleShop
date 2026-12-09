<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="loadData">
      <template #rightExtra>
        <a-button v-if="activeTab === 'template'" type="primary" @click="openWxModal('template', null)">新增消息模板</a-button>
        <a-button v-else-if="activeTab === 'reply'" type="primary" @click="openWxModal('reply', null)">添加关键字</a-button>
        <a-space v-else-if="activeTab === 'sms'">
          <a-button @click="smsTempModal = true">添加短信模板</a-button>
          <a-button type="primary" @click="smsModal = true">发送测试短信</a-button>
        </a-space>
      </template>

      <a-tab-pane key="template" tab="微信消息模板">
        <div style="margin-bottom: 12px">
          <a-input-search v-model:value="tplKeyword" placeholder="搜索模板 Key 或标题" style="width: 260px" allow-clear @search="loadData" />
        </div>
        <a-table :data-source="templates" :columns="wxTplCols" :loading="loading" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'status'">
              <a-switch :checked="record.status" checked-children="启用" un-checked-children="禁用" @change="(val) => toggleWxStatus('template', record, val)" />
            </template>
            <template v-else-if="column.key === 'action'">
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
        <a-form layout="inline" style="margin-bottom: 14px">
          <a-form-item label="回复类型">
            <a-select v-model:value="replyTypeFilter" placeholder="全部类型" style="width: 140px" allow-clear>
              <a-select-option value="text">文本消息</a-select-option>
              <a-select-option value="image">图片消息</a-select-option>
              <a-select-option value="news">图文消息</a-select-option>
              <a-select-option value="voice">音频消息</a-select-option>
            </a-select>
          </a-form-item>
          <a-form-item label="关键字">
            <a-input-search v-model:value="replyKeyword" placeholder="请输入关键字" style="width: 220px" allow-clear @search="loadData" />
          </a-form-item>
        </a-form>
        <a-table :data-source="filteredReplies" :columns="wxReplyCols" :loading="loading" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'replyType'">
              <a-tag>{{ replyTypeLabel(parseReplyContent(record.content).type) }}</a-tag>
            </template>
            <template v-else-if="column.key === 'replyContent'">
              <span>{{ parseReplyContent(record.content).value }}</span>
            </template>
            <template v-else-if="column.key === 'status'">
              <a-switch :checked="record.status" checked-children="显示" un-checked-children="隐藏" @change="(val) => toggleWxStatus('reply', record, val)" />
            </template>
            <template v-else-if="column.key === 'action'">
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

      <a-tab-pane key="menu" tab="微信自定义菜单">
        <a-row :gutter="32">
          <a-col :xs="24" :md="10" :lg="8">
            <div class="wx-phone-box">
              <div class="wx-phone-header">公众号菜单预览</div>
              <div class="wx-phone-body" />
              <div class="wx-phone-footer">
                <div v-for="(item, idx) in menuList" :key="idx" class="wx-menu-col">
                  <div class="wx-sub-list">
                    <div
                      v-for="(sub, sIdx) in item.sub_button"
                      :key="sIdx"
                      class="wx-sub-item"
                      :class="{ active: selectedMenu === sub }"
                      @click="selectMenuItem(sub, idx, sIdx)"
                    >
                      {{ sub.name || '二级菜单' }}
                    </div>
                    <div v-if="(item.sub_button || []).length < 5" class="wx-sub-add" @click="addSubMenu(item)">
                      <PlusOutlined />
                    </div>
                  </div>
                  <div
                    class="wx-main-item"
                    :class="{ active: selectedMenu === item }"
                    @click="selectMenuItem(item, idx, null)"
                  >
                    {{ item.name || '一级菜单' }}
                  </div>
                </div>
                <div v-if="menuList.length < 3" class="wx-menu-col wx-main-add" @click="addMainMenu">
                  <PlusOutlined />
                </div>
              </div>
            </div>
          </a-col>

          <a-col :xs="24" :md="14" :lg="14">
            <div v-if="selectedMenu">
              <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 12px">
                <span style="font-size: 16px; font-weight: 500">菜单信息</span>
                <a-popconfirm title="确定删除当前菜单项吗？" @confirm="deleteSelectedMenu">
                  <a-button danger size="small">删除当前菜单</a-button>
                </a-popconfirm>
              </div>
              <a-divider style="margin: 12px 0" />
              <a-alert
                v-if="hasSubButtons"
                type="success"
                show-icon
                style="margin-bottom: 16px"
                message="已添加子菜单，仅可设置菜单名称"
              />
              <a-form :label-col="{ span: 5 }" :wrapper-col="{ span: 15 }">
                <a-form-item label="菜单名称" required>
                  <a-input v-model:value="selectedMenu.name" placeholder="请填写菜单名称" />
                </a-form-item>
                <template v-if="!hasSubButtons">
                  <a-form-item label="规则类型" required>
                    <a-select v-model:value="selectedMenu.type" placeholder="请选择规则类型">
                      <a-select-option value="click">关键字</a-select-option>
                      <a-select-option value="view">跳转网页</a-select-option>
                      <a-select-option value="miniprogram">小程序</a-select-option>
                    </a-select>
                  </a-form-item>
                  <a-form-item v-if="selectedMenu.type === 'click'" label="关键字" required>
                    <a-input v-model:value="selectedMenu.key" placeholder="请填写关键字" />
                  </a-form-item>
                  <a-form-item v-if="selectedMenu.type === 'view'" label="跳转地址" required>
                    <a-input v-model:value="selectedMenu.url" placeholder="请填写跳转URL地址" />
                  </a-form-item>
                  <template v-if="selectedMenu.type === 'miniprogram'">
                    <a-form-item label="AppId" required>
                      <a-input v-model:value="selectedMenu.appid" placeholder="请填写小程序AppId" />
                    </a-form-item>
                    <a-form-item label="备用网页" required>
                      <a-input v-model:value="selectedMenu.url" placeholder="请填写备用网页URL" />
                    </a-form-item>
                    <a-form-item label="小程序路径" required>
                      <a-input v-model:value="selectedMenu.pagepath" placeholder="如: pages/index/index" />
                    </a-form-item>
                  </template>
                </template>
              </a-form>
            </div>
            <a-empty v-else description="请在左侧手机预览中选择或添加菜单" style="margin-top: 60px" />

            <div style="margin-top: 24px">
              <a-space>
                <a-button type="primary" :loading="saving" @click="handleSaveMenu">保存并发布</a-button>
                <a-popconfirm title="确定清空全部公众号菜单吗？" @confirm="handleDeleteMenu">
                  <a-button danger>清空菜单</a-button>
                </a-popconfirm>
              </a-space>
            </div>
          </a-col>
        </a-row>
      </a-tab-pane>

      <a-tab-pane key="sms" tab="短信服务与记录">
        <a-card size="small" style="margin-bottom: 16px; background: #fafafa">
          <a-space size="large">
            <span>
              短信账号状态：
              <a-tag :color="smsInfo.isLogin ? 'green' : 'default'">{{ smsInfo.isLogin ? '已登录' : '未登录' }}</a-tag>
            </span>
            <span v-if="smsInfo.isLogin">当前账号：<strong>{{ smsInfo.account }}</strong></span>
            <span v-if="smsInfo.isLogin">剩余条数：<strong>{{ smsInfo.smsCount }}</strong></span>
            <a-button v-if="!smsInfo.isLogin" size="small" type="primary" @click="smsLoginModal = true">登录短信账号</a-button>
            <a-popconfirm v-else title="确定退出短信账号吗？" @confirm="handleSmsLogout">
              <a-button size="small" danger>退出登录</a-button>
            </a-popconfirm>
          </a-space>
        </a-card>

        <a-tabs v-model:activeKey="smsSubTab" size="small" @change="loadSmsSubData">
          <a-tab-pane key="records" tab="发送记录">
            <div style="margin-bottom: 12px">
              <a-input-search v-model:value="smsPhoneFilter" placeholder="按手机号筛选" style="width: 240px" allow-clear @search="loadSmsSubData" />
            </div>
            <a-table :data-source="smsRecords" :columns="smsCols" :loading="loading" row-key="id" :pagination="false" />
          </a-tab-pane>

          <a-tab-pane key="temps" tab="短信模板">
            <a-alert
              type="warning"
              show-icon
              style="margin-bottom: 12px"
              message="短信模板申请后需审核通过才能使用。"
            />
            <a-table :data-source="smsTemps" :columns="smsTempCols" :loading="loading" row-key="id" :pagination="false">
              <template #bodyCell="{ column, record }">
                <template v-if="column.key === 'status'">
                  <a-tag :color="record.status ? 'green' : 'default'">{{ record.status ? '可用' : '不可用' }}</a-tag>
                </template>
              </template>
            </a-table>
          </a-tab-pane>

          <a-tab-pane key="pay" tab="短信套餐购买">
            <a-row :gutter="16">
              <a-col v-for="pkg in smsPackages" :key="pkg.id" :xs="24" :sm="12" :md="6" style="margin-bottom: 16px">
                <a-card
                  hoverable
                  :class="{ 'pkg-active': selectedPkg?.id === pkg.id }"
                  @click="selectSmsPackage(pkg)"
                >
                  <div class="pkg-price">¥ {{ pkg.price }}</div>
                  <div class="pkg-title">{{ pkg.title }}</div>
                  <div class="pkg-num">短信条数：{{ pkg.num }} 条</div>
                </a-card>
              </a-col>
            </a-row>
            <div v-if="selectedPkg" style="margin-top: 12px; padding: 16px; border: 1px solid #f0f0f0; border-radius: 6px">
              <a-space size="large" align="center">
                <div>
                  <div>已选套餐：<strong>{{ selectedPkg.title }}</strong>（{{ selectedPkg.num }} 条）</div>
                  <div style="margin-top: 6px">支付金额：<strong style="color: #ff4d4f; font-size: 18px">¥ {{ selectedPkg.price }}</strong></div>
                </div>
                <a-tag color="blue">微信扫码支付（模拟码：{{ smsPayQr ? '已生成' : '生成中' }}）</a-tag>
              </a-space>
            </div>
          </a-tab-pane>
        </a-tabs>
      </a-tab-pane>
    </a-tabs>

    <a-modal v-model:open="wxModal" :title="wxForm.id ? '编辑' : '新增'" :confirm-loading="saving" @ok="submitWx">
      <a-form :model="wxForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item :label="wxCategory === 'template' ? '模板 Key' : '关键字'" required>
          <a-input v-model:value="wxForm.keyName" :placeholder="wxCategory === 'template' ? '如: order_paid' : '如: 客服 / subscribe / default'" />
        </a-form-item>
        <a-form-item label="标题" required><a-input v-model:value="wxForm.title" /></a-form-item>
        <a-form-item v-if="wxCategory === 'reply'" label="回复类型" required>
          <a-select v-model:value="wxForm.replyType">
            <a-select-option value="text">文本消息</a-select-option>
            <a-select-option value="image">图片消息</a-select-option>
            <a-select-option value="news">图文消息</a-select-option>
            <a-select-option value="voice">音频消息</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item :label="wxCategory === 'reply' ? '回复内容' : '内容 / JSON'">
          <a-textarea v-model:value="wxForm.content" :rows="4" />
        </a-form-item>
        <a-form-item label="启用"><a-switch v-model:checked="wxForm.status" /></a-form-item>
      </a-form>
    </a-modal>

    <a-modal v-model:open="smsModal" title="发送测试短信" :confirm-loading="saving" @ok="handleSendSms">
      <a-form :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="手机号" required><a-input v-model:value="phone" placeholder="请输入接收手机号" /></a-form-item>
      </a-form>
    </a-modal>

    <a-modal v-model:open="smsLoginModal" title="登录短信平台账号" :confirm-loading="saving" @ok="handleSmsLogin">
      <a-form :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="短信账号" required><a-input v-model:value="smsAccountInput" placeholder="请输入一号通/短信账号" /></a-form-item>
      </a-form>
    </a-modal>

    <a-modal v-model:open="smsTempModal" title="添加短信模板" :confirm-loading="saving" @ok="handleApplySmsTemp">
      <a-form :model="smsTempForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="模板标识" required><a-input v-model:value="smsTempForm.keyName" placeholder="如: verify_code" /></a-form-item>
        <a-form-item label="模板名称" required><a-input v-model:value="smsTempForm.title" placeholder="如: 登录验证码" /></a-form-item>
        <a-form-item label="模板内容" required><a-textarea v-model:value="smsTempForm.content" :rows="3" placeholder="您的验证码为 ${code}" /></a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { PlusOutlined } from '@ant-design/icons-vue'
import {
  getWechatTemplateList, saveWechatTemplate, updateWechatTemplateStatus, deleteWechatTemplate,
  getWechatReplyList, saveWechatReply, updateWechatReplyStatus, deleteWechatReply,
  getWechatMenu, saveWechatMenu, deleteWechatMenu,
  getSmsRecords, sendSms, getSmsInfo, smsLogin, smsLogout, getSmsTempList, applySmsTemp,
  getSmsPayList, getSmsPayQrCode
} from '@/api/shop/platform'

const activeTab = ref('template')
const smsSubTab = ref('records')
const loading = ref(false)
const saving = ref(false)
const tplKeyword = ref('')
const replyKeyword = ref('')
const replyTypeFilter = ref(undefined)
const smsPhoneFilter = ref('')

const templates = ref([])
const replies = ref([])
const menuList = ref([])
const selectedMenu = ref(null)
const selectedMainIdx = ref(null)
const selectedSubIdx = ref(null)

const smsRecords = ref([])
const smsTemps = ref([])
const smsPackages = ref([])
const selectedPkg = ref(null)
const smsPayQr = ref('')
const smsInfo = reactive({ isLogin: false, account: '', smsCount: 0 })

const wxModal = ref(false)
const wxCategory = ref('template')
const wxForm = reactive({ id: null, keyName: '', title: '', replyType: 'text', content: '', status: true })
const smsModal = ref(false)
const phone = ref('')
const smsLoginModal = ref(false)
const smsAccountInput = ref('')
const smsTempModal = ref(false)
const smsTempForm = reactive({ keyName: '', title: '', content: '', status: true })

const wxTplCols = [
  { title: '模板 Key', dataIndex: 'keyName', width: 180 },
  { title: '标题', dataIndex: 'title', width: 200 },
  { title: '内容', dataIndex: 'content', ellipsis: true },
  { title: '状态', key: 'status', width: 100 },
  { title: '操作', key: 'action', width: 130 }
]

const wxReplyCols = [
  { title: '关键字', dataIndex: 'keyName', width: 160 },
  { title: '标题', dataIndex: 'title', width: 160 },
  { title: '回复类型', key: 'replyType', width: 110 },
  { title: '回复内容', key: 'replyContent', ellipsis: true },
  { title: '是否显示', key: 'status', width: 100 },
  { title: '操作', key: 'action', width: 130 }
]

const smsCols = [
  { title: '手机号', dataIndex: 'phone', width: 150 },
  { title: '内容', dataIndex: 'content' },
  { title: '模板ID', dataIndex: 'templateId', width: 140 },
  { title: '结果', dataIndex: 'memo', width: 140 }
]

const smsTempCols = [
  { title: '模板标识', dataIndex: 'keyName', width: 180 },
  { title: '模板名称', dataIndex: 'title', width: 180 },
  { title: '模板内容', dataIndex: 'content' },
  { title: '状态', key: 'status', width: 100 }
]

const hasSubButtons = computed(() => {
  return selectedSubIdx.value === null && selectedMenu.value?.sub_button?.length > 0
})

const filteredReplies = computed(() => {
  if (!replyTypeFilter.value) return replies.value
  return replies.value.filter((r) => parseReplyContent(r.content).type === replyTypeFilter.value)
})

function parseReplyContent(raw) {
  if (!raw) return { type: 'text', value: '' }
  try {
    const obj = JSON.parse(raw)
    if (obj && typeof obj === 'object' && 'type' in obj) {
      return { type: obj.type || 'text', value: obj.value ?? '' }
    }
  } catch {
    // Plain text fallback
  }
  return { type: 'text', value: raw }
}

function replyTypeLabel(type) {
  return { text: '文本消息', image: '图片消息', news: '图文消息', voice: '音频消息' }[type] || '文本消息'
}

async function loadData() {
  loading.value = true
  try {
    if (activeTab.value === 'template') {
      templates.value = (await getWechatTemplateList({ keywords: tplKeyword.value || undefined, page: 1, size: 50 }))?.items || []
    } else if (activeTab.value === 'reply') {
      replies.value = (await getWechatReplyList({ keywords: replyKeyword.value || undefined, page: 1, size: 50 }))?.items || []
    } else if (activeTab.value === 'menu') {
      const raw = await getWechatMenu()
      let parsed = { button: [] }
      try {
        parsed = typeof raw === 'string' ? JSON.parse(raw) : raw || { button: [] }
      } catch {
        parsed = { button: [] }
      }
      menuList.value = Array.isArray(parsed.button) ? parsed.button : []
      if (menuList.value.length > 0) {
        selectMenuItem(menuList.value[0], 0, null)
      } else {
        selectedMenu.value = null
      }
    } else {
      const info = await getSmsInfo()
      if (info) Object.assign(smsInfo, info)
      await loadSmsSubData()
    }
  } finally {
    loading.value = false
  }
}

async function loadSmsSubData() {
  if (smsSubTab.value === 'records') {
    smsRecords.value = (await getSmsRecords({ phone: smsPhoneFilter.value || undefined, page: 1, size: 50 }))?.items || []
  } else if (smsSubTab.value === 'temps') {
    smsTemps.value = (await getSmsTempList({ page: 1, size: 50 }))?.items || []
  } else {
    smsPackages.value = (await getSmsPayList()) || []
    if (smsPackages.value.length > 0 && !selectedPkg.value) {
      await selectSmsPackage(smsPackages.value[0])
    }
  }
}

async function selectSmsPackage(pkg) {
  selectedPkg.value = pkg
  smsPayQr.value = (await getSmsPayQrCode()) || ''
}

function selectMenuItem(item, mainIdx, subIdx) {
  if (!item.type) item.type = 'click'
  selectedMenu.value = item
  selectedMainIdx.value = mainIdx
  selectedSubIdx.value = subIdx
}

function addMainMenu() {
  if (menuList.value.length >= 3) return
  const item = { name: '菜单名称', type: 'click', key: '', url: '', appid: '', pagepath: '', sub_button: [] }
  menuList.value.push(item)
  selectMenuItem(item, menuList.value.length - 1, null)
}

function addSubMenu(parent) {
  if (!parent.sub_button) parent.sub_button = []
  if (parent.sub_button.length >= 5) return
  const sub = { name: '子菜单', type: 'click', key: '', url: '', appid: '', pagepath: '' }
  parent.sub_button.push(sub)
  const mainIdx = menuList.value.indexOf(parent)
  selectMenuItem(sub, mainIdx, parent.sub_button.length - 1)
}

function deleteSelectedMenu() {
  if (selectedMainIdx.value === null) return
  if (selectedSubIdx.value !== null) {
    menuList.value[selectedMainIdx.value].sub_button.splice(selectedSubIdx.value, 1)
  } else {
    menuList.value.splice(selectedMainIdx.value, 1)
  }
  selectedMenu.value = menuList.value[0] || null
  selectedMainIdx.value = selectedMenu.value ? 0 : null
  selectedSubIdx.value = null
}

async function handleSaveMenu() {
  saving.value = true
  try {
    await saveWechatMenu(JSON.stringify({ button: menuList.value }))
    message.success('微信菜单已保存并发布')
  } finally {
    saving.value = false
  }
}

async function handleDeleteMenu() {
  await deleteWechatMenu()
  menuList.value = []
  selectedMenu.value = null
  selectedMainIdx.value = null
  selectedSubIdx.value = null
  message.success('微信菜单已清空')
}

function openWxModal(category, record) {
  wxCategory.value = category
  if (record) {
    const parsed = category === 'reply' ? parseReplyContent(record.content) : { type: 'text', value: record.content }
    Object.assign(wxForm, {
      id: record.id,
      keyName: record.keyName,
      title: record.title,
      replyType: parsed.type,
      content: parsed.value,
      status: record.status
    })
  } else {
    Object.assign(wxForm, { id: null, keyName: '', title: '', replyType: 'text', content: '', status: true })
  }
  wxModal.value = true
}

async function submitWx() {
  if (!wxForm.keyName?.trim() || !wxForm.title?.trim()) return message.warning('请填写 Key 和标题')
  saving.value = true
  try {
    if (wxCategory.value === 'template') {
      await saveWechatTemplate(wxForm)
    } else {
      await saveWechatReply({
        ...wxForm,
        content: JSON.stringify({ type: wxForm.replyType, value: wxForm.content || '' })
      })
    }
    message.success('保存成功')
    wxModal.value = false
    await loadData()
  } finally {
    saving.value = false
  }
}

async function toggleWxStatus(category, record, val) {
  if (category === 'template') await updateWechatTemplateStatus(record.id, val)
  else await updateWechatReplyStatus(record.id, val)
  record.status = val
  message.success(val ? '已启用' : '已禁用')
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
    message.success('测试短信已发送')
    smsModal.value = false
    phone.value = ''
    await loadSmsSubData()
  } finally {
    saving.value = false
  }
}

async function handleSmsLogin() {
  if (!smsAccountInput.value?.trim()) return message.warning('请输入账号')
  saving.value = true
  try {
    await smsLogin(smsAccountInput.value.trim())
    message.success('登录成功')
    smsLoginModal.value = false
    smsAccountInput.value = ''
    await loadData()
  } finally {
    saving.value = false
  }
}

async function handleSmsLogout() {
  await smsLogout()
  message.success('已退出短信账号')
  await loadData()
}

async function handleApplySmsTemp() {
  if (!smsTempForm.keyName?.trim() || !smsTempForm.title?.trim() || !smsTempForm.content?.trim()) {
    return message.warning('请填写完整的模板信息')
  }
  saving.value = true
  try {
    await applySmsTemp(smsTempForm)
    message.success('模板申请已提交')
    smsTempModal.value = false
    Object.assign(smsTempForm, { keyName: '', title: '', content: '', status: true })
    smsSubTab.value = 'temps'
    await loadSmsSubData()
  } finally {
    saving.value = false
  }
}

onMounted(loadData)
</script>

<style scoped>
.wx-phone-box {
  width: 300px;
  border: 1px solid #d9d9d9;
  border-radius: 12px;
  overflow: hidden;
  background: #f5f5f5;
}
.wx-phone-header {
  height: 44px;
  line-height: 44px;
  text-align: center;
  background: #222;
  color: #fff;
  font-size: 14px;
}
.wx-phone-body {
  height: 320px;
  background: #f4f5f9;
}
.wx-phone-footer {
  display: flex;
  height: 46px;
  border-top: 1px solid #e8e8e8;
  background: #fff;
}
.wx-menu-col {
  flex: 1;
  position: relative;
  border-right: 1px solid #e8e8e8;
}
.wx-menu-col:last-child {
  border-right: none;
}
.wx-main-item,
.wx-main-add {
  height: 46px;
  line-height: 46px;
  text-align: center;
  cursor: pointer;
  font-size: 13px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  padding: 0 4px;
}
.wx-main-item.active,
.wx-sub-item.active {
  color: #1677ff;
  border: 1px solid #1677ff;
  background: #e6f4ff;
}
.wx-sub-list {
  position: absolute;
  bottom: 52px;
  left: 4px;
  right: 4px;
  background: #fff;
  border: 1px solid #e8e8e8;
  border-radius: 4px;
}
.wx-sub-item,
.wx-sub-add {
  height: 36px;
  line-height: 36px;
  text-align: center;
  border-bottom: 1px solid #f0f0f0;
  cursor: pointer;
  font-size: 12px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  padding: 0 4px;
}
.wx-sub-add {
  border-bottom: none;
  color: #8c8c8c;
}
.pkg-active {
  border-color: #1677ff;
  background: #e6f4ff;
}
.pkg-price {
  font-size: 20px;
  font-weight: 600;
  color: #ff4d4f;
}
.pkg-title {
  margin-top: 6px;
  font-weight: 500;
}
.pkg-num {
  margin-top: 4px;
  font-size: 12px;
  color: #8c8c8c;
}
</style>
