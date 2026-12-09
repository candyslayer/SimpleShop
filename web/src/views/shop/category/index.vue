<template>
  <a-card :bordered="false" title="商品分类管理">
    <template #extra>
      <a-button type="primary" @click="openModal(null)">新增分类</a-button>
    </template>
    <a-table :columns="columns" :data-source="tree" :loading="loading" children-column-name="child" row-key="id" :pagination="false">
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'action'">
          <a-space>
            <a-button type="link" size="small" @click="openModal({ parentId: record.id })">新增子分类</a-button>
            <a-button type="link" size="small" @click="openModal(record)">编辑</a-button>
            <a-popconfirm title="确定删除该分类吗？" @confirm="handleDelete(record.id)">
              <a-button type="link" size="small" danger>删除</a-button>
            </a-popconfirm>
          </a-space>
        </template>
      </template>
    </a-table>

    <a-modal v-model:open="modalOpen" :title="form.id ? '编辑分类' : '新增分类'" @ok="handleSave">
      <a-form :model="form" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="分类名称" required><a-input v-model:value="form.name" /></a-form-item>
        <a-form-item label="上级分类">
          <a-tree-select v-model:value="form.pid" :tree-data="tree" :field-names="{ label: 'name', value: 'id', children: 'child' }" allow-clear placeholder="顶级分类" />
        </a-form-item>
        <a-form-item label="图标/URL"><a-input v-model:value="form.url" /></a-form-item>
        <a-form-item label="排序"><a-input-number v-model:value="form.sort" :min="0" style="width: 100%" /></a-form-item>
        <a-form-item label="状态"><a-switch v-model:checked="form.status" /></a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getCategoryTree, saveCategory, updateCategory, deleteCategory } from '@/api/shop/product'

const tree = ref([])
const loading = ref(false)
const modalOpen = ref(false)
const form = reactive({ id: null, pid: undefined, name: '', type: 1, url: '', sort: 0, status: true })

const columns = [
  { title: '分类名称', dataIndex: 'name', key: 'name' },
  { title: '排序', dataIndex: 'sort', key: 'sort', width: 100 },
  { title: '操作', key: 'action', width: 220 }
]

async function loadData() {
  loading.value = true
  try {
    tree.value = (await getCategoryTree({ type: 1 })) || []
  } finally {
    loading.value = false
  }
}

function openModal(record) {
  Object.assign(form, { id: null, pid: undefined, name: '', type: 1, url: '', sort: 0, status: true })
  if (record) {
    form.id = record.id || null
    form.pid = record.parentId || undefined
    form.name = record.name || ''
    form.url = record.url || ''
    form.sort = record.sort || 0
  }
  modalOpen.value = true
}

async function handleSave() {
  if (!form.name) return message.warning('请输入分类名称')
  if (form.id) await updateCategory(form)
  else await saveCategory(form)
  message.success('保存成功')
  modalOpen.value = false
  loadData()
}

async function handleDelete(id) {
  await deleteCategory(id)
  message.success('删除成功')
  loadData()
}

onMounted(loadData)
</script>
