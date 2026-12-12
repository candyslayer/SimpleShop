<template>
  <a-card :bordered="false" title="商城会员管理">
    <a-form layout="inline" style="margin-bottom: 16px; row-gap: 10px;">
      <a-form-item label="关键词">
        <a-input v-model:value="query.keywords" placeholder="昵称 / 手机号 / 账号" allow-clear style="width: 200px" @pressEnter="handleSearch" />
      </a-form-item>
      <a-form-item label="等级">
        <a-select v-model:value="query.level" allow-clear placeholder="全部等级" style="width: 140px" @change="handleSearch">
          <a-select-option v-for="l in levelList" :key="l.id" :value="l.grade">{{ l.name }}</a-select-option>
        </a-select>
      </a-form-item>
      <a-form-item label="分组">
        <a-select v-model:value="query.groupId" allow-clear placeholder="全部分组" style="width: 140px" @change="handleSearch">
          <a-select-option v-for="g in groupList" :key="g.id" :value="String(g.id)">{{ g.groupName }}</a-select-option>
        </a-select>
      </a-form-item>
      <a-form-item label="标签">
        <a-select v-model:value="query.labelId" allow-clear placeholder="全部标签" style="width: 140px" @change="handleSearch">
          <a-select-option v-for="t in tagList" :key="t.id" :value="String(t.id)">{{ t.name }}</a-select-option>
        </a-select>
      </a-form-item>
      <a-form-item label="身份">
        <a-select v-model:value="query.isPromoter" allow-clear placeholder="全部" style="width: 120px" @change="handleSearch">
          <a-select-option :value="true">推广员</a-select-option>
          <a-select-option :value="false">普通用户</a-select-option>
        </a-select>
      </a-form-item>
      <a-form-item label="状态">
        <a-select v-model:value="query.status" allow-clear placeholder="全部" style="width: 110px" @change="handleSearch">
          <a-select-option :value="1">正常</a-select-option>
          <a-select-option :value="0">禁用</a-select-option>
        </a-select>
      </a-form-item>
      <a-form-item>
        <a-space>
          <a-button type="primary" @click="handleSearch">查询</a-button>
          <a-button @click="handleReset">重置</a-button>
        </a-space>
      </a-form-item>
    </a-form>

    <div style="margin-bottom: 12px;">
      <a-space>
        <a-button type="primary" ghost :disabled="!selectedRowKeys.length" @click="openSendCoupon">发送优惠券</a-button>
        <a-button :disabled="!selectedRowKeys.length" @click="openBatchGroup">批量设置分组</a-button>
        <a-button :disabled="!selectedRowKeys.length" @click="openBatchTag">批量设置标签</a-button>
      </a-space>
    </div>

    <a-table
      :columns="columns"
      :data-source="list"
      :loading="loading"
      :pagination="pagination"
      :row-selection="{ selectedRowKeys, onChange: keys => (selectedRowKeys = keys), preserveSelectedRowKeys: true }"
      row-key="id"
      @change="handleTableChange"
    >
      <template #expandedRowRender="{ record }">
        <a-descriptions size="small" :column="3">
          <a-descriptions-item label="身份">{{ record.isPromoter ? '推广员' : '普通用户' }}</a-descriptions-item>
          <a-descriptions-item label="真实姓名">{{ record.realName || '-' }}</a-descriptions-item>
          <a-descriptions-item label="注册时间">{{ formatTime(record.createdAt) }}</a-descriptions-item>
          <a-descriptions-item label="备注" :span="3">{{ record.mark || '-' }}</a-descriptions-item>
        </a-descriptions>
      </template>
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'user'">
          <div style="display: flex; align-items: center; gap: 8px;">
            <a-avatar :src="record.avatar" :size="32">{{ (record.nickname || record.account || '?').slice(0, 1) }}</a-avatar>
            <div>
              <div>{{ record.nickname || record.account }}</div>
              <div style="font-size: 12px; color: rgba(0,0,0,0.45);">{{ record.phone || '-' }}</div>
            </div>
          </div>
        </template>
        <template v-else-if="column.key === 'nowMoney'">¥{{ Number(record.nowMoney || 0).toFixed(2) }}</template>
        <template v-else-if="column.key === 'status'">
          <a-tag :color="record.status === 1 ? 'green' : 'red'">{{ record.status === 1 ? '正常' : '禁用' }}</a-tag>
        </template>
        <template v-else-if="column.key === 'action'">
          <a-space>
            <a-button type="link" size="small" @click="openDetail(record)">详情</a-button>
            <a-button type="link" size="small" @click="openEdit(record)">编辑</a-button>
            <a-dropdown>
              <a-button type="link" size="small">更多 <DownOutlined /></a-button>
              <template #overlay>
                <a-menu>
                  <a-menu-item @click="openFunds(record)">积分/余额</a-menu-item>
                  <a-menu-item @click="openSetGroup(record)">设置分组</a-menu-item>
                  <a-menu-item @click="openSetTag(record)">设置标签</a-menu-item>
                  <a-menu-item @click="openSetLevel(record)">设置等级</a-menu-item>
                  <a-menu-item @click="toggleStatus(record)">{{ record.status === 1 ? '禁用账号' : '启用账号' }}</a-menu-item>
                </a-menu>
              </template>
            </a-dropdown>
          </a-space>
        </template>
      </template>
    </a-table>

    <!-- 调整积分/余额 -->
    <a-modal v-model:open="fundsOpen" title="调整会员积分 / 余额" @ok="submitFunds">
      <a-form :model="fundsForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="积分操作">
          <a-radio-group v-model:value="fundsForm.integralType">
            <a-radio :value="1">增加</a-radio><a-radio :value="2">减少</a-radio>
          </a-radio-group>
        </a-form-item>
        <a-form-item label="积分数值"><a-input-number v-model:value="fundsForm.integralValue" :min="0" style="width: 100%" /></a-form-item>
        <a-form-item label="余额操作">
          <a-radio-group v-model:value="fundsForm.moneyType">
            <a-radio :value="1">增加</a-radio><a-radio :value="2">减少</a-radio>
          </a-radio-group>
        </a-form-item>
        <a-form-item label="余额数值"><a-input-number v-model:value="fundsForm.moneyValue" :min="0" :precision="2" style="width: 100%" /></a-form-item>
      </a-form>
    </a-modal>

    <!-- 编辑会员 -->
    <a-modal v-model:open="editOpen" title="编辑会员信息" @ok="submitEdit">
      <a-form :model="editForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="昵称"><a-input v-model:value="editForm.nickname" /></a-form-item>
        <a-form-item label="真实姓名"><a-input v-model:value="editForm.realName" /></a-form-item>
        <a-form-item label="手机号"><a-input v-model:value="editForm.phone" /></a-form-item>
        <a-form-item label="推广员"><a-switch v-model:checked="editForm.isPromoter" /></a-form-item>
        <a-form-item label="状态">
          <a-radio-group v-model:value="editForm.status">
            <a-radio :value="1">正常</a-radio><a-radio :value="0">禁用</a-radio>
          </a-radio-group>
        </a-form-item>
        <a-form-item label="备注"><a-textarea v-model:value="editForm.mark" :rows="3" /></a-form-item>
      </a-form>
    </a-modal>

    <!-- 设置分组/标签/等级 -->
    <a-modal v-model:open="metaOpen" :title="metaTitle" @ok="submitMeta">
      <a-form :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item v-if="metaMode === 'group'" label="选择分组" required>
          <a-select v-model:value="metaValue" placeholder="请选择分组">
            <a-select-option v-for="g in groupList" :key="g.id" :value="String(g.id)">{{ g.groupName }}</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item v-else-if="metaMode === 'tag'" label="选择标签" required>
          <a-select v-model:value="metaValue" placeholder="请选择标签">
            <a-select-option v-for="t in tagList" :key="t.id" :value="String(t.id)">{{ t.name }}</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item v-else label="选择等级" required>
          <a-select v-model:value="metaValue" placeholder="请选择等级">
            <a-select-option v-for="l in levelList" :key="l.id" :value="l.grade">{{ l.name }}</a-select-option>
          </a-select>
        </a-form-item>
      </a-form>
    </a-modal>

    <!-- 发送优惠券 -->
    <a-modal v-model:open="couponOpen" title="发送优惠券" @ok="submitSendCoupon">
      <a-form :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="已选会员">{{ selectedRowKeys.length }} 人</a-form-item>
        <a-form-item label="选择优惠券" required>
          <a-select v-model:value="selectedCouponId" placeholder="请选择优惠券">
            <a-select-option v-for="c in couponList" :key="c.id" :value="c.id">{{ c.name }} (¥{{ c.money }})</a-select-option>
          </a-select>
        </a-form-item>
      </a-form>
    </a-modal>

    <!-- 会员详情抽屉 -->
    <a-drawer v-model:open="detailOpen" title="会员详情" width="640">
      <template v-if="detailInfo">
        <a-descriptions :column="2" bordered size="small">
          <a-descriptions-item label="账号">{{ detailInfo.account }}</a-descriptions-item>
          <a-descriptions-item label="昵称">{{ detailInfo.nickname }}</a-descriptions-item>
          <a-descriptions-item label="手机号">{{ detailInfo.phone || '-' }}</a-descriptions-item>
          <a-descriptions-item label="余额">¥{{ Number(detailInfo.nowMoney || 0).toFixed(2) }}</a-descriptions-item>
          <a-descriptions-item label="积分">{{ detailInfo.integral || 0 }}</a-descriptions-item>
          <a-descriptions-item label="等级">{{ detailInfo.level || 0 }}</a-descriptions-item>
        </a-descriptions>

        <a-tabs v-model:activeKey="billType" style="margin-top: 16px;" @change="loadBills">
          <a-tab-pane :key="0" tab="消费记录" />
          <a-tab-pane :key="1" tab="积分明细" />
          <a-tab-pane :key="2" tab="余额变动" />
        </a-tabs>
        <a-table :columns="billCols" :data-source="billList" :loading="billLoading" :pagination="false" size="small" row-key="id" />
      </template>
    </a-drawer>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { DownOutlined } from '@ant-design/icons-vue'
