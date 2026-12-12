<template>
  <div class="page-container" v-if="detail">
    <div class="card-box">
      <a-descriptions title="订单详情" :column="{ xs: 1, sm: 2 }" bordered>
        <a-descriptions-item label="订单号">
          <span>{{ detail.orderId || detail.orderNo }}</span>
          <a-button type="link" size="small" @click="copyNo">复制</a-button>
        </a-descriptions-item>
        <a-descriptions-item label="实付金额">¥{{ Number(detail.payPrice || 0).toFixed(2) }}</a-descriptions-item>
        <a-descriptions-item label="收货人">{{ detail.realName }} ({{ detail.userPhone }})</a-descriptions-item>
        <a-descriptions-item label="收货地址">{{ detail.userAddress }}</a-descriptions-item>
        <a-descriptions-item v-if="detail.verifyCode" label="自提核销码">
          <a-tag color="red" style="font-size: 14px;">{{ detail.verifyCode }}</a-tag>
        </a-descriptions-item>
        <a-descriptions-item label="物流信息">{{ detail.deliveryName || '-' }} {{ detail.deliveryId || '' }}</a-descriptions-item>
        <a-descriptions-item label="备注">{{ detail.mark || '-' }}</a-descriptions-item>
      </a-descriptions>

      <a-list header="商品明细" :data-source="detail.orderInfoList || []" style="margin-top: 16px;">
        <template #renderItem="{ item }">
          <a-list-item>
            <a-list-item-meta :title="item.productName" :description="`${item.sku || '默认'} · ¥${item.price} × ${item.payNum}`" />
          </a-list-item>
        </template>
      </a-list>

      <div style="margin-top: 16px; display: flex; gap: 10px; flex-wrap: wrap;">
        <a-button v-if="detail.deliveryId" @click="router.push(`/order/logistics/${detail.orderId || detail.orderNo}`)">查看物流</a-button>
        <a-button v-if="detail.paid && detail.refundStatus === 0" @click="router.push(`/order/refund/${detail.orderId || detail.orderNo}`)">申请退货</a-button>
        <a-button type="primary" ghost @click="handleAgain">再次购买</a-button>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { getOrderDetail, againOrder } from '@/api/front'

const route = useRoute()
const router = useRouter()
const detail = ref(null)

async function copyNo() {
  await navigator.clipboard?.writeText(detail.value.orderId || detail.value.orderNo)
  message.success('订单号已复制')
}

async function handleAgain() {
  const res = await againOrder({ orderNo: detail.value.orderId || detail.value.orderNo })
  const cateId = res?.cateId || res?.cartId || res
  if (cateId) router.push(`/order/confirm?cartIds=${cateId}&isNew=true`)
}

onMounted(async () => {
  detail.value = await getOrderDetail(route.params.id)
})
</script>
