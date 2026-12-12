<template>
  <div class="page-container">
    <div class="card-box">
      <a-tabs v-model:activeKey="tab" @change="loadTab">
        <a-tab-pane key="balance" tab="我的账户与充值">
          <a-statistic title="当前余额 (元)" :value="balance.nowMoney || 0" :precision="2" style="margin-bottom: 16px;" />
          <a-space wrap>
            <a-input-number v-model:value="rechargeAmount" :min="1" :precision="2" placeholder="充值金额" />
            <a-button type="primary" danger @click="doRecharge">立即充值</a-button>
          </a-space>
        </a-tab-pane>

        <a-tab-pane key="integral" tab="积分明细">
          <a-list :data-source="integrals">
            <template #renderItem="{ item }">
              <a-list-item>
                <a-list-item-meta :title="item.title" :description="item.mark" />
                <span>{{ item.pm === 1 ? '+' : '-' }}{{ item.number }}</span>
              </a-list-item>
            </template>
          </a-list>
        </a-tab-pane>

        <a-tab-pane key="vip" tab="会员等级">
          <a-list :data-source="levels">
            <template #renderItem="{ item }">
              <a-list-item>
                <a-list-item-meta :title="`${item.name} (LV.${item.grade})`" :description="`所需经验: ${item.experience} · 折扣: ${item.discount}%`" />
              </a-list-item>
            </template>
          </a-list>
        </a-tab-pane>
      </a-tabs>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { message } from 'ant-design-vue'
import { getUserBalance, rechargeBalance, getIntegralList, getUserLevels } from '@/api/front'

const route = useRoute()
const tab = ref(route.query.tab || 'balance')
const balance = ref({ nowMoney: 0 })
const rechargeAmount = ref(100)
const integrals = ref([])
const levels = ref([])

async function loadTab() {
  if (tab.value === 'balance') {
    balance.value = (await getUserBalance().catch(() => ({ nowMoney: 0 }))) || { nowMoney: 0 }
  } else if (tab.value === 'integral') {
    const res = await getIntegralList({ page: 1, size: 30 }).catch(() => ({ items: [] }))
    integrals.value = res?.items || res?.list || []
  } else {
    const res = await getUserLevels().catch(() => [])
    levels.value = Array.isArray(res) ? res : (res?.items || [])
  }
}

async function doRecharge() {
  await rechargeBalance({ price: rechargeAmount.value, from: 'h5' })
  message.success('充值成功')
  loadTab()
}

onMounted(loadTab)
</script>