import {
  getMemberList, getMemberInfo, updateMember, operateMemberFunds,
  setMemberGroup, setMemberTag, setMemberLevel, getMemberBills,
  getUserGroupList, getUserTagList, getSystemLevelList
} from '@/api/shop/member'
import { getCouponList, sendCouponToUser } from '@/api/shop/marketing'

const list = ref([])
const groupList = ref([])
const tagList = ref([])
const levelList = ref([])
const couponList = ref([])
const loading = ref(false)
const selectedRowKeys = ref([])

const fundsOpen = ref(false)
const editOpen = ref(false)
const metaOpen = ref(false)
const metaMode = ref('group')
const metaTitle = ref('')
const metaValue = ref(undefined)
const metaTargetIds = ref([])

const couponOpen = ref(false)
const selectedCouponId = ref(undefined)

const detailOpen = ref(false)
const detailInfo = ref(null)
const billType = ref(0)
const billList = ref([])
const billLoading = ref(false)

const query = reactive({ keywords: '', level: undefined, groupId: undefined, labelId: undefined, isPromoter: undefined, status: undefined })
const pagination = reactive({ current: 1, pageSize: 20, total: 0 })
const fundsForm = reactive({ uid: null, integralType: 1, integralValue: 0, moneyType: 1, moneyValue: 0 })
const editForm = reactive({ id: null, nickname: '', realName: '', phone: '', isPromoter: false, status: 1, mark: '' })

