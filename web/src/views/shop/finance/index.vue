<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="loadData">
      <a-tab-pane key="extract" tab="提现申请">
        <a-table :data-source="extracts" :columns="extractCols" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'status'">
              <a-tag :color="record.status === 1 ? 'green' : record.status === -1 ? 'red' : 'orange'">
                {{ record.status === 1 ? '已通过' : record.status === -1 ? '已拒绝' : '审核中' }}
              </a-tag>
            </template>
            <template v-else-if="column.key === 'action'">
              <a-space v-if="record.status === 0">
                <a-button type="link" size="small" @click="auditExtract(record.id, 1)">通过</a-button>
                <a-button type="link" size="small" danger @click="auditExtract(record.id, -1)">拒绝</a-button>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>
      <a-tab-pane key="recharge" tab="充值记录">
        <a-table :data-source="recharges" :columns="rechargeCols" row-key="id" :pagination="false" />
      </a-tab-pane>
      <a-tab-pane key="monitor" tab="资金监控">
        <a-table :data-source="bills" :columns="billCols" row-key="id" :pagination="false" />
      </a-tab-pane>
    </a-tabs>
  </a-card>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getExtractApplyList, updateExtractApply, getRechargeLogList, getFundsMonitorList } from '@/api/shop/member'

const activeTab = ref('extract')
const extracts = ref([])
const recharges = ref([])
const bills = ref([])

const extractCols = [
  { title: '姓名', dataIndex: 'realName' },
  { title: '方式', dataIndex: 'extractType' },
  { title: '金额', dataIndex: 'extractPrice' },
  { title: '状态', key: 'status' },
  { title: '操作', key: 'action', width: 150 }
]
const rechargeCols = [
  { title: '充值单号', dataIndex: 'orderId' },
  { title: '充值金额', dataIndex: 'price' },
  { title: '赠送金额', dataIndex: 'givePrice' },
  { title: '渠道', dataIndex: 'rechargeType' }
]
const billCols = [
  { title: '标题', dataIndex: 'title' },
  { title: '分类', dataIndex: 'category' },
  { title: '金额', dataIndex: 'number' },
  { title: '结余', dataIndex: 'balance' },
  { title: '备注', dataIndex: 'mark' }
]

async function loadData() {
  if (activeTab.value === 'extract') extracts.value = (await getExtractApplyList({ page: 1, size: 50 }))?.items || []
  else if (activeTab.value === 'recharge') recharges.value = (await getRechargeLogList({ page: 1, size: 50 }))?.items || []
  else bills.value = (await getFundsMonitorList({ page: 1, size: 50 }))?.items || []
}
async function auditExtract(id, status) {
  await updateExtractApply({ id, status, failMsg: status === -1 ? '审核未通过' : '' })
  message.success('处理成功')
  loadData()
}
onMounted(loadData)
</script>
