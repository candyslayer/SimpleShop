<template>
  <div class="inventory-management">
    <!-- 筛选卡片 -->
    <a-card :bordered="false" class="search-card">
      <a-form layout="inline" :model="queryParam">
        <a-form-item label="物料查询">
          <a-input
            v-model:value="queryParam.search"
            placeholder="物料名称 / SKU 编码"
            allow-clear
            style="width: 240px"
            @pressEnter="handleSearch"
          />
        </a-form-item>
        <a-form-item>
          <a-space>
            <a-button type="primary" @click="handleSearch">
              <template #icon><SearchOutlined /></template>
              查询
            </a-button>
            <a-button @click="handleReset">
              <template #icon><ReloadOutlined /></template>
              重置
            </a-button>
          </a-space>
        </a-form-item>
      </a-form>
    </a-card>

    <!-- 表格与操作栏 -->
    <a-card :bordered="false" style="margin-top: 16px;">
      <div class="table-operations">
        <a-button
          v-permission="'inventory:create'"
          type="primary"
          @click="handleOpenModal(null)"
        >
          <template #icon><PlusOutlined /></template>
          新增库存物料
        </a-button>
      </div>

      <a-table
        :columns="columns"
        :data-source="inventoryList"
        :loading="loading"
        :pagination="pagination"
        row-key="id"
        @change="handleTableChange"
      >
        <template #bodyCell="{ column, record }">
          <template v-if="column.key === 'sku'">
            <a-tag color="blue" style="font-family: monospace;">{{ record.sku }}</a-tag>
          </template>

          <template v-else-if="column.key === 'name'">
            <span style="font-weight: 500;">
              <AppstoreOutlined style="color: #1677ff; margin-right: 6px;" />
              {{ record.name }}
            </span>
          </template>

          <template v-else-if="column.key === 'deptId'">
            <a-tag color="cyan">{{ getDeptName(record.deptId) }}</a-tag>
          </template>

          <template v-else-if="column.key === 'quantity'">
            <a-badge
              :count="record.quantity"
              :overflow-count="99999"
              :number-style="{
                backgroundColor: record.quantity <= 10 ? '#ff4d4f' : '#52c41a'
              }"
            />
          </template>

          <template v-else-if="column.key === 'unitPrice'">
            <span style="color: #cf1322; font-weight: 600;">
              ¥{{ Number(record.unitPrice).toFixed(2) }}
            </span>
          </template>

          <template v-else-if="column.key === 'status'">
            <a-tag :color="record.status ? 'success' : 'error'">
              {{ record.status ? '在库' : '停用' }}
            </a-tag>
          </template>

          <template v-else-if="column.key === 'action'">
            <a-space>
              <a-button
                v-permission="'inventory:update'"
                type="link"
                size="small"
                @click="handleOpenModal(record)"
              >
                编辑
              </a-button>
              <a-popconfirm
                title="确定删除此库存物料吗？"
                ok-text="确认"
                cancel-text="取消"
                @confirm="handleDelete(record.id)"
              >
                <a-button
                  v-permission="'inventory:delete'"
                  type="link"
                  size="small"
                  danger
                >
                  删除
                </a-button>
              </a-popconfirm>
            </a-space>
          </template>
        </template>
      </a-table>
    </a-card>

    <!-- 新增 / 编辑物料弹窗 -->
    <a-modal
      v-model:open="modalVisible"
      :title="modalTitle"
      :confirm-loading="submitLoading"
      width="600px"
      @ok="handleSubmit"
    >
      <a-form
        ref="formRef"
        :model="formState"
        :rules="rules"
        layout="vertical"
      >
        <a-row :gutter="16">
          <a-col :span="12">
            <a-form-item label="物料 SKU 编码" name="sku">
              <a-input
                v-model:value="formState.sku"
                :disabled="!!editingId"
                placeholder="如: SKU-SRV-001"
              />
            </a-form-item>
          </a-col>
          <a-col :span="12">
            <a-form-item label="物料名称" name="name">
              <a-input v-model:value="formState.name" placeholder="请输入物料全称" />
            </a-form-item>
          </a-col>
        </a-row>

        <a-row :gutter="16">
          <a-col :span="12">
            <a-form-item label="库存数量" name="quantity">
              <a-input-number
                v-model:value="formState.quantity"
                :min="0"
                :precision="0"
                style="width: 100%"
                placeholder="件数 / 台数"
              />
            </a-form-item>
          </a-col>
          <a-col :span="12">
            <a-form-item label="单价 (元)" name="unitPrice">
              <a-input-number
                v-model:value="formState.unitPrice"
                :min="0"
                :precision="2"
                :step="0.01"
                style="width: 100%"
                placeholder="¥ 0.00"
              />
            </a-form-item>
          </a-col>
        </a-row>

        <a-form-item label="归属部门 (数据权限隔离)" name="deptId">
          <a-tree-select
            v-model:value="formState.deptId"
            :tree-data="deptTree"
            placeholder="请选择归属部门"
            :field-names="{ label: 'name', value: 'id', children: 'children' }"
            style="width: 100%"
          />
        </a-form-item>

        <a-form-item v-if="editingId" label="物料状态" name="status">
          <a-switch
            v-model:checked="formState.status"
            checked-children="在库使用"
            un-checked-children="停用废弃"
          />
        </a-form-item>
      </a-form>
    </a-modal>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import {
  SearchOutlined,
  ReloadOutlined,
  PlusOutlined,
  AppstoreOutlined
} from '@ant-design/icons-vue'
import {
  getInventoryList,
  createInventoryItem,
  updateInventoryItem,
  deleteInventoryItem
} from '@/api/inventory'
import { getDeptTree } from '@/api/dept'

