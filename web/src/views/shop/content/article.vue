<template>
  <a-card :bordered="false" title="文章管理">
    <template #extra><a-button type="primary" @click="openModal(null)">新增文章</a-button></template>
    <a-table :data-source="list" :columns="cols" row-key="id" :pagination="false">
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'action'">
          <a-space>
            <a-button type="link" size="small" @click="openModal(record)">编辑</a-button>
            <a-popconfirm title="确定删除？" @confirm="remove(record.id)"><a-button type="link" danger size="small">删除</a-button></a-popconfirm>
          </a-space>
        </template>
      </template>
    </a-table>
    <a-modal v-model:open="modalOpen" :title="form.id ? '编辑文章' : '新增文章'" width="640px" @ok="submit">
      <a-form :model="form" :label-col="{ span: 5 }" :wrapper-col="{ span: 18 }">
        <a-form-item label="标题" required><a-input v-model:value="form.title" /></a-form-item>
        <a-form-item label="作者"><a-input v-model:value="form.author" /></a-form-item>
        <a-form-item label="封面图"><a-input v-model:value="form.imageInput" /></a-form-item>
        <a-form-item label="简介"><a-input v-model:value="form.synopsis" /></a-form-item>
        <a-form-item label="正文"><a-textarea v-model:value="form.content" :rows="4" /></a-form-item>
        <a-form-item label="属性">
          <a-space>
            <a-checkbox v-model:checked="form.isHot">热门</a-checkbox>
            <a-checkbox v-model:checked="form.isBanner">轮播</a-checkbox>
            <a-checkbox v-model:checked="form.status">发布</a-checkbox>
          </a-space>
        </a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getArticleList, saveArticle, deleteArticle } from '@/api/shop/content'

const list = ref([])
const modalOpen = ref(false)
const form = reactive({ id: null, categoryId: '00000000-0000-0000-0000-000000000000', title: '', author: 'Admin', imageInput: '', synopsis: '', content: '', sort: 0, isHot: false, isBanner: false, status: true })
const cols = [
  { title: '标题', dataIndex: 'title' },
  { title: '作者', dataIndex: 'author', width: 120 },
  { title: '阅读量', dataIndex: 'visit', width: 100 },
  { title: '操作', key: 'action', width: 130 }
]

async function loadData() { list.value = (await getArticleList({ page: 1, size: 50 }))?.items || [] }
function openModal(r) {
  Object.assign(form, r ? { ...r, content: r.content || '' } : { id: null, categoryId: '00000000-0000-0000-0000-000000000000', title: '', author: 'Admin', imageInput: '', synopsis: '', content: '', sort: 0, isHot: false, isBanner: false, status: true })
  modalOpen.value = true
}
async function submit() { await saveArticle(form); message.success('保存成功'); modalOpen.value = false; loadData() }
async function remove(id) { await deleteArticle(id); message.success('删除成功'); loadData() }
onMounted(loadData)
</script>
