<template>
  <div class="page-container">
    <div class="card-box" style="max-width: 600px; margin: 0 auto;">
      <h3>申请退货/退款</h3>
      <a-form :model="form" layout="vertical">
        <a-form-item label="退款原因" required>
          <a-select v-model:value="form.text" placeholder="请选择退款原因">
            <a-select-option v-for="r in reasons" :key="r" :value="r">{{ r }}</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item label="补充说明">
          <a-textarea v-model:value="form.refund_reason_wap_explain" :rows="4" placeholder="请描述具体问题" />
        </a-form-item>
        <a-button type="primary" danger block @click="submit">提交申请</a-button>
      </a-form>
    </div>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { getRefundReasons, applyRefund } from '@/api/front'

const route = useRoute()
const router = useRouter()
const reasons = ref(['不想要了', '商品与描述不符', '质量问题', '其他原因'])
const form = reactive({ uni: route.params.id, text: '', refund_reason_wap_explain: '' })

async function submit() {
  if (!form.text) return message.warning('请选择退款原因')
  await applyRefund(form)
  message.success('退款申请已提交')
  router.replace('/order/list?type=-3')
}

onMounted(async () => {
  const res = await getRefundReasons().catch(() => [])
  if (Array.isArray(res) && res.length) reasons.value = res
})
</script>
