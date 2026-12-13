<template>
  <div class="page-container">
    <div class="card-box" style="max-width: 520px; margin: 24px auto; text-align: center;">
      <template v-if="!paidSuccess">
        <h2>订单支付</h2>
        <p style="color: #666;">订单号：{{ orderNo }}</p>
        <a-radio-group v-model:value="payType" style="margin: 20px 0;">
          <a-radio value="yue">余额支付</a-radio>
          <a-radio value="weixin">微信支付</a-radio>
        </a-radio-group>
        <div>
          <a-button type="primary" danger size="large" :loading="paying" block @click="handlePay">立即支付</a-button>
        </div>
        <div v-if="payResult && !payResult.paid" style="margin-top: 16px;">
          <a-alert type="warning" show-icon :message="payResult.message || '请在微信中完成支付'" />
          <a v-if="payResult.mwebUrl" :href="payResult.mwebUrl" target="_blank">
            <a-button type="primary" style="margin-top: 12px;">打开微信支付</a-button>
          </a>
          <div v-if="payResult.codeUrl" style="margin-top: 12px; word-break: break-all; color: #666;">
            {{ payResult.codeUrl }}
          </div>
        </div>
      </template>

      <a-result v-else status="success" title="支付成功" :sub-title="`订单号：${orderNo}`">
        <template #extra>
          <a-space>
            <a-button type="primary" @click="router.replace(`/order/detail/${orderNo}`)">查看订单</a-button>
            <a-button @click="router.replace('/')">返回首页</a-button>
          </a-space>
        </template>
      </a-result>
    </div>
  </div>
</template>

<script setup>
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { payOrder } from '@/api/front'
import { useUserStore } from '@/stores/user'

const route = useRoute()
const router = useRouter()
const userStore = useUserStore()

const orderNo = ref(route.query.orderNo || '')
const payType = ref(route.query.payType || 'yue')
const paying = ref(false)
const paidSuccess = ref(false)
const payResult = ref(null)

async function handlePay() {
  paying.value = true
  try {
    const res = await payOrder({ uni: orderNo.value, paytype: payType.value, from: 'h5' })
    payResult.value = res
    if (res?.paid === true) {
      paidSuccess.value = true
      await userStore.refreshUser()
    }
  } finally {
    paying.value = false
  }
}
</script>
