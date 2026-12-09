<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="handleTabChange">
      <template #rightExtra>
        <a-button v-if="activeTab === 'store'" type="primary" @click="openStoreModal(null)">添加提货点</a-button>
        <a-button v-else-if="activeTab === 'staff'" type="primary" @click="openStaffModal(null)">添加核销员</a-button>
      </template>

      <!-- 1. 提货点列表 (对齐 CRMEB deliveryAddress/index.vue + addPoint.vue) -->
      <a-tab-pane key="store" tab="提货点列表">
        <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 12px; flex-wrap: wrap; gap: 12px">
          <a-radio-group v-model:value="storeStatus" button-style="solid" @change="searchStores">
            <a-radio-button :value="1">显示中的提货点 ({{ storeCount.showCount }})</a-radio-button>
            <a-radio-button :value="0">隐藏中的提货点 ({{ storeCount.hideCount }})</a-radio-button>
            <a-radio-button :value="2">回收站的提货点 ({{ storeCount.delCount }})</a-radio-button>
          </a-radio-group>
          <a-input-search v-model:value="storeKeywords" placeholder="请输入提货点名称/电话" style="width: 260px" allow-clear @search="searchStores" />
        </div>

        <a-table
          :data-source="stores"
          :columns="storeCols"
          :loading="loading"
          row-key="id"
          :pagination="storePag"
          @change="handleStoreTableChange"
        >
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'image'">
              <a-image v-if="record.image" :src="record.image" :width="40" :height="40" style="object-fit: cover; border-radius: 4px" />
              <span v-else style="color: #bfbfbf">无</span>
            </template>
            <template v-else-if="column.key === 'isShow'">
              <a-switch
                :checked="record.isShow"
                :disabled="storeStatus === 2"
                checked-children="显示"
                un-checked-children="隐藏"
                @change="(val) => toggleStoreShow(record, val)"
              />
            </template>
            <template v-else-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openStoreModal(record)">编辑</a-button>
                <a-popconfirm v-if="storeStatus !== 2" title="确定移入回收站吗？" @confirm="removeStore(record.id)">
                  <a-button type="link" danger size="small">删除</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>

      <!-- 2. 核销员 (对齐 CRMEB collateUser/index.vue + addClerk.vue) -->
      <a-tab-pane key="staff" tab="核销员">
        <div style="margin-bottom: 14px">
          <a-space>
            <span>提货点名称：</span>
            <a-select
              v-model:value="staffStoreFilter"
              placeholder="全部提货点"
              style="width: 240px"
              allow-clear
              :options="storeOptions"
              @change="searchStaffs"
            />
          </a-space>
        </div>

        <a-table
          :data-source="staffs"
          :columns="staffCols"
          :loading="loading"
          row-key="id"
          :pagination="staffPag"
          @change="handleStaffTableChange"
        >
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'storeName'">
              <span>{{ storeNameMap.get(record.storeId) || record.storeId }}</span>
            </template>
            <template v-else-if="column.key === 'status'">
              <a-switch
                :checked="record.status"
                checked-children="开启"
                un-checked-children="关闭"
                @change="(val) => toggleStaffStatus(record, val)"
              />
            </template>
            <template v-else-if="column.key === 'verifyStatus'">
              <a-tag :color="record.verifyStatus ? 'green' : 'default'">{{ record.verifyStatus ? '有权限' : '无权限' }}</a-tag>
            </template>
            <template v-else-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openStaffModal(record)">编辑</a-button>
                <a-popconfirm title="确定删除该核销员？" @confirm="removeStaff(record.id)">
                  <a-button type="link" danger size="small">删除</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>

      <!-- 3. 核销订单 (对齐 CRMEB collateOrder/index.vue) -->
      <a-tab-pane key="order" tab="核销订单">
        <div style="margin-bottom: 14px">
          <a-input-search v-model:value="orderKeywords" placeholder="请输入订单号或核销码" style="width: 280px" allow-clear @search="searchOrders" />
        </div>
        <a-table
          :data-source="orders"
          :columns="orderCols"
          :loading="loading"
          row-key="id"
          :pagination="orderPag"
          @change="handleOrderTableChange"
        />
      </a-tab-pane>
    </a-tabs>

    <!-- 添加/修改提货点弹窗 -->
    <a-modal v-model:open="storeModal" :title="storeForm.id ? '修改提货点' : '添加提货点'" width="700px" :confirm-loading="saving" @ok="submitStore">
      <a-form :model="storeForm" :label-col="{ span: 5 }" :wrapper-col="{ span: 17 }">
        <a-form-item label="提货点名称" required>
          <a-input v-model:value="storeForm.name" :maxlength="40" placeholder="请输入提货点名称" />
        </a-form-item>
        <a-form-item label="提货点简介">
          <a-input v-model:value="storeForm.introduction" :maxlength="100" placeholder="请输入提货点简介" />
        </a-form-item>
        <a-form-item label="联系电话" required>
          <a-input v-model:value="storeForm.phone" placeholder="请输入提货点手机号" />
        </a-form-item>
        <a-form-item label="提货点地址" required>
          <a-cascader
            v-if="cityTree.length > 0"
            v-model:value="addressCascader"
            :options="cityTree"
            :field-names="{ label: 'name', value: 'name', children: 'child' }"
            placeholder="请选择省/市/区"
            style="width: 100%"
            @change="onAddressCascaderChange"
          />
          <a-input v-else v-model:value="storeForm.address" placeholder="请输入省市区，如: 陕西省,西安市,雁塔区" />
        </a-form-item>
        <a-form-item label="详细地址" required>
          <a-input v-model:value="storeForm.detailedAddress" placeholder="请输入详细地址" />
        </a-form-item>
        <a-form-item label="营业时间">
          <a-time-range-picker v-model:value="timeRange" value-format="HH:mm:ss" style="width: 100%" @change="onTimeRangeChange" />
        </a-form-item>
        <a-form-item label="提货点Logo" required>
          <a-space align="center" :size="12">
            <a-upload :show-upload-list="false" accept="image/*" :custom-request="handleUploadLogo">
              <a-tooltip :title="storeForm.image ? '重新上传' : '上传图片'">
                <a-button :loading="uploading" shape="circle">
                  <template #icon><UploadOutlined /></template>
                </a-button>
              </a-tooltip>
            </a-upload>
            <a-image v-if="storeForm.image" :src="storeForm.image" :width="44" :height="44" style="object-fit: cover; border-radius: 4px" />
            <span class="upload-path">{{ storeForm.image || '暂未上传图片' }}</span>
          </a-space>
        </a-form-item>
        <a-form-item label="经纬度">
          <a-space>
            <a-input v-model:value="storeForm.latitude" placeholder="纬度" style="width: 160px" />
            <a-input v-model:value="storeForm.longitude" placeholder="经度" style="width: 160px" />
          </a-space>
        </a-form-item>
      </a-form>
    </a-modal>

    <!-- 添加/修改核销员弹窗 -->
    <a-modal v-model:open="staffModal" :title="staffForm.id ? '修改核销员' : '添加核销员'" :confirm-loading="saving" @ok="submitStaff">
      <a-form :model="staffForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="所属提货点" required>
          <a-select v-model:value="staffForm.storeId" placeholder="请选择提货点" :options="storeOptions" />
        </a-form-item>
        <a-form-item label="核销员名称" required>
          <a-input v-model:value="staffForm.staffName" placeholder="请输入核销员名称" />
        </a-form-item>
        <a-form-item label="账号 / 头像标识">
          <a-input v-model:value="staffForm.avatar" placeholder="请输入关联账号" />
        </a-form-item>
        <a-form-item label="手机号码">
          <a-input v-model:value="staffForm.phone" placeholder="请输入手机号码" />
        </a-form-item>
        <a-form-item label="核销权限">
          <a-switch v-model:checked="staffForm.verifyStatus" checked-children="开启" un-checked-children="关闭" />
        </a-form-item>
        <a-form-item label="启用状态">
          <a-switch v-model:checked="staffForm.status" checked-children="开启" un-checked-children="关闭" />
        </a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { UploadOutlined } from '@ant-design/icons-vue'
