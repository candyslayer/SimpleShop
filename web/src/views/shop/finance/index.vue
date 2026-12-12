<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="handleTabChange">
      <!-- 1. 提现申请 -->
      <a-tab-pane key="extract" tab="提现申请">
        <a-row :gutter="16" style="margin-bottom: 16px;" v-if="extractStats">
          <a-col :span="6"><a-statistic title="已提现总额" :value="extractStats.extracted ?? extractStats.total ?? 0" :precision="2" prefix="¥" /></a-col>
          <a-col :span="6"><a-statistic title="待审核金额" :value="extractStats.unExtract ?? extractStats.pending ?? 0" :precision="2" prefix="¥" /></a-col>
          <a-col :span="6"><a-statistic title="累计佣金" :value="extractStats.commissionCount ?? 0" :precision="2" prefix="¥" /></a-col>
          <a-col :span="6"><a-statistic title="未提现佣金" :value="extractStats.brokenCommission ?? 0" :precision="2" prefix="¥" /></a-col>
        </a-row>

        <a-form layout="inline" style="margin-bottom: 16px;">
          <a-form-item label="提现状态">
            <a-select v-model:value="extractQuery.status" allow-clear placeholder="全部" style="width: 130px" @change="searchExtract">
              <a-select-option :value="0">审核中</a-select-option>
              <a-select-option :value="1">已通过</a-select-option>
              <a-select-option :value="-1">已拒绝</a-select-option>
            </a-select>
          </a-form-item>
          <a-form-item label="关键词">
            <a-input v-model:value="extractQuery.keywords" placeholder="姓名 / 账号 / 失败原因" allow-clear style="width: 220px" @pressEnter="searchExtract" />
          </a-form-item>
          <a-form-item>
            <a-space>
              <a-button type="primary" @click="searchExtract">搜索</a-button>
              <a-button @click="resetExtract">重置</a-button>
            </a-space>
          </a-form-item>
        </a-form>

        <a-table :data-source="extracts" :columns="extractCols" :loading="loading" :pagination="extractPag" row-key="id" @change="onExtractPage">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'extractPrice'">
              <span style="font-weight: 600;">¥{{ Number(record.extractPrice || 0).toFixed(2) }}</span>
            </template>
            <template v-else-if="column.key === 'account'">
              <div v-if="record.extractType === 'bank'">{{ record.bankName }} · {{ record.bankCode }}</div>
              <div v-else-if="record.extractType === 'alipay'">支付宝: {{ record.alipayCode }}</div>
              <div v-else-if="record.extractType === 'weixin'">微信: {{ record.wechat }}</div>
              <span v-else>-</span>
            </template>
            <template v-else-if="column.key === 'status'">
              <a-tag :color="record.status === 1 ? 'green' : record.status === -1 ? 'red' : 'orange'">
                {{ record.status === 1 ? '已通过' : record.status === -1 ? '已拒绝' : '审核中' }}
              </a-tag>
              <div v-if="record.status === -1 && record.failMsg" style="font-size: 12px; color: #ff4d4f;">{{ record.failMsg }}</div>
            </template>
            <template v-else-if="column.key === 'createdAt'">{{ formatTime(record.createdAt) }}</template>
            <template v-else-if="column.key === 'action'">
              <a-space v-if="record.status === 0">
                <a-popconfirm title="确定通过该提现申请吗？" @confirm="auditExtract(record.id, 1, '')">
                  <a-button type="link" size="small">通过</a-button>
                </a-popconfirm>
                <a-button type="link" size="small" danger @click="openReject(record.id)">拒绝</a-button>
              </a-space>
              <span v-else>-</span>
            </template>
          </template>
        </a-table>
      </a-tab-pane>

      <!-- 2. 充值记录 -->
      <a-tab-pane key="recharge" tab="充值记录">
        <a-row :gutter="16" style="margin-bottom: 16px;" v-if="rechargeStats">
          <a-col :span="8"><a-statistic title="充值总金额" :value="rechargeStats.totalPrice ?? rechargeStats.total ?? 0" :precision="2" prefix="¥" /></a-col>
          <a-col :span="8"><a-statistic title="公众号/微信充值" :value="rechargeStats.wechatPrice ?? 0" :precision="2" prefix="¥" /></a-col>
          <a-col :span="8"><a-statistic title="小程序充值" :value="rechargeStats.routinePrice ?? 0" :precision="2" prefix="¥" /></a-col>
        </a-row>

        <a-form layout="inline" style="margin-bottom: 16px;">
          <a-form-item label="支付状态">
            <a-select v-model:value="rechargeQuery.paid" allow-clear placeholder="全部" style="width: 120px" @change="searchRecharge">
              <a-select-option :value="true">已支付</a-select-option>
              <a-select-option :value="false">未支付</a-select-option>
            </a-select>
          </a-form-item>
          <a-form-item label="订单号">
            <a-input v-model:value="rechargeQuery.keywords" placeholder="请输入充值单号" allow-clear style="width: 220px" @pressEnter="searchRecharge" />
          </a-form-item>
          <a-form-item>
            <a-space>
              <a-button type="primary" @click="searchRecharge">搜索</a-button>
              <a-button @click="resetRecharge">重置</a-button>
            </a-space>
          </a-form-item>
        </a-form>

        <a-table :data-source="recharges" :columns="rechargeCols" :loading="loading" :pagination="rechargePag" row-key="id" @change="onRechargePage">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'paid'">
              <a-tag :color="record.paid ? 'green' : 'orange'">{{ record.paid ? '已支付' : '未支付' }}</a-tag>
            </template>
            <template v-else-if="column.key === 'createdAt'">{{ formatTime(record.createdAt) }}</template>
            <template v-else-if="column.key === 'action'">
              <a-popconfirm title="确定删除该充值记录吗？" @confirm="removeRecharge(record.id)">
                <a-button type="link" size="small" danger>删除</a-button>
              </a-popconfirm>
            </template>
          </template>
        </a-table>
      </a-tab-pane>

      <!-- 3. 资金监控 -->
      <a-tab-pane key="monitor" tab="资金监控">
        <a-form layout="inline" style="margin-bottom: 16px;">
          <a-form-item label="收支类型">
            <a-select v-model:value="billQuery.pm" allow-clear placeholder="全部" style="width: 120px" @change="searchBill">
              <a-select-option :value="1">收入</a-select-option>
              <a-select-option :value="0">支出</a-select-option>
            </a-select>
          </a-form-item>
          <a-form-item label="关键词">
            <a-input v-model:value="billQuery.keywords" placeholder="标题 / 备注" allow-clear style="width: 220px" @pressEnter="searchBill" />
          </a-form-item>
          <a-form-item>
            <a-space>
              <a-button type="primary" @click="searchBill">搜索</a-button>
              <a-button @click="resetBill">重置</a-button>
            </a-space>
          </a-form-item>
        </a-form>

        <a-table :data-source="bills" :columns="billCols" :loading="loading" :pagination="billPag" row-key="id" @change="onBillPage">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'number'">
              <span :style="{ color: record.pm === 1 ? '#cf1322' : '#389e0d', fontWeight: 600 }">
                {{ record.pm === 1 ? '+' : '-' }}{{ Number(record.number || 0).toFixed(2) }}
              </span>
            </template>
            <template v-else-if="column.key === 'createdAt'">{{ formatTime(record.createdAt) }}</template>
          </template>
        </a-table>
      </a-tab-pane>
    </a-tabs>

    <a-modal v-model:open="rejectOpen" title="拒绝提现申请" @ok="submitReject">
      <a-textarea v-model:value="rejectForm.failMsg" :rows="4" placeholder="请输入拒绝原因" />
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import {
  getExtractApplyList, updateExtractApply, getExtractBalance,
  getRechargeLogList, deleteRechargeLog, getRechargeBalance,
  getFundsMonitorList
} from '@/api/shop/member'

