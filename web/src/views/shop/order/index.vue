<template>
  <div class="shop-order">
    <a-card :bordered="false">
      <a-tabs v-model:activeKey="activeTab" @change="handleTabChange">
        <a-tab-pane key="all" tab="全部" />
        <a-tab-pane key="0" tab="待发货" />
        <a-tab-pane key="1" tab="待收货" />
        <a-tab-pane key="2" tab="待评价" />
        <a-tab-pane key="3" tab="已完成" />
        <a-tab-pane key="-1" tab="已取消" />
      </a-tabs>

      <a-form layout="inline" style="margin-bottom: 16px;">
        <a-form-item label="订单号">
          <a-input v-model:value="query.orderId" placeholder="输入订单号" allow-clear style="width: 220px" @pressEnter="handleSearch" />
        </a-form-item>
        <a-form-item>
          <a-space>
            <a-button type="primary" @click="handleSearch">查询</a-button>
            <a-button @click="handleReset">重置</a-button>
          </a-space>
        </a-form-item>
      </a-form>

      <a-table :columns="columns" :data-source="list" :loading="loading" :pagination="pagination" row-key="id" @change="handleTableChange">
        <template #bodyCell="{ column, record }">
          <template v-if="column.key === 'products'">
            <div v-if="record.productList?.length">
              <div v-for="(item, idx) in record.productList" :key="idx" class="order-prod-item">
                <img v-if="item.image" :src="item.image" class="order-prod-img" alt="" />
                <span class="order-prod-text">{{ item.productName }} ({{ item.sku || '默认' }}) × {{ item.payNum }}</span>
              </div>
            </div>
            <span v-else>-</span>
          </template>
          <template v-else-if="column.key === 'receiver'">
            <div>{{ record.realName }}</div>
            <div style="font-size: 12px; color: rgba(0,0,0,0.45);">{{ record.userPhone }}</div>
          </template>
          <template v-else-if="column.key === 'payPrice'">
            <span style="color: #cf1322; font-weight: 600;">¥{{ Number(record.payPrice).toFixed(2) }}</span>
          </template>
          <template v-else-if="column.key === 'paid'">
            <a-tag :color="record.paid ? 'green' : 'orange'">{{ record.paid ? '已支付' : '未支付' }}</a-tag>
          </template>
          <template v-else-if="column.key === 'status'">
            <a-tag :color="record.refundStatus === 1 ? 'red' : 'blue'">{{ statusLabel(record) }}</a-tag>
          </template>
          <template v-else-if="column.key === 'createdAt'">
            {{ record.createdAt ? String(record.createdAt).slice(0, 19).replace('T', ' ') : '-' }}
          </template>
          <template v-else-if="column.key === 'action'">
            <a-space>
              <a-button type="link" size="small" @click="openDetail(record.id)">详情</a-button>
              <a-button v-if="!record.paid" type="link" size="small" @click="openEditPrice(record)">改价</a-button>
              <a-button v-if="record.paid && record.status === 0 && record.refundStatus === 0" type="link" size="small" @click="openSend(record)">发货</a-button>
              <a-dropdown>
                <a-button type="link" size="small">更多 <DownOutlined /></a-button>
                <template #overlay>
                  <a-menu>
                    <a-menu-item @click="openLogs(record.id)">订单记录</a-menu-item>
                    <a-menu-item @click="openMark(record)">订单备注</a-menu-item>
                    <a-menu-item v-if="record.paid && record.refundStatus === 1" @click="openRefund(record)">立即退款</a-menu-item>
                    <a-menu-item v-if="record.paid && record.refundStatus === 1" @click="openRefuse(record)">拒绝退款</a-menu-item>
                    <a-menu-item @click="handleDelete(record.id)"><span style="color: #ff4d4f;">删除订单</span></a-menu-item>
                  </a-menu>
                </template>
              </a-dropdown>
            </a-space>
          </template>
        </template>
      </a-table>
    </a-card>

    <!-- 订单详情抽屉 -->
    <a-drawer v-model:open="detailOpen" title="订单详情" width="600">
      <template v-if="detail">
        <a-descriptions :column="1" bordered size="small">
          <a-descriptions-item label="订单号">{{ detail.orderNo }}</a-descriptions-item>
          <a-descriptions-item label="收货人">{{ detail.realName }} ({{ detail.userPhone }})</a-descriptions-item>
          <a-descriptions-item label="收货地址">{{ detail.userAddress }}</a-descriptions-item>
          <a-descriptions-item label="实付金额">¥{{ Number(detail.payPrice).toFixed(2) }}</a-descriptions-item>
          <a-descriptions-item label="支付方式">{{ detail.payType }}</a-descriptions-item>
          <a-descriptions-item label="物流信息">
            <span>{{ detail.deliveryName || '-' }} {{ detail.deliveryId || '' }}</span>
            <a-button v-if="detail.deliveryId" type="link" size="small" @click="loadLogistics(detail.id)">查看物流轨迹</a-button>
          </a-descriptions-item>
          <a-descriptions-item label="备注">{{ detail.mark || '-' }}</a-descriptions-item>
        </a-descriptions>

        <a-list v-if="detail.orderInfoList" header="商品明细" :data-source="detail.orderInfoList" style="margin-top: 16px;">
          <template #renderItem="{ item }">
            <a-list-item>
              <a-list-item-meta :title="item.productName" :description="`规格: ${item.sku || '默认'} · ¥${item.price} × ${item.payNum}`" />
            </a-list-item>
          </template>
        </a-list>

        <div v-if="logisticsInfo" style="margin-top: 16px;">
          <a-divider>物流轨迹</a-divider>
          <a-timeline v-if="Array.isArray(logisticsInfo.list) && logisticsInfo.list.length">
            <a-timeline-item v-for="(step, idx) in logisticsInfo.list" :key="idx">
              <div>{{ step.status || step.acceptStation || step.context }}</div>
              <div style="font-size: 12px; color: rgba(0,0,0,0.45);">{{ step.time || step.acceptTime }}</div>
            </a-timeline-item>
          </a-timeline>
          <a-empty v-else description="暂无物流轨迹" />
        </div>
      </template>
    </a-drawer>

    <!-- 发货弹窗 -->
    <a-modal v-model:open="sendOpen" title="订单发货" @ok="submitSend">
      <a-form :model="sendForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="发货类型">
          <a-select v-model:value="sendForm.type">
            <a-select-option value="express">快递发货</a-select-option>
            <a-select-option value="send">商家配送</a-select-option>
            <a-select-option value="fictitious">虚拟发货</a-select-option>
          </a-select>
        </a-form-item>
        <template v-if="sendForm.type === 'express'">
          <a-form-item label="快递公司">
            <a-select v-if="expressList.length" v-model:value="sendForm.expressCode" show-search option-filter-prop="label" placeholder="选择快递公司">
              <a-select-option v-for="exp in expressList" :key="exp.code" :value="exp.code" :label="exp.name">{{ exp.name }} ({{ exp.code }})</a-select-option>
            </a-select>
            <a-input v-else v-model:value="sendForm.expressCode" placeholder="如: SF / YTO" />
          </a-form-item>
          <a-form-item label="快递单号" required><a-input v-model:value="sendForm.expressId" placeholder="请输入快递单号" /></a-form-item>
        </template>
      </a-form>
    </a-modal>

    <!-- 订单改价弹窗 -->
    <a-modal v-model:open="editPriceOpen" title="修改订单金额" @ok="submitEditPrice">
      <a-form :model="priceForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="实付金额" required>
          <a-input-number v-model:value="priceForm.payPrice" :min="0" :precision="2" style="width: 100%" />
        </a-form-item>
      </a-form>
    </a-modal>

    <!-- 订单备注弹窗 -->
    <a-modal v-model:open="markOpen" title="订单备注" @ok="submitMark">
      <a-textarea v-model:value="markForm.mark" :rows="4" placeholder="请输入订单备注" />
    </a-modal>

    <!-- 立即退款弹窗 -->
    <a-modal v-model:open="refundOpen" title="退款处理" @ok="submitRefund">
      <a-form :model="refundForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="退款金额" required>
          <a-input-number v-model:value="refundForm.amount" :min="0.01" :max="refundForm.maxAmount" :precision="2" style="width: 100%" />
        </a-form-item>
      </a-form>
    </a-modal>

    <!-- 拒绝退款弹窗 -->
    <a-modal v-model:open="refuseOpen" title="拒绝退款" @ok="submitRefuse">
      <a-textarea v-model:value="refuseForm.reason" :rows="4" placeholder="请输入拒绝退款原因" />
    </a-modal>

    <!-- 操作记录弹窗 -->
    <a-modal v-model:open="logOpen" title="订单操作记录" width="680px" :footer="null">
      <a-table :columns="logColumns" :data-source="logList" :loading="logLoading" :pagination="false" size="small" row-key="id">
        <template #bodyCell="{ column, record }">
          <template v-if="column.key === 'createdAt'">
            {{ record.createdAt ? String(record.createdAt).slice(0, 19).replace('T', ' ') : '-' }}
          </template>
        </template>
      </a-table>
    </a-modal>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message, Modal } from 'ant-design-vue'
