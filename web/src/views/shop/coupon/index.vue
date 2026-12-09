<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="loadData">
      <template #rightExtra>
        <a-button v-if="activeTab === 'coupon'" type="primary" @click="modalOpen = true">新增优惠券</a-button>
      </template>
      <a-tab-pane key="coupon" tab="优惠券列表">
        <a-table :data-source="coupons" :columns="couponCols" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'status'">
              <a-switch :checked="record.status" @change="val => toggleStatus(record.id, val)" />
            </template>
          </template>
        </a-table>
      </a-tab-pane>
      <a-tab-pane key="record" tab="领取记录">
        <a-table :data-source="records" :columns="recordCols" row-key="id" :pagination="false" />
      </a-tab-pane>
    </a-tabs>

    <a-modal v-model:open="modalOpen" title="新增优惠券" @ok="submitCoupon">
      <a-form :model="form" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="名称" required><a-input v-model:value="form.name" /></a-form-item>
        <a-form-item label="面值(元)"><a-input-number v-model:value="form.money" :min="1" style="width: 100%" /></a-form-item>
        <a-form-item label="最低消费"><a-input-number v-model:value="form.minPrice" :min="0" style="width: 100%" /></a-form-item>
        <a-form-item label="发放总量"><a-input-number v-model:value="form.total" :min="1" style="width: 100%" /></a-form-item>
        <a-form-item label="有效天数"><a-input-number v-model:value="form.day" :min="1" style="width: 100%" /></a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getCouponList, saveCoupon, updateCouponStatus, getCouponUserList } from '@/api/shop/marketing'

const activeTab = ref('coupon')
const coupons = ref([])
const records = ref([])
const modalOpen = ref(false)
const form = reactive({
  name: '', money: 10, minPrice: 50, isLimited: true, total: 100, useType: 1,
  primaryKey: '', receiveStartTime: new Date().toISOString(), isFixedTime: false,
  day: 30, type: 1, sort: 0, status: true
})

const couponCols = [
  { title: '名称', dataIndex: 'name' },
  { title: '面值', dataIndex: 'money' },
  { title: '门槛', dataIndex: 'minPrice' },
  { title: '剩余/总量', customRender: ({ record }) => `${record.lastTotal} / ${record.total}` },
  { title: '状态', key: 'status', width: 100 }
]
const recordCols = [
  { title: '优惠券', dataIndex: 'name' },
  { title: '面值', dataIndex: 'money' },
  { title: '方式', dataIndex: 'type' },
  { title: '状态', customRender: ({ record }) => ['未使用', '已使用', '已失效'][record.status] || '未知' }
]

async function loadData() {
  if (activeTab.value === 'coupon') coupons.value = (await getCouponList({ page: 1, size: 50 }))?.items || []
  else records.value = (await getCouponUserList({ page: 1, size: 50 }))?.items || []
}
async function submitCoupon() {
  if (!form.name) return message.warning('请输入名称')
  await saveCoupon(form)
  message.success('创建成功')
  modalOpen.value = false
  loadData()
}
async function toggleStatus(id, status) {
  await updateCouponStatus(id, status)
  message.success('状态已更新')
  loadData()
}
onMounted(loadData)
</script>