const activeTab = ref('extract')
const loading = ref(false)

const extracts = ref([])
const extractStats = ref(null)
const extractQuery = reactive({ status: undefined, keywords: '' })
const extractPag = reactive({ current: 1, pageSize: 20, total: 0 })

const recharges = ref([])
const rechargeStats = ref(null)
const rechargeQuery = reactive({ paid: undefined, keywords: '' })
const rechargePag = reactive({ current: 1, pageSize: 20, total: 0 })

const bills = ref([])
const billQuery = reactive({ pm: undefined, keywords: '' })
const billPag = reactive({ current: 1, pageSize: 20, total: 0 })

const rejectOpen = ref(false)
const rejectForm = reactive({ id: null, failMsg: '' })

const formatTime = (t) => (t ? String(t).slice(0, 19).replace('T', ' ') : '-')

const extractCols = [
  { title: '姓名', dataIndex: 'realName', width: 110 },
  { title: '方式', dataIndex: 'extractType', width: 90 },
  { title: '提现账号', key: 'account' },
  { title: '提现金额', key: 'extractPrice', width: 110 },
  { title: '状态', key: 'status', width: 150 },
  { title: '申请时间', key: 'createdAt', width: 165 },
  { title: '操作', key: 'action', width: 130 }
]

const rechargeCols = [
  { title: '充值单号', dataIndex: 'orderId' },
  { title: '充值金额', dataIndex: 'price', width: 110 },
  { title: '赠送金额', dataIndex: 'givePrice', width: 110 },
  { title: '渠道', dataIndex: 'rechargeType', width: 100 },
  { title: '状态', key: 'paid', width: 95 },
  { title: '创建时间', key: 'createdAt', width: 165 },
  { title: '操作', key: 'action', width: 90 }
]

