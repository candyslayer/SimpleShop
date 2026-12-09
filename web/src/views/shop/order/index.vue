<template>
  <div class="shop-order">
    <a-card :bordered="false">
      <a-form layout="inline" style="margin-bottom: 16px;">
        <a-form-item label="订单号">
          <a-input v-model:value="query.orderId" placeholder="输入订单号" allow-clear style="width: 220px" @pressEnter="handleSearch" />
        </a-form-item>
        <a-form-item label="状态">
          <a-select v-model:value="query.status" allow-clear placeholder="全部状态" style="width: 140px" @change="handleSearch">
            <a-select-option :value="0">待发货</a-select-option>
            <a-select-option :value="1">待收货</a-select-option>
            <a-select-option :value="2">待评价</a-select-option>
            <a-select-option :value="3">已完成</a-select-option>
            <a-select-option :value="-1">已取消</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item><a-button type="primary" @click="handleSearch">查询</a-button></a-form-item>
      </a-form>

      <a-table :columns="columns" :data-source="list" :loading="loading" :pagination="pagination" row-key="id" @change="handleTableChange">
        <template #bodyCell="{ column, record }">
          <template v-if="column.key === 'payPrice'">
            <span style="color: #cf1322; font-weight: 600;">¥{{ Number(record.payPrice).toFixed(2) }}</span>
          </template>
          <template v-else-if="column.key === 'paid'">
            <a-tag :color="record.paid ? 'green' : 'orange'">{{ record.paid ? '已支付' : '未支付' }}</a-tag>
          </template>
          <template v-else-if="column.key === 'status'">
            <a-tag color="blue">{{ statusLabel(record) }}</a-tag>
          </template>
          <template v-else-if="column.key === 'action'">
            <a-space>
              <a-button type="link" size="small" @click="openDetail(record.id)">详情</a-button>
              <a-button v-if="record.paid && record.status === 0" type="link" size="small" @click="openSend(record)">发货</a-button>
              <a-button v-if="record.paid && record.refundStatus === 1" type="link" size="small" @click="handleRefund(record)">同意退款</a-button>
              <a-button type="link" size="small" @click="openMark(record)">备注</a-button>
            </a-space>
          </template>
        </template>
      </a-table>
    </a-card>

    <a-drawer v-model:open="detailOpen" title="订单详情" width="560">
      <a-descriptions v-if="detail" :column="1" bordered size="small">
        <a-descriptions-item label="订单号">{{ detail.orderNo }}</a-descriptions-item>
        <a-descriptions-item label="收货人">{{ detail.realName }} ({{ detail.userPhone }})</a-descriptions-item>
        <a-descriptions-item label="收货地址">{{ detail.userAddress }}</a-descriptions-item>
        <a-descriptions-item label="实付金额">¥{{ Number(detail.payPrice).toFixed(2) }}</a-descriptions-item>
        <a-descriptions-item label="支付方式">{{ detail.payType }}</a-descriptions-item>
        <a-descriptions-item label="物流">{{ detail.deliveryName || '-' }} {{ detail.deliveryId || '' }}</a-descriptions-item>
        <a-descriptions-item label="备注">{{ detail.mark || '-' }}</a-descriptions-item>
      </a-descriptions>
      <a-list v-if="detail?.orderInfoList" header="商品明细" :data-source="detail.orderInfoList" style="margin-top: 16px;">
        <template #renderItem="{ item }">
          <a-list-item>
            <a-list-item-meta :title="item.productName" :description="`规格: ${item.sku} · ¥${item.price} x ${item.payNum}`" />
          </a-list-item>
        </template>
      </a-list>
    </a-drawer>

    <a-modal v-model:open="sendOpen" title="订单发货" @ok="submitSend">
      <a-form :model="sendForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="发货类型">
          <a-select v-model:value="sendForm.type">
            <a-select-option value="express">快递发货</a-select-option>
            <a-select-option value="send">商家配送</a-select-option>
            <a-select-option value="fictitious">虚拟发货</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item label="快递公司"><a-input v-model:value="sendForm.expressCode" placeholder="如: SF / YTO" /></a-form-item>
        <a-form-item label="快递单号"><a-input v-model:value="sendForm.expressId" /></a-form-item>
      </a-form>
    </a-modal>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message, Modal } from 'ant-design-vue'
import { getOrderList, getOrderInfo, sendOrder, markOrder, refundOrder } from '@/api/shop/order'

const list = ref([])
const loading = ref(false)
const detailOpen = ref(false)
const detail = ref(null)
const sendOpen = ref(false)
const query = reactive({ orderId: '', status: undefined })
const pagination = reactive({ current: 1, pageSize: 20, total: 0 })
const sendForm = reactive({ id: null, type: 'express', expressCode: 'SF', expressId: '' })

const columns = [
  { title: '订单号', dataIndex: 'orderNo', key: 'orderNo' },
  { title: '收货人', dataIndex: 'realName', key: 'realName', width: 110 },
  { title: '手机号', dataIndex: 'userPhone', key: 'userPhone', width: 130 },
  { title: '实付金额', key: 'payPrice', width: 110 },
  { title: '支付', key: 'paid', width: 90 },
  { title: '状态', key: 'status', width: 100 },
  { title: '操作', key: 'action', width: 220 }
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
  } finally { loading.value = false }
}

const handleSearch = () => { pagination.current = 1; loadData() }
const handleTableChange = (p) => { pagination.current = p.current; loadData() }

async function openDetail(id) {
  detail.value = await getOrderInfo(id)
  detailOpen.value = true
}
function openSend(r) {
  sendForm.id = r.id; sendForm.expressId = ''; sendOpen.value = true
}
async function submitSend() {
  await sendOrder(sendForm)
  message.success('发货成功')
  sendOpen.value = false
  loadData()
}
async function handleRefund(r) {
  await refundOrder({ orderId: r.id, amount: r.payPrice, type: 1 })
  message.success('退款成功')
  loadData()
}
function openMark(r) {
  let val = r.mark || ''
  Modal.confirm({
    title: '修改订单备注',
    content: `当前备注: ${val || '无'}，确定追加“已跟进”？`,
    onOk: async () => {
      await markOrder(r.id, (val ? val + ' ' : '') + '已跟进')
      message.success('备注已更新')
      loadData()
    }
  })
}
onMounted(loadData)
</script>
