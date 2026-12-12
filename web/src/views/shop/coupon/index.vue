<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="handleTabChange">
      <template #rightExtra>
        <a-button v-if="activeTab === 'coupon'" type="primary" @click="openCouponModal(null)">新增优惠券</a-button>
      </template>

      <a-tab-pane key="coupon" tab="优惠券列表">
        <a-form layout="inline" style="margin-bottom: 16px; row-gap: 10px;">
          <a-form-item label="状态">
            <a-select v-model:value="couponQuery.status" allow-clear placeholder="全部" style="width: 120px" @change="searchCoupons">
              <a-select-option :value="true">开启</a-select-option>
              <a-select-option :value="false">未开启</a-select-option>
            </a-select>
          </a-form-item>
          <a-form-item label="使用类型">
            <a-select v-model:value="couponQuery.useType" allow-clear placeholder="全部" style="width: 120px" @change="searchCoupons">
              <a-select-option :value="1">通用</a-select-option>
              <a-select-option :value="2">指定商品</a-select-option>
              <a-select-option :value="3">指定品类</a-select-option>
            </a-select>
          </a-form-item>
          <a-form-item label="优惠券名称">
            <a-input v-model:value="couponQuery.name" placeholder="请输入名称" allow-clear style="width: 200px" @pressEnter="searchCoupons" />
          </a-form-item>
          <a-form-item>
            <a-space>
              <a-button type="primary" @click="searchCoupons">搜索</a-button>
              <a-button @click="resetCoupons">重置</a-button>
            </a-space>
          </a-form-item>
        </a-form>

        <a-table :data-source="coupons" :columns="couponCols" :loading="loading" :pagination="couponPag" row-key="id" @change="onCouponPage">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'useType'">
              <a-tag color="blue">{{ useTypeMap[record.useType] || '通用' }}</a-tag>
            </template>
            <template v-else-if="column.key === 'type'">
              <span>{{ typeMap[record.type] || '手动领取' }}</span>
            </template>
            <template v-else-if="column.key === 'money'">¥{{ Number(record.money || 0).toFixed(2) }}</template>
            <template v-else-if="column.key === 'minPrice'">¥{{ Number(record.minPrice || 0).toFixed(2) }}</template>
            <template v-else-if="column.key === 'total'">
              <span v-if="!record.isLimited">不限量</span>
              <span v-else>{{ record.lastTotal }} / {{ record.total }}</span>
            </template>
            <template v-else-if="column.key === 'valid'">
              <span v-if="record.day">{{ record.day }} 天</span>
              <span v-else>-</span>
            </template>
            <template v-else-if="column.key === 'status'">
              <a-switch :checked="record.status" checked-children="开启" un-checked-children="关闭" @change="val => toggleStatus(record.id, val)" />
            </template>
            <template v-else-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openCouponRecords(record)">领取记录</a-button>
                <a-button type="link" size="small" @click="openCouponModal(record)">复制</a-button>
                <a-button type="link" size="small" @click="openSendModal(record)">发放</a-button>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>

      <a-tab-pane key="record" tab="领取记录">
        <a-form layout="inline" style="margin-bottom: 16px;">
          <a-form-item label="状态">
            <a-select v-model:value="recordQuery.status" allow-clear placeholder="全部" style="width: 120px" @change="searchRecords">
              <a-select-option :value="0">未使用</a-select-option>
              <a-select-option :value="1">已使用</a-select-option>
              <a-select-option :value="2">已失效</a-select-option>
            </a-select>
          </a-form-item>
          <a-form-item label="优惠券名称">
            <a-input v-model:value="recordQuery.name" placeholder="请输入名称" allow-clear style="width: 200px" @pressEnter="searchRecords" />
          </a-form-item>
          <a-form-item>
            <a-space>
              <a-button type="primary" @click="searchRecords">搜索</a-button>
              <a-button @click="resetRecords">重置</a-button>
            </a-space>
          </a-form-item>
        </a-form>

        <a-table :data-source="records" :columns="recordCols" :loading="loading" :pagination="recordPag" row-key="id" @change="onRecordPage" />
      </a-tab-pane>
    </a-tabs>

    <!-- 新增/复制优惠券 -->
    <a-modal v-model:open="modalOpen" :title="isCopy ? '复制优惠券' : '新增优惠券'" width="600px" @ok="submitCoupon">
      <a-form :model="form" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="优惠券名称" required><a-input v-model:value="form.name" /></a-form-item>
        <a-form-item label="使用类型">
          <a-radio-group v-model:value="form.useType">
            <a-radio :value="1">通用券</a-radio>
            <a-radio :value="2">商品券</a-radio>
            <a-radio :value="3">品类券</a-radio>
          </a-radio-group>
        </a-form-item>
        <a-form-item label="领取方式">
          <a-radio-group v-model:value="form.type">
            <a-radio :value="1">手动领取</a-radio>
            <a-radio :value="2">新人券</a-radio>
            <a-radio :value="3">赠送券</a-radio>
          </a-radio-group>
        </a-form-item>
        <a-form-item label="面值(元)"><a-input-number v-model:value="form.money" :min="1" :precision="2" style="width: 100%" /></a-form-item>
        <a-form-item label="最低消费(元)"><a-input-number v-model:value="form.minPrice" :min="0" :precision="2" style="width: 100%" /></a-form-item>
        <a-form-item label="是否限量"><a-switch v-model:checked="form.isLimited" /></a-form-item>
        <a-form-item v-if="form.isLimited" label="发放总量"><a-input-number v-model:value="form.total" :min="1" style="width: 100%" /></a-form-item>
        <a-form-item label="有效天数"><a-input-number v-model:value="form.day" :min="1" style="width: 100%" /></a-form-item>
        <a-form-item label="排序"><a-input-number v-model:value="form.sort" :min="0" style="width: 100%" /></a-form-item>
        <a-form-item label="立即开启"><a-switch v-model:checked="form.status" /></a-form-item>
      </a-form>
    </a-modal>

    <!-- 发放给会员 -->
    <a-modal v-model:open="sendOpen" title="发放优惠券给会员" @ok="submitSend">
      <a-form :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="优惠券">{{ sendCouponName }}</a-form-item>
        <a-form-item label="选择会员" required>
          <a-select
            v-model:value="sendUid"
            show-search
            option-filter-prop="label"
            placeholder="请选择会员"
            :options="memberOptions"
          />
        </a-form-item>
      </a-form>
    </a-modal>

    <!-- 单券领取记录弹窗 -->
    <a-modal v-model:open="issueOpen" :title="`领取记录 - ${issueCouponName}`" width="680px" :footer="null">
      <a-table :data-source="issueList" :columns="recordCols" :loading="issueLoading" :pagination="false" size="small" row-key="id" />
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getCouponList, saveCoupon, updateCouponStatus, getCouponUserList, sendCouponToUser } from '@/api/shop/marketing'
import { getMemberList } from '@/api/shop/member'