import { DownOutlined } from '@ant-design/icons-vue'
import {
  getOrderList, getOrderInfo, updateOrder, deleteOrder, sendOrder, markOrder,
  getOrderLogistics, refundOrder, refuseRefund, getOrderStatusList
} from '@/api/shop/order'
import { getExpressList } from '@/api/shop/content'

const list = ref([])
const expressList = ref([])
const loading = ref(false)
const activeTab = ref('all')

const detailOpen = ref(false)
const detail = ref(null)
const logisticsInfo = ref(null)

const sendOpen = ref(false)
const sendForm = reactive({ id: null, type: 'express', expressCode: 'SF', expressId: '' })

const editPriceOpen = ref(false)
const priceForm = reactive({ id: null, payPrice: 0 })

const markOpen = ref(false)
const markForm = reactive({ id: null, mark: '' })

const refundOpen = ref(false)
const refundForm = reactive({ orderId: null, amount: 0, maxAmount: 0, type: 1 })

const refuseOpen = ref(false)
const refuseForm = reactive({ id: null, reason: '' })

const logOpen = ref(false)
const logLoading = ref(false)
const logList = ref([])

const query = reactive({ orderId: '', status: undefined })
const pagination = reactive({ current: 1, pageSize: 20, total: 0 })

const columns = [
  { title: '订单号', dataIndex: 'orderNo', key: 'orderNo', width: 190 },
  { title: '商品信息', key: 'products' },
  { title: '收货人', key: 'receiver', width: 130 },
  { title: '实付金额', key: 'payPrice', width: 100 },
  { title: '支付', key: 'paid', width: 85 },
  { title: '状态', key: 'status', width: 100 },
  { title: '下单时间', key: 'createdAt', width: 165 },
  { title: '操作', key: 'action', width: 210 }
]