import {
  getStoreList, saveStore, deleteStore, updateStoreStatus, getStoreCount,
  getStoreStaffList, saveStoreStaff, deleteStoreStaff, updateStoreStaffStatus,
  getStoreOrderList, getCityTree, uploadAdminImage
} from '@/api/shop/content'

const activeTab = ref('store')
const loading = ref(false)
const saving = ref(false)
const uploading = ref(false)

const storeStatus = ref(1)
const storeKeywords = ref('')
const storeCount = reactive({ showCount: 0, hideCount: 0, delCount: 0 })
const stores = ref([])
const storePag = reactive({ current: 1, pageSize: 20, total: 0 })
const allStores = ref([])

const staffStoreFilter = ref(undefined)
const staffs = ref([])
const staffPag = reactive({ current: 1, pageSize: 20, total: 0 })

const orderKeywords = ref('')
const orders = ref([])
const orderPag = reactive({ current: 1, pageSize: 20, total: 0 })

const cityTree = ref([])
const addressCascader = ref([])
const timeRange = ref(['09:00:00', '21:00:00'])

const storeModal = ref(false)
const storeForm = reactive({
  id: null,
  name: '',
  introduction: '',
  phone: '',
  address: '',
  detailedAddress: '',
  image: '',
  latitude: '0',
  longitude: '0',
  dayTime: '09:00:00 - 21:00:00',
  isShow: true
})