const activeTab = ref('coupon')
const loading = ref(false)
const coupons = ref([])
const records = ref([])
const modalOpen = ref(false)
const isCopy = ref(false)

const sendOpen = ref(false)
const sendCouponId = ref(null)
const sendCouponName = ref('')
const sendUid = ref(undefined)
const memberOptions = ref([])

const issueOpen = ref(false)
const issueLoading = ref(false)
const issueCouponName = ref('')
const issueList = ref([])

const couponQuery = reactive({ status: undefined, useType: undefined, name: '' })
const couponPag = reactive({ current: 1, pageSize: 20, total: 0 })
const recordQuery = reactive({ status: undefined, name: '' })
const recordPag = reactive({ current: 1, pageSize: 20, total: 0 })

const useTypeMap = { 1: '通用券', 2: '商品券', 3: '品类券' }
const typeMap = { 1: '手动领取', 2: '新人券', 3: '赠送券' }

const defaultForm = () => ({
  name: '', money: 10, minPrice: 50, isLimited: true, total: 100, useType: 1,
  primaryKey: '', receiveStartTime: new Date().toISOString(), isFixedTime: false,
  day: 30, type: 1, sort: 0, status: true
})
const form = reactive(defaultForm())

const couponCols = [
  { title: '名称', dataIndex: 'name' },
  { title: '类型', key: 'useType', width: 95 },
  { title: '面值', key: 'money', width: 90 },
  { title: '门槛', key: 'minPrice', width: 90 },
  { title: '领取方式', key: 'type', width: 100 },
  { title: '有效期', key: 'valid', width: 85 },
  { title: '剩余/总量', key: 'total', width: 110 },
  { title: '状态', key: 'status', width: 90 },
  { title: '操作', key: 'action', width: 180 }
]