const logColumns = [
  { title: '类型', dataIndex: 'changeType', key: 'changeType', width: 120 },
  { title: '操作记录', dataIndex: 'changeMessage', key: 'changeMessage' },
  { title: '操作时间', key: 'createdAt', width: 165 }
]

const statusLabel = (r) => {
  if (r.refundStatus === 1) return '退款申请中'
  if (r.refundStatus === 2) return '已退款'
  if (!r.paid) return '待付款'
  return ['待发货', '待收货', '待评价', '已完成'][r.status] || '已取消'
}

async function loadData() {
  loading.value = true
  try {
    const res = await getOrderList({ orderId: query.orderId || undefined, status: query.status, isDel: false, page: pagination.current, size: pagination.pageSize })
    list.value = res?.items || []
    pagination.total = res?.total || 0
  } finally {
    loading.value = false
  }
}

const handleTabChange = (key) => {
  query.status = key === 'all' ? undefined : Number(key)
  handleSearch()
}
const handleSearch = () => { pagination.current = 1; loadData() }
const handleReset = () => { query.orderId = ''; activeTab.value = 'all'; query.status = undefined; handleSearch() }
const handleTableChange = (p) => { pagination.current = p.current; loadData() }

async function openDetail(id) {
  logisticsInfo.value = null
  detail.value = await getOrderInfo(id)
  detailOpen.value = true
}

async function loadLogistics(id) {
  logisticsInfo.value = await getOrderLogistics(id)
}

function openSend(r) {
  sendForm.id = r.id
  sendForm.type = 'express'
  sendForm.expressCode = expressList.value[0]?.code || 'SF'
  sendForm.expressId = ''
  sendOpen.value = true
}

async function submitSend() {
  if (sendForm.type === 'express' && !sendForm.expressId) {
    return message.warning('请输入快递单号')
  }
  await sendOrder(sendForm)
  message.success('发货成功')
  sendOpen.value = false
  loadData()
}

function openEditPrice(r) {
  priceForm.id = r.id
  priceForm.payPrice = Number(r.payPrice || 0)
  editPriceOpen.value = true
}

async function submitEditPrice() {
  await updateOrder(priceForm.id, { payPrice: priceForm.payPrice })
  message.success('改价成功')
  editPriceOpen.value = false
  loadData()
}

function openMark(r) {
  markForm.id = r.id
  markForm.mark = r.mark || ''
  markOpen.value = true
}

async function submitMark() {
  await markOrder(markForm.id, markForm.mark)
  message.success('备注已更新')
  markOpen.value = false
  loadData()
}

function openRefund(r) {
  refundForm.orderId = r.id
  refundForm.amount = Number(r.payPrice || 0)
  refundForm.maxAmount = Number(r.payPrice || 0)
  refundOpen.value = true
}

async function submitRefund() {
  await refundOrder({ orderId: refundForm.orderId, amount: refundForm.amount, type: refundForm.type })
  message.success('退款成功')
  refundOpen.value = false
  loadData()
}

function openRefuse(r) {
  refuseForm.id = r.id
  refuseForm.reason = ''
  refuseOpen.value = true
}

async function submitRefuse() {
  if (!refuseForm.reason.trim()) return message.warning('请输入拒绝原因')
  await refuseRefund({ id: refuseForm.id, reason: refuseForm.reason.trim() })
  message.success('已拒绝退款')
  refuseOpen.value = false
  loadData()
}

async function openLogs(id) {
  logOpen.value = true
  logLoading.value = true
  try {
    const res = await getOrderStatusList({ oid: id, page: 1, size: 50 })
    logList.value = res?.items || []
  } finally {
    logLoading.value = false
  }
}

function handleDelete(id) {
  Modal.confirm({
    title: '确认删除该订单？',
    onOk: async () => {
      await deleteOrder(id)
      message.success('订单已删除')
      loadData()
    }
  })
}

onMounted(async () => {
  const exp = await getExpressList({ page: 1, size: 100 }).catch(() => ({ items: [] }))
  expressList.value = exp?.items || []
  await loadData()
})
</script>

<style scoped>
.order-prod-item {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 4px;
}
.order-prod-img {
  width: 28px;
  height: 28px;
  object-fit: cover;
  border-radius: 4px;
}
.order-prod-text {
  font-size: 12px;
}
</style>
