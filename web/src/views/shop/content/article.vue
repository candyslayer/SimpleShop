<template>
  <a-card :bordered="false" title="文章管理">
    <template #extra>
      <a-button type="primary" @click="openModal(null)">
        <template #icon><PlusOutlined /></template>
        新增文章
      </a-button>
    </template>
    <a-table :data-source="list" :columns="cols" row-key="id" :pagination="false">
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'cover'">
          <a-image v-if="record.imageInput" :width="48" :height="36" :src="record.imageInput" style="object-fit: cover; border-radius: 4px;" />
          <span v-else style="color: #999;">无</span>
        </template>
        <template v-else-if="column.key === 'action'">
          <a-space>
            <a-button type="link" size="small" @click="openModal(record)">编辑</a-button>
            <a-popconfirm title="确定删除？" @confirm="remove(record.id)">
              <a-button type="link" danger size="small">删除</a-button>
            </a-popconfirm>
          </a-space>
        </template>
      </template>
    </a-table>

    <a-modal v-model:open="modalOpen" :title="form.id ? '编辑文章' : '新增文章'" width="920px" :confirm-loading="saving" destroy-on-close @ok="submit">
      <a-form :model="form" :label-col="{ span: 3 }" :wrapper-col="{ span: 20 }">
        <a-form-item label="标题" required><a-input v-model:value="form.title" placeholder="请输入文章标题" /></a-form-item>
        <a-form-item label="作者"><a-input v-model:value="form.author" /></a-form-item>
        <a-form-item label="封面图">
          <a-upload
            v-model:file-list="coverFileList"
            list-type="picture-card"
            accept="image/*"
            :max-count="1"
            :custom-request="handleCoverUpload"
            @remove="handleCoverRemove"
          >
            <div v-if="coverFileList.length < 1">
              <LoadingOutlined v-if="uploadingCover" />
              <PlusOutlined v-else />
              <div style="margin-top: 8px">上传封面</div>
            </div>
          </a-upload>
        </a-form-item>
        <a-form-item label="简介"><a-input v-model:value="form.synopsis" placeholder="文章摘要" /></a-form-item>
        <a-form-item label="正文" required>
          <RichEditor v-model="form.content" />
        </a-form-item>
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
import { PlusOutlined, LoadingOutlined } from '@ant-design/icons-vue'
import { getArticleList, getArticleInfo, saveArticle, deleteArticle, uploadAdminImage } from '@/api/shop/content'
import RichEditor from '@/components/RichEditor.vue'

const list = ref([])
const modalOpen = ref(false)
const saving = ref(false)
const uploadingCover = ref(false)
const coverFileList = ref([])

const form = reactive({
  id: null,
  categoryId: '00000000-0000-0000-0000-000000000000',
  title: '',
  author: 'Admin',
  imageInput: '',
  synopsis: '',
  content: '',
  sort: 0,
  isHot: false,
  isBanner: false,
  status: true
})
const cols = [
  { title: '封面', key: 'cover', width: 80 },
  { title: '标题', dataIndex: 'title' },
  { title: '作者', dataIndex: 'author', width: 120 },
  { title: '阅读量', dataIndex: 'visit', width: 100 },
  { title: '操作', key: 'action', width: 130 }
]

async function loadData() {
  list.value = (await getArticleList({ page: 1, size: 50 }))?.items || []
}

async function openModal(r) {
  Object.assign(form, {
    id: null, categoryId: '00000000-0000-0000-0000-000000000000',
    title: '', author: 'Admin', imageInput: '', synopsis: '', content: '',
    sort: 0, isHot: false, isBanner: false, status: true
  })
  coverFileList.value = []
  if (r?.id) {
    const detail = await getArticleInfo(r.id)
    if (detail) {
      Object.assign(form, detail)
      if (detail.imageInput) {
        coverFileList.value = [{ uid: '-1', name: 'cover', status: 'done', url: detail.imageInput }]
      }
    }
  }
  modalOpen.value = true
}

async function handleCoverUpload({ file, onSuccess, onError }) {
  uploadingCover.value = true
  try {
    const fd = new FormData()
    fd.append('multipart', file)
    const res = await uploadAdminImage(fd)
    if (res?.url) {
      form.imageInput = res.url
      coverFileList.value = [{ uid: file.uid, name: file.name, status: 'done', url: res.url }]
      onSuccess?.(res)
      message.success('封面上传成功')
    }
  } catch (e) {
    onError?.(e)
  } finally {
    uploadingCover.value = false
  }
}

function handleCoverRemove() {
  form.imageInput = ''
  coverFileList.value = []
}

async function submit() {
  if (!form.title?.trim()) return message.warning('请输入文章标题')
  saving.value = true
  try {
    await saveArticle(form)
    message.success('保存成功')
    modalOpen.value = false
    await loadData()
  } finally {
    saving.value = false
  }
}

async function remove(id) {
  await deleteArticle(id)
  message.success('删除成功')
  await loadData()
}

onMounted(loadData)
</script>