const columns = [
  { title: '会员', key: 'user', width: 200 },
  { title: '账号', dataIndex: 'account', key: 'account' },
  { title: '余额', key: 'nowMoney', width: 100 },
  { title: '积分', dataIndex: 'integral', key: 'integral', width: 85 },
  { title: '等级', dataIndex: 'level', key: 'level', width: 75 },
  { title: '状态', key: 'status', width: 80 },
  { title: '操作', key: 'action', width: 170 }
]

const billCols = [
  { title: '标题', dataIndex: 'title', key: 'title' },
  { title: '数值', dataIndex: 'number', key: 'number', width: 100 },
  { title: '备注', dataIndex: 'mark', key: 'mark' }
]

const formatTime = (t) => (t ? String(t).slice(0, 19).replace('T', ' ') : '-')

async function loadData() {
  loading.value = true
  try {
    const res = await getMemberList({
      keywords: query.keywords || undefined,
      level: query.level,
      groupId: query.groupId,
      labelId: query.labelId,
      isPromoter: query.isPromoter,
      status: query.status,
      page: pagination.current,
      size: pagination.pageSize
    })
    list.value = res?.items || []
    pagination.total = res?.total || 0
  } finally {
    loading.value = false
  }
}

const handleSearch = () => { pagination.current = 1; loadData() }
const handleReset = () => {
  Object.assign(query, { keywords: '', level: undefined, groupId: undefined, labelId: undefined, isPromoter: undefined, status: undefined })
  handleSearch()
}
const handleTableChange = (p) => { pagination.current = p.current; loadData() }