const staffModal = ref(false)
const staffForm = reactive({
  id: null,
  userId: '00000000-0000-0000-0000-000000000000',
  storeId: undefined,
  staffName: '',
  phone: '',
  avatar: '',
  verifyStatus: true,
  status: true
})

const storeOptions = computed(() => allStores.value.map((s) => ({ label: s.name, value: s.id })))
const storeNameMap = computed(() => new Map(allStores.value.map((s) => [s.id, s.name])))

const storeCols = [
  { title: '提货点图片', key: 'image', width: 100 },
  { title: '提货点名称', dataIndex: 'name', width: 160 },
  { title: '提货点电话', dataIndex: 'phone', width: 130 },
  { title: '地址', dataIndex: 'detailedAddress', ellipsis: true },
  { title: '营业时间', dataIndex: 'dayTime', width: 180 },
  { title: '是否显示', key: 'isShow', width: 100 },
  { title: '操作', key: 'action', width: 130 }
]

const staffCols = [
  { title: '核销员名称', dataIndex: 'staffName', width: 150 },
  { title: '账号', dataIndex: 'avatar', width: 140 },
  { title: '手机号码', dataIndex: 'phone', width: 130 },
  { title: '所属提货点', key: 'storeName', width: 180 },
  { title: '核销权限', key: 'verifyStatus', width: 100 },
  { title: '状态', key: 'status', width: 100 },
  { title: '操作', key: 'action', width: 130 }
]

const orderCols = [
  { title: '订单号', dataIndex: 'orderNo', width: 200 },
  { title: '提货人', dataIndex: 'realName', width: 130 },
  { title: '联系电话', dataIndex: 'userPhone', width: 130 },
  { title: '核销码', dataIndex: 'verifyCode', width: 140 },
  { title: '支付金额', dataIndex: 'payPrice', width: 110 },
  { title: '下单时间', dataIndex: 'createdAt', width: 180 }
]

async function loadStoreCounts() {
  try {
    const c = await getStoreCount()
    if (c) Object.assign(storeCount, c)
  } catch {
    // ignore
  }
}

async function loadAllStoresForSelect() {
  try {
    const res = await getStoreList({ status: 1, page: 1, size: 100 })
    allStores.value = res?.items || []
  } catch {
    // ignore
  }
}

async function loadData() {
  loading.value = true
  try {
    if (activeTab.value === 'store') {
      const [res] = await Promise.all([
        getStoreList({ status: storeStatus.value, keywords: storeKeywords.value || undefined, page: storePag.current, size: storePag.pageSize }),
        loadStoreCounts()
      ])
      stores.value = res?.items || []
      storePag.total = res?.total || 0
    } else if (activeTab.value === 'staff') {
      await loadAllStoresForSelect()
      const res = await getStoreStaffList({ storeId: staffStoreFilter.value || undefined, page: staffPag.current, size: staffPag.pageSize })
      staffs.value = res?.items || []
      staffPag.total = res?.total || 0
    } else {
      const res = await getStoreOrderList({ keywords: orderKeywords.value || undefined, page: orderPag.current, size: orderPag.pageSize })
      orders.value = res?.items || []
      orderPag.total = res?.total || 0
    }
  } finally {
    loading.value = false
  }
}

function handleTabChange() {
  loadData()
}

function searchStores() {
  storePag.current = 1
  loadData()
}

