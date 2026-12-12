<template>
  <div class="page-container">
    <div class="card-box">
      <a-tabs v-model:activeKey="type" @change="loadData">
        <a-tab-pane :key="0" tab="待付款" />
        <a-tab-pane :key="1" tab="待发货" />
        <a-tab-pane :key="2" tab="待收货" />
        <a-tab-pane :key="3" tab="待评价" />
        <a-tab-pane :key="4" tab="已完成" />
        <a-tab-pane :key="-3" tab="退款/售后" />
      </a-tabs>

      <a-spin :spinning="loading">
        <div v-for="order in list" :key="order.id" class="order-card">
          <div class="order-head">
            <span>订单号：{{ order.orderId || order.orderNo }}</span>
            <a-tag color="blue">{{ order.orderStatus || statusText(order) }}</a-tag>
          </div>
          <div class="order-body" @click="router.push(`/order/detail/${order.orderId || order.orderNo}`)">
            <div v-for="(item, idx) in order.orderInfoList || []" :key="idx" class="order-prod">
              <img :src="item.image || '/assets/placeholder.svg'" alt="" />
              <div style="flex: 1;">
                <div>{{ item.productName }}</div>
                <div style="font-size: 12px; color: #999;">{{ item.sku || '默认' }} × {{ item.payNum }}</div>
              </div>
              <span>¥{{ Number(item.price || 0).toFixed(2) }}</span>
            </div>
          </div>
          <div class="order-foot">
            <span>实付：<strong class="price-text">¥{{ Number(order.payPrice || 0).toFixed(2) }}</strong></span>
            <a-space>
              <a-button v-if="!order.paid" size="small" @click="onCancel(order.id)">取消订单</a-button>
              <a-button v-if="!order.paid" type="primary" danger size="small" @click="router.push(`/order/pay?orderNo=${order.orderId || order.orderNo}`)">去支付</a-button>
              <a-button v-if="order.paid && order.status === 1" type="primary" size="small" @click="onTake(order.id)">确认收货</a-button>
              <a-button v-if="order.paid && order.status === 2" size="small" @click="router.push(`/order/comment/${order.orderId || order.orderNo}`)">去评价</a-button>
              <a-button v-if="!order.paid || order.status === 3" size="small" danger @click="onDelete(order.id)">删除</a-button>
              <a-button size="small" @click="router.push(`/order/detail/${order.orderId || order.orderNo}`)">查看详情</a-button>
            </a-space>
          </div>
        </div>
        <a-empty v-if="!list.length" description="暂无订单" />
      </a-spin>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { message, Modal } from 'ant-design-vue'
import { getOrderList, cancelOrder, takeOrder, deleteOrder } from '@/api/front'

const route = useRoute()
const router = useRouter()
const type = ref(Number(route.query.type ?? 0))
const list = ref([])
const loading = ref(false)

const statusText = (o) => (!o.paid ? '待付款' : ['待发货', '待收货', '待评价', '已完成'][o.status] || '处理中')

async function loadData() {
  loading.value = true
  try {
    const res = await getOrderList({ type: type.value, page: 1, size: 30 })
    list.value = res?.items || res?.list || []
  } finally {
    loading.value = false
  }
}

function onCancel(id) {
  Modal.confirm({
    title: '确定取消订单？',
    onOk: async () => {
      await cancelOrder(id)
      message.success('已取消')
      loadData()
    }
  })
}

function onTake(id) {
  Modal.confirm({
    title: '确认已收到商品？',
    onOk: async () => {
      await takeOrder(id)
      message.success('已确认收货')
      loadData()
    }
  })
}

function onDelete(id) {
  Modal.confirm({
    title: '确定删除该订单？',
    onOk: async () => {
      await deleteOrder(id)
      message.success('订单已删除')
      loadData()
    }
  })
}

onMounted(loadData)
</script>

<style scoped>
.order-card {
  border: 1px solid #f0f0f0;
  border-radius: 8px;
  padding: 12px 14px;
  margin-bottom: 12px;
}
.order-head, .order-foot {
  display: flex;
  justify-content: space-between;
  align-items: center;
}
.order-head {
  padding-bottom: 8px;
  border-bottom: 1px solid #f5f5f5;
  font-size: 13px;
}
.order-body {
  padding: 10px 0;
  cursor: pointer;
}
.order-prod {
  display: flex;
  align-items: center;
  gap: 10px;
  margin-bottom: 6px;
}
.order-prod img {
  width: 52px;
  height: 52px;
  object-fit: cover;
  border-radius: 6px;
}
.order-foot {
  padding-top: 8px;
  border-top: 1px solid #f5f5f5;
}
</style>