const recordCols = [
  { title: '优惠券', dataIndex: 'name' },
  { title: '面值', dataIndex: 'money', width: 90 },
  { title: '领取方式', customRender: ({ record }) => typeMap[record.type] || record.type, width: 100 },
  { title: '状态', customRender: ({ record }) => ['未使用', '已使用', '已失效'][record.status] || '未知', width: 90 },
  { title: '领取时间', customRender: ({ record }) => (record.createdAt ? String(record.createdAt).slice(0, 19).replace('T', ' ') : '-'), width: 165 }
]

async function loadData() {
  loading.value = true
  try {
    if (activeTab.value === 'coupon') {
      const res = await getCouponList({
        status: couponQuery.status,
        useType: couponQuery.useType,
        name: couponQuery.name || undefined,
        page: couponPag.current,
        size: couponPag.pageSize
      })
      coupons.value = res?.items || []
      couponPag.total = res?.total || 0
    } else {
      const res = await getCouponUserList({
        status: recordQuery.status,
        name: recordQuery.name || undefined,
        page: recordPag.current,
        size: recordPag.pageSize
      })
      records.value = res?.items || []
      recordPag.total = res?.total || 0
    }
  } finally {
    loading.value = false
  }
}

const handleTabChange = () => loadData()
const searchCoupons = () => { couponPag.current = 1; loadData() }
const resetCoupons = () => { Object.assign(couponQuery, { status: undefined, useType: undefined, name: '' }); searchCoupons() }
const onCouponPage = (p) => { couponPag.current = p.current; loadData() }

const searchRecords = () => { recordPag.current = 1; loadData() }
const resetRecords = () => { Object.assign(recordQuery, { status: undefined, name: '' }); searchRecords() }
const onRecordPage = (p) => { recordPag.current = p.current; loadData() }

function openCouponModal(record) {
  Object.assign(form, defaultForm())
  if (record) {
    isCopy.value = true
    Object.assign(form, {
      name: `${record.name} (复制)`,
      money: record.money,
      minPrice: record.minPrice,
      isLimited: record.isLimited ?? true,
      total: record.total ?? 100,
      useType: record.useType ?? 1,
      primaryKey: record.primaryKey || '',
      day: record.day ?? 30,
      type: record.type ?? 1,
      sort: record.sort ?? 0,
      status: record.status ?? true
    })
  } else {
    isCopy.value = false
  }
  modalOpen.value = true
}

async function submitCoupon() {
  if (!form.name) return message.warning('请输入名称')
  await saveCoupon(form)
  message.success('保存成功')
  modalOpen.value = false
  loadData()
}

async function toggleStatus(id, status) {
  await updateCouponStatus(id, status)
  message.success('状态已更新')
  loadData()
}

async function openSendModal(record) {
  sendCouponId.value = record.id
  sendCouponName.value = record.name
  sendUid.value = undefined
  if (!memberOptions.value.length) {
    const res = await getMemberList({ page: 1, size: 200 }).catch(() => ({ items: [] }))
    memberOptions.value = (res?.items || []).map(u => ({ label: `${u.nickname || u.account} (${u.phone || '无手机'})`, value: u.id }))
  }
  sendOpen.value = true
}

async function submitSend() {
  if (!sendUid.value) return message.warning('请选择会员')
  await sendCouponToUser(sendCouponId.value, sendUid.value)
  message.success('发放成功')
  sendOpen.value = false
}

async function openCouponRecords(record) {
  issueCouponName.value = record.name
  issueOpen.value = true
  issueLoading.value = true
  try {
    const res = await getCouponUserList({ couponId: record.id, page: 1, size: 50 })
    issueList.value = res?.items || []
  } finally {
    issueLoading.value = false
  }
}

onMounted(loadData)
</script>