function searchStaffs() {
  staffPag.current = 1
  loadData()
}

function searchOrders() {
  orderPag.current = 1
  loadData()
}

function handleStoreTableChange(pag) {
  storePag.current = pag.current
  storePag.pageSize = pag.pageSize
  loadData()
}

function handleStaffTableChange(pag) {
  staffPag.current = pag.current
  staffPag.pageSize = pag.pageSize
  loadData()
}

function handleOrderTableChange(pag) {
  orderPag.current = pag.current
  orderPag.pageSize = pag.pageSize
  loadData()
}

async function ensureCityTree() {
  if (cityTree.value.length > 0) return
  try {
    cityTree.value = (await getCityTree()) || []
  } catch {
    cityTree.value = []
  }
}

function onAddressCascaderChange(val) {
  storeForm.address = Array.isArray(val) ? val.join(',') : ''
}

function onTimeRangeChange(val) {
  storeForm.dayTime = Array.isArray(val) && val.length === 2 ? `${val[0]} - ${val[1]}` : ''
}

async function openStoreModal(record) {
  await ensureCityTree()
  if (record) {
    Object.assign(storeForm, { ...record })
    addressCascader.value = record.address ? record.address.split(',').filter(Boolean) : []
    const parts = (record.dayTime || '').split(/\s*-\s*/)
    timeRange.value = parts.length === 2 ? parts : ['09:00:00', '21:00:00']
  } else {
    Object.assign(storeForm, {
      id: null,
      name: '',
      introduction: '',
      phone: '',
      address: '',
      detailedAddress: '',
      image: '',
      latitude: '0',
      longitude: '0',
      dayTime: '09:00:00 - 21:00:00',
      isShow: true
    })
    addressCascader.value = []
    timeRange.value = ['09:00:00', '21:00:00']
  }
  storeModal.value = true
}

async function handleUploadLogo({ file, onSuccess, onError }) {
  uploading.value = true
  try {
    const fd = new FormData()
    fd.append('multipart', file)
    const res = await uploadAdminImage(fd)
    storeForm.image = res?.url || ''
    message.success('上传成功')
    onSuccess?.(res)
  } catch (err) {
    onError?.(err)
  } finally {
    uploading.value = false
  }
}

async function toggleStoreShow(record, val) {
  await updateStoreStatus(record.id, val)
  record.isShow = val
  message.success(val ? '已显示' : '已隐藏')
  await loadData()
}

async function submitStore() {
  if (!storeForm.name?.trim() || !storeForm.phone?.trim() || !storeForm.detailedAddress?.trim()) {
    return message.warning('请填写提货点名称、联系电话和详细地址')
  }
  saving.value = true
  try {
    await saveStore({ ...storeForm, name: storeForm.name.trim() })
    message.success('保存成功')
    storeModal.value = false
    await loadData()
  } finally {
    saving.value = false
  }
}

async function removeStore(id) {
  await deleteStore(id)
  message.success('已移入回收站')
  await loadData()
}

async function openStaffModal(record) {
  await loadAllStoresForSelect()
  if (record) {
    Object.assign(staffForm, { ...record })
  } else {
    Object.assign(staffForm, {
      id: null,
      userId: '00000000-0000-0000-0000-000000000000',
      storeId: staffStoreFilter.value || allStores.value[0]?.id,
      staffName: '',
      phone: '',
      avatar: '',
      verifyStatus: true,
      status: true
    })
  }
  staffModal.value = true
}

async function toggleStaffStatus(record, val) {
  await updateStoreStaffStatus(record.id, val)
  record.status = val
  message.success(val ? '已开启' : '已关闭')
}

async function submitStaff() {
  if (!staffForm.storeId || !staffForm.staffName?.trim()) {
    return message.warning('请选择所属提货点并填写核销员名称')
  }
  saving.value = true
  try {
    await saveStoreStaff({ ...staffForm, staffName: staffForm.staffName.trim() })
    message.success('保存成功')
    staffModal.value = false
    await loadData()
  } finally {
    saving.value = false
  }
}

async function removeStaff(id) {
  await deleteStoreStaff(id)
  message.success('删除成功')
  await loadData()
}

onMounted(loadData)
</script>

<style scoped>
.upload-path {
  color: #595959;
  font-size: 13px;
  word-break: break-all;
}
</style>