const billCols = [
  { title: '标题', dataIndex: 'title', width: 160 },
  { title: '分类', dataIndex: 'category', width: 100 },
  { title: '金额', key: 'number', width: 120 },
  { title: '结余', dataIndex: 'balance', width: 110 },
  { title: '备注', dataIndex: 'mark' },
  { title: '创建时间', key: 'createdAt', width: 165 }
]

async function loadData() {
  loading.value = true
  try {
    if (activeTab.value === 'extract') {
      const [res, stats] = await Promise.all([
        getExtractApplyList({ status: extractQuery.status, keywords: extractQuery.keywords || undefined, page: extractPag.current, size: extractPag.pageSize }),
        getExtractBalance().catch(() => null)
      ])
      extracts.value = res?.items || []
      extractPag.total = res?.total || 0
      extractStats.value = stats
    } else if (activeTab.value === 'recharge') {
      const [res, stats] = await Promise.all([
        getRechargeLogList({ paid: rechargeQuery.paid, keywords: rechargeQuery.keywords || undefined, page: rechargePag.current, size: rechargePag.pageSize }),
        getRechargeBalance().catch(() => null)
      ])
      recharges.value = res?.items || []
      rechargePag.total = res?.total || 0
      rechargeStats.value = stats
    } else {
      const res = await getFundsMonitorList({ pm: billQuery.pm, keywords: billQuery.keywords || undefined, page: billPag.current, size: billPag.pageSize })
      bills.value = res?.items || []
      billPag.total = res?.total || 0
    }
  } finally {
    loading.value = false
  }
}

const handleTabChange = () => loadData()
const searchExtract = () => { extractPag.current = 1; loadData() }
const resetExtract = () => { Object.assign(extractQuery, { status: undefined, keywords: '' }); searchExtract() }
const onExtractPage = (p) => { extractPag.current = p.current; loadData() }

const searchRecharge = () => { rechargePag.current = 1; loadData() }
const resetRecharge = () => { Object.assign(rechargeQuery, { paid: undefined, keywords: '' }); searchRecharge() }
const onRechargePage = (p) => { rechargePag.current = p.current; loadData() }

const searchBill = () => { billPag.current = 1; loadData() }
const resetBill = () => { Object.assign(billQuery, { pm: undefined, keywords: '' }); searchBill() }
const onBillPage = (p) => { billPag.current = p.current; loadData() }

async function auditExtract(id, status, failMsg) {
  await updateExtractApply({ id, status, failMsg })
  message.success('处理成功')
  loadData()
}

function openReject(id) {
  rejectForm.id = id
  rejectForm.failMsg = ''
  rejectOpen.value = true
}

async function submitReject() {
  if (!rejectForm.failMsg.trim()) return message.warning('请输入拒绝原因')
  await auditExtract(rejectForm.id, -1, rejectForm.failMsg.trim())
  rejectOpen.value = false
}

async function removeRecharge(id) {
  await deleteRechargeLog(id)
  message.success('删除成功')
  loadData()
}

onMounted(loadData)
</script>