const loading = ref(false)
const inventoryList = ref([])
const deptTree = ref([])

const queryParam = reactive({
  search: ''
})

const pagination = reactive({
  current: 1,
  pageSize: 10,
  total: 0,
  showTotal: (total) => `共 ${total} 件物料条目`
})

const columns = [
  { title: 'SKU 编码', dataIndex: 'sku', key: 'sku', width: 170 },
  { title: '物料名称', dataIndex: 'name', key: 'name', width: 220 },
  { title: '所属部门', dataIndex: 'deptId', key: 'deptId', width: 160 },
  { title: '库存数量', dataIndex: 'quantity', key: 'quantity', width: 120, align: 'center' },
  { title: '单价', dataIndex: 'unitPrice', key: 'unitPrice', width: 130, align: 'right' },
  { title: '状态', dataIndex: 'status', key: 'status', width: 100, align: 'center' },
  { title: '操作', key: 'action', width: 160, align: 'center' }
]

const modalVisible = ref(false)
const modalTitle = ref('新增物料')
const submitLoading = ref(false)
const editingId = ref(null)
const formRef = ref(null)

const formState = reactive({
  sku: '',
  name: '',
  quantity: 0,
  unitPrice: 0.00,
  deptId: undefined,
  status: true,
  version: 1
})

const rules = {
  sku: [{ required: true, message: '请输入物料 SKU 编码', trigger: 'blur' }],
  name: [{ required: true, message: '请输入物料名称', trigger: 'blur' }],
  quantity: [{ required: true, message: '请输入库存数量', trigger: 'blur' }],
  unitPrice: [{ required: true, message: '请输入物料单价', trigger: 'blur' }],
  deptId: [{ required: true, message: '请选择归属部门', trigger: 'change' }]
}

// 部门名称映射
const deptMap = ref({})
function fillDeptMap(nodes) {
  for (const n of nodes) {
    deptMap.value[n.id] = n.name
    if (n.children) fillDeptMap(n.children)
  }
}
const getDeptName = (id) => deptMap.value[id] || '未分配'

const fetchData = async () => {
  try {
    loading.value = true
    const res = await getInventoryList({
      page: pagination.current,
      size: pagination.pageSize,
      search: queryParam.search || undefined
    })

    if (res && res.items) {
      inventoryList.value = res.items
      pagination.total = res.total
    } else if (Array.isArray(res)) {
      inventoryList.value = res
      pagination.total = res.length
    }
  } catch (error) {
    message.error('加载库存列表失败')
  } finally {
    loading.value = false
  }
}

const loadDepartments = async () => {
  try {
    const res = await getDeptTree()
    deptTree.value = res || []
    fillDeptMap(deptTree.value)
  } catch (err) {
    console.error('加载部门树失败', err)
  }
}

const handleSearch = () => {
  pagination.current = 1
  fetchData()
}

const handleReset = () => {
  queryParam.search = ''
  pagination.current = 1
  fetchData()
}

const handleTableChange = (pag) => {
  pagination.current = pag.current
  pagination.pageSize = pag.pageSize
  fetchData()
}

const handleOpenModal = (record) => {
  modalVisible.value = true
  if (record) {
    modalTitle.value = '编辑库存物料'
    editingId.value = record.id
    formState.sku = record.sku
    formState.name = record.name
    formState.quantity = record.quantity
    formState.unitPrice = Number(record.unitPrice)
    formState.deptId = record.deptId
    formState.status = record.status
    formState.version = record.version || 1
  } else {
    modalTitle.value = '新增库存物料'
    editingId.value = null
    formState.sku = ''
    formState.name = ''
    formState.quantity = 1
    formState.unitPrice = 0.00
    formState.deptId = deptTree.value[0]?.id
    formState.status = true
    formState.version = 1
  }
}

const handleSubmit = async () => {
  try {
    await formRef.value.validate()
    submitLoading.value = true

    if (editingId.value) {
      const payload = {
        name: formState.name,
        quantity: formState.quantity,
        unitPrice: formState.unitPrice,
        deptId: formState.deptId,
        status: formState.status,
        version: formState.version
      }
      await updateInventoryItem(editingId.value, payload)
      message.success('更新库存物料成功')
    } else {
      const payload = {
        sku: formState.sku,
        name: formState.name,
        quantity: formState.quantity,
        unitPrice: formState.unitPrice,
        deptId: formState.deptId
      }
      await createInventoryItem(payload)
      message.success('创建库存物料成功')
    }

    modalVisible.value = false
    await fetchData()
  } catch (err) {
    if (err.errorFields) return
    message.error(err.message || '操作失败')
  } finally {
    submitLoading.value = false
  }
}

const handleDelete = async (id) => {
  try {
    await deleteInventoryItem(id)
    message.success('删除库存物料成功')
    await fetchData()
  } catch (error) {
    message.error(error.message || '删除库存物料失败')
  }
}

onMounted(async () => {
  await loadDepartments()
  await fetchData()
})
</script>

<style scoped>
.search-card {
  border-radius: 8px;
}

.table-operations {
  margin-bottom: 16px;
}
</style>