function openFunds(r) {
  Object.assign(fundsForm, { uid: r.id, integralType: 1, integralValue: 0, moneyType: 1, moneyValue: 0 })
  fundsOpen.value = true
}

async function submitFunds() {
  await operateMemberFunds(fundsForm)
  message.success('资金调整成功')
  fundsOpen.value = false
  loadData()
}

function openEdit(r) {
  Object.assign(editForm, {
    id: r.id,
    nickname: r.nickname || '',
    realName: r.realName || '',
    phone: r.phone || '',
    isPromoter: Boolean(r.isPromoter),
    status: r.status ?? 1,
    mark: r.mark || ''
  })
  editOpen.value = true
}

async function submitEdit() {
  await updateMember(editForm.id, {
    nickname: editForm.nickname,
    realName: editForm.realName,
    phone: editForm.phone,
    isPromoter: editForm.isPromoter,
    status: editForm.status,
    mark: editForm.mark
  })
  message.success('更新成功')
  editOpen.value = false
  loadData()
}

function openSetGroup(r) { metaMode.value = 'group'; metaTitle.value = '设置会员分组'; metaTargetIds.value = [r.id]; metaValue.value = r.groupId || undefined; metaOpen.value = true }
function openBatchGroup() { metaMode.value = 'group'; metaTitle.value = '批量设置分组'; metaTargetIds.value = [...selectedRowKeys.value]; metaValue.value = undefined; metaOpen.value = true }
function openSetTag(r) { metaMode.value = 'tag'; metaTitle.value = '设置会员标签'; metaTargetIds.value = [r.id]; metaValue.value = r.tagId || undefined; metaOpen.value = true }
function openBatchTag() { metaMode.value = 'tag'; metaTitle.value = '批量设置标签'; metaTargetIds.value = [...selectedRowKeys.value]; metaValue.value = undefined; metaOpen.value = true }
function openSetLevel(r) { metaMode.value = 'level'; metaTitle.value = '设置会员等级'; metaTargetIds.value = [r.id]; metaValue.value = r.level || undefined; metaOpen.value = true }

async function submitMeta() {
  if (metaValue.value === undefined || metaValue.value === null) return message.warning('请选择目标项')
  for (const id of metaTargetIds.value) {
    if (metaMode.value === 'group') await setMemberGroup(id, metaValue.value)
    else if (metaMode.value === 'tag') await setMemberTag(id, metaValue.value)
    else await setMemberLevel(id, metaValue.value)
  }
  message.success('设置成功')
  metaOpen.value = false
  loadData()
}

async function openSendCoupon() {
  if (!couponList.value.length) {
    const res = await getCouponList({ status: true, page: 1, size: 100 }).catch(() => ({ items: [] }))
    couponList.value = res?.items || []
  }
  selectedCouponId.value = undefined
  couponOpen.value = true
}

async function submitSendCoupon() {
  if (!selectedCouponId.value) return message.warning('请选择优惠券')
  await Promise.all(selectedRowKeys.value.map(uid => sendCouponToUser(selectedCouponId.value, uid)))
  message.success('优惠券发放成功')
  couponOpen.value = false
}

async function openDetail(r) {
  detailInfo.value = await getMemberInfo(r.id)
  billType.value = 0
  detailOpen.value = true
  await loadBills()
}

async function loadBills() {
  if (!detailInfo.value?.id) return
  billLoading.value = true
  try {
    const res = await getMemberBills({ userId: detailInfo.value.id, type: billType.value, page: 1, size: 20 })
    billList.value = res?.items || []
  } finally {
    billLoading.value = false
  }
}

async function toggleStatus(r) {
  await updateMember(r.id, { status: r.status === 1 ? 0 : 1 })
  message.success('状态已更新')
  loadData()
}

onMounted(async () => {
  const [g, t, l] = await Promise.all([
    getUserGroupList({ page: 1, size: 100 }).catch(() => ({ items: [] })),
    getUserTagList({ page: 1, size: 100 }).catch(() => ({ items: [] })),
    getSystemLevelList({ page: 1, size: 100 }).catch(() => ({ items: [] }))
  ])
  groupList.value = g?.items || []
  tagList.value = t?.items || []
  levelList.value = l?.items || []
  await loadData()
})
</script>
