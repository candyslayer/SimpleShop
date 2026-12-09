<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="loadData">
      <template #rightExtra>
        <a-button v-if="activeTab === 'store'" type="primary" @click="modalOpen = true">新增提货点</a-button>
      </template>
      <a-tab-pane key="store" tab="提货点列表">
        <a-table :data-source="stores" :columns="storeCols" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-popconfirm title="确定删除？" @confirm="removeStore(record.id)"><a-button type="link" danger size="small">删除</a-button></a-popconfirm>
            </template>
          </template>
        </a-table>
      </a-tab-pane>
      <a-tab-pane key="staff" tab="核销员">
        <a-table :data-source="staffs" :columns="staffCols" row-key="id" :pagination="false" />
      </a-tab-pane>
      <a-tab-pane key="order" tab="核销订单">
        <a-table :data-source="orders" :columns="orderCols" row-key="id" :pagination="false" />
      </a-tab-pane>
    </a-tabs>

    <a-modal v-model:open="modalOpen" title="新增提货点" @ok="submitStore">
      <a-form :model="form" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="门店名称" required><a-input v-model:value="form.name" /></a-form-item>
        <a-form-item label="联系电话"><a-input v-model:value="form.phone" /></a-form-item>
        <a-form-item label="省市区"><a-input v-model:value="form.address" /></a-form-item>
        <a-form-item label="详细地址"><a-input v-model:value="form.detailedAddress" /></a-form-item>
        <a-form-item label="营业时间"><a-input v-model:value="form.dayTime" /></a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getStoreList, saveStore, deleteStore, getStoreStaffList, getStoreOrderList } from '@/api/shop/content'

const activeTab = ref('store')
const stores = ref([])
const staffs = ref([])
const orders = ref([])
const modalOpen = ref(false)
const form = reactive({ name: '', introduction: '', phone: '', address: '', detailedAddress: '', image: '', latitude: '0', longitude: '0', dayTime: '09:00 - 21:00', isShow: true })

const storeCols = [
  { title: '门店名称', dataIndex: 'name' },
  { title: '电话', dataIndex: 'phone' },
  { title: '地址', dataIndex: 'detailedAddress' },
  { title: '营业时间', dataIndex: 'dayTime' },
  { title: '操作', key: 'action', width: 100 }
]
const staffCols = [
  { title: '核销员', dataIndex: 'staffName' },
  { title: '手机号', dataIndex: 'phone' },
  { title: '核销权限', customRender: ({ record }) => record.verifyStatus ? '开启' : '关闭' }
]
const orderCols = [
  { title: '订单号', dataIndex: 'orderNo' },
  { title: '提货人', dataIndex: 'realName' },
  { title: '核销码', dataIndex: 'verifyCode' },
  { title: '金额', dataIndex: 'payPrice' }
]

async function loadData() {
  if (activeTab.value === 'store') stores.value = (await getStoreList({ page: 1, size: 50 }))?.items || []
  else if (activeTab.value === 'staff') staffs.value = (await getStoreStaffList({ page: 1, size: 50 }))?.items || []
  else orders.value = (await getStoreOrderList({ page: 1, size: 50 }))?.items || []
}
async function submitStore() { await saveStore(form); message.success('保存成功'); modalOpen.value = false; loadData() }
async function removeStore(id) { await deleteStore(id); message.success('删除成功'); loadData() }
onMounted(loadData)
</script>
