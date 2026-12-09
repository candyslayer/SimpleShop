<template>
  <a-card :bordered="false" title="商城会员管理">
    <a-form layout="inline" style="margin-bottom: 16px;">
      <a-form-item label="关键词">
        <a-input v-model:value="query.keywords" placeholder="昵称 / 手机号 / 账号" allow-clear style="width: 220px" @pressEnter="handleSearch" />
      </a-form-item>
      <a-form-item><a-button type="primary" @click="handleSearch">查询</a-button></a-form-item>
    </a-form>

    <a-table :columns="columns" :data-source="list" :loading="loading" :pagination="pagination" row-key="id" @change="handleTableChange">
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'nowMoney'">¥{{ Number(record.nowMoney).toFixed(2) }}</template>
        <template v-else-if="column.key === 'status'">
          <a-tag :color="record.status === 1 ? 'green' : 'red'">{{ record.status === 1 ? '正常' : '禁用' }}</a-tag>
        </template>
        <template v-else-if="column.key === 'action'">
          <a-space>
            <a-button type="link" size="small" @click="openFunds(record)">积分/余额</a-button>
            <a-button type="link" size="small" @click="toggleStatus(record)">{{ record.status === 1 ? '禁用' : '启用' }}</a-button>
          </a-space>
        </template>
      </template>
    </a-table>

    <a-modal v-model:open="fundsOpen" title="调整会员积分 / 余额" @ok="submitFunds">
      <a-form :model="fundsForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="积分操作">
          <a-radio-group v-model:value="fundsForm.integralType">
            <a-radio :value="1">增加</a-radio><a-radio :value="2">减少</a-radio>
          </a-radio-group>
        </a-form-item>
        <a-form-item label="积分数值"><a-input-number v-model:value="fundsForm.integralValue" :min="0" style="width: 100%" /></a-form-item>
        <a-form-item label="余额操作">
          <a-radio-group v-model:value="fundsForm.moneyType">
            <a-radio :value="1">增加</a-radio><a-radio :value="2">减少</a-radio>
          </a-radio-group>
        </a-form-item>
        <a-form-item label="余额数值"><a-input-number v-model:value="fundsForm.moneyValue" :min="0" :precision="2" style="width: 100%" /></a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getMemberList, updateMember, operateMemberFunds } from '@/api/shop/member'

const list = ref([])
const loading = ref(false)
const fundsOpen = ref(false)
const query = reactive({ keywords: '' })
const pagination = reactive({ current: 1, pageSize: 20, total: 0 })
const fundsForm = reactive({ uid: null, integralType: 1, integralValue: 0, moneyType: 1, moneyValue: 0 })

const columns = [
  { title: '账号', dataIndex: 'account', key: 'account' },
  { title: '昵称', dataIndex: 'nickname', key: 'nickname' },
  { title: '手机号', dataIndex: 'phone', key: 'phone' },
  { title: '余额', key: 'nowMoney', width: 100 },
  { title: '积分', dataIndex: 'integral', key: 'integral', width: 90 },
  { title: '等级', dataIndex: 'level', key: 'level', width: 80 },
  { title: '状态', key: 'status', width: 80 },
  { title: '操作', key: 'action', width: 150 }
]

async function loadData() {
  loading.value = true
  try {
    const res = await getMemberList({ keywords: query.keywords || undefined, page: pagination.current, size: pagination.pageSize })
    list.value = res?.items || []
    pagination.total = res?.total || 0
  } finally { loading.value = false }
}
const handleSearch = () => { pagination.current = 1; loadData() }
const handleTableChange = (p) => { pagination.current = p.current; loadData() }

function openFunds(r) {
  Object.assign(fundsForm, { uid: r.id, integralType: 1, integralValue: 0, moneyType: 1, moneyValue: 0 })
  fundsOpen.value = true
}
async function submitFunds() {
  await operateMemberFunds(fundsForm)
  message.success('资金调整成功')
  fundsOpen.value = false
  loadData()
}
async function toggleStatus(r) {
  await updateMember(r.id, { status: r.status === 1 ? 0 : 1 })
  message.success('状态已更新')
  loadData()
}
onMounted(loadData)
</script>
