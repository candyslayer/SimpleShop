<template>
  <a-card :bordered="false" title="商品分类管理">
    <template #extra>
      <a-button type="primary" @click="openModal(null)">新增分类</a-button>
    </template>

    <a-form layout="inline" style="margin-bottom: 16px;">
      <a-form-item label="分类状态">
        <a-select v-model:value="query.status" allow-clear placeholder="全部" style="width: 140px" @change="loadData">
          <a-select-option :value="true">显示</a-select-option>
          <a-select-option :value="false">不显示</a-select-option>
        </a-select>
      </a-form-item>
      <a-form-item label="分类名称">
        <a-input v-model:value="query.name" placeholder="请输入分类名称" allow-clear style="width: 200px" @pressEnter="loadData" />
      </a-form-item>
      <a-form-item>
        <a-space>
          <a-button type="primary" @click="loadData">查询</a-button>
          <a-button @click="handleReset">重置</a-button>
        </a-space>
      </a-form-item>
    </a-form>

    <a-table :columns="columns" :data-source="filteredTree" :loading="loading" children-column-name="child" row-key="id" :pagination="false">
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'extra'">
          <a-image v-if="record.extra || record.url" :width="36" :height="36" :src="record.extra || record.url" style="object-fit: cover; border-radius: 4px;" />
          <span v-else>-</span>
        </template>
        <template v-else-if="column.key === 'status'">
          <a-switch :checked="record.status" checked-children="显示" un-checked-children="隐藏" @change="val => toggleStatus(record, val)" />
        </template>
        <template v-else-if="column.key === 'action'">
          <a-space>
            <a-button v-if="!record.parentId" type="link" size="small" @click="openModal({ parentId: record.id })">新增子分类</a-button>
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
        <a-form-item label="分类图标">
          <a-upload
            v-model:file-list="iconList"
            list-type="picture-card"
            accept="image/*"
            :max-count="1"
            :custom-request="handleIconUpload"
            @remove="handleIconRemove"
          >
            <div v-if="iconList.length < 1">
              <LoadingOutlined v-if="uploading" />
              <PlusOutlined v-else />
              <div style="margin-top: 8px">上传图标</div>
            </div>
          </a-upload>
        </a-form-item>
        <a-form-item label="图标/URL"><a-input v-model:value="form.extra" placeholder="图片地址或图标路径" /></a-form-item>
        <a-form-item label="排序"><a-input-number v-model:value="form.sort" :min="0" style="width: 100%" /></a-form-item>
        <a-form-item label="状态"><a-switch v-model:checked="form.status" /></a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { PlusOutlined, LoadingOutlined } from '@ant-design/icons-vue'
import { getCategoryTree, saveCategory, updateCategory, deleteCategory } from '@/api/shop/product'
import { uploadAdminImage } from '@/api/shop/content'

const tree = ref([])
const loading = ref(false)
const modalOpen = ref(false)
const uploading = ref(false)
const iconList = ref([])
const query = reactive({ status: undefined, name: '' })
const form = reactive({ id: null, pid: undefined, name: '', type: 1, url: '', extra: '', sort: 0, status: true })

const columns = [
  { title: '分类名称', dataIndex: 'name', key: 'name' },
  { title: '分类图标', key: 'extra', width: 100 },
  { title: '排序', dataIndex: 'sort', key: 'sort', width: 100 },
  { title: '状态', key: 'status', width: 100 },
  { title: '操作', key: 'action', width: 220 }
]

function filterNodes(nodes, keyword) {
  if (!keyword) return nodes
  const kw = keyword.toLowerCase()
  return nodes.reduce((acc, node) => {
    const matched = (node.name || '').toLowerCase().includes(kw)
    const children = Array.isArray(node.child) ? filterNodes(node.child, keyword) : []
    if (matched || children.length) {
      acc.push({ ...node, child: children.length ? children : node.child })
    }
    return acc
  }, [])
}

const filteredTree = computed(() => filterNodes(tree.value, query.name.trim()))

async function loadData() {
  loading.value = true
  try {
    tree.value = (await getCategoryTree({ type: 1, status: query.status })) || []
  } finally {
    loading.value = false
  }
}

function handleReset() {
  query.status = undefined
  query.name = ''
  loadData()
}

function openModal(record) {
  Object.assign(form, { id: null, pid: undefined, name: '', type: 1, url: '', extra: '', sort: 0, status: true })
  iconList.value = []
  if (record) {
    form.id = record.id || null
    form.pid = record.parentId || undefined
    form.name = record.name || ''
    form.url = record.url || ''
    form.extra = record.extra || record.url || ''
    form.sort = record.sort ?? 0
    form.status = record.status ?? true
    if (form.extra) {
      iconList.value = [{ uid: '-1', name: 'icon', status: 'done', url: form.extra }]
    }
  }
  modalOpen.value = true
}

async function handleIconUpload({ file, onSuccess, onError }) {
  uploading.value = true
  try {
    const fd = new FormData()
    fd.append('multipart', file)
    const res = await uploadAdminImage(fd)
    if (res?.url) {
      form.extra = res.url
      form.url = res.url
      iconList.value = [{ uid: file.uid, name: file.name, status: 'done', url: res.url }]
      onSuccess?.(res)
    }
  } catch (e) {
    onError?.(e)
  } finally {
    uploading.value = false
  }
}

function handleIconRemove() {
  form.extra = ''
  form.url = ''
  iconList.value = []
}

async function toggleStatus(record, checked) {
  await updateCategory({
    id: record.id,
    pid: record.parentId || undefined,
    name: record.name,
    type: record.type ?? 1,
    url: record.url || '',
    extra: record.extra || '',
    sort: record.sort ?? 0,
    status: checked
  })
  message.success('状态已更新')
  loadData()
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
