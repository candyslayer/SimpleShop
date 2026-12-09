<template>
  <div>
    <a-row :gutter="16">
      <a-col :span="6"><a-card :bordered="false"><a-statistic title="分销员人数" :value="stats.spreadUserCount" /></a-card></a-col>
      <a-col :span="6"><a-card :bordered="false"><a-statistic title="推广订单数" :value="stats.orderCount" /></a-card></a-col>
      <a-col :span="6"><a-card :bordered="false"><a-statistic title="累计佣金" :value="stats.totalBrokerage" :precision="2" /></a-card></a-col>
      <a-col :span="6"><a-card :bordered="false"><a-statistic title="已提现佣金" :value="stats.extractBrokerage" :precision="2" /></a-card></a-col>
    </a-row>

    <a-card :bordered="false" title="分销配置" style="margin-top: 16px;">
      <a-form layout="inline" :model="cfg">
        <a-form-item label="开启分销"><a-switch v-model:checked="cfg.brokerageFuncStatus" /></a-form-item>
        <a-form-item label="一级返佣(%)"><a-input-number v-model:value="cfg.storeBrokerageRatio" :min="0" :max="100" /></a-form-item>
        <a-form-item label="二级返佣(%)"><a-input-number v-model:value="cfg.storeBrokerageTwo" :min="0" :max="100" /></a-form-item>
        <a-form-item label="最低提现(元)"><a-input-number v-model:value="cfg.userExtractMinPrice" :min="1" /></a-form-item>
        <a-form-item><a-button type="primary" @click="saveConfig">保存配置</a-button></a-form-item>
      </a-form>
    </a-card>

    <a-card :bordered="false" title="分销员列表" style="margin-top: 16px;">
      <a-table :data-source="list" :columns="cols" row-key="id" :pagination="false" />
    </a-card>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getRetailStatistics, getRetailConfig, setRetailConfig, getRetailList } from '@/api/shop/member'

const stats = ref({ spreadUserCount: 0, orderCount: 0, totalBrokerage: 0, extractBrokerage: 0 })
const cfg = reactive({ brokerageFuncStatus: true, storeBrokerageRatio: 10, storeBrokerageTwo: 5, brokerageBindind: 1, userExtractMinPrice: 10 })
const list = ref([])
const cols = [
  { title: '昵称', dataIndex: 'nickname' },
  { title: '手机号', dataIndex: 'phone' },
  { title: '下级人数', dataIndex: 'spreadCount' },
  { title: '佣金余额', dataIndex: 'brokeragePrice' }
]

async function saveConfig() {
  await setRetailConfig(cfg)
  message.success('分销配置已保存')
}
onMounted(async () => {
  const [s, c, l] = await Promise.all([getRetailStatistics(), getRetailConfig(), getRetailList({ page: 1, size: 50 })])
  if (s) stats.value = s
  if (c) Object.assign(cfg, c)
  list.value = l?.items || []
})
</script>
