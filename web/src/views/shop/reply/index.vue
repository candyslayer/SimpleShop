<template>
  <a-card :bordered="false" title="商品评论管理">
    <a-form layout="inline" style="margin-bottom: 16px;">
      <a-form-item label="评价状态">
        <a-select v-model:value="query.isReply" allow-clear placeholder="全部" style="width: 130px" @change="handleSearch">
          <a-select-option :value="1">已回复</a-select-option>
          <a-select-option :value="0">未回复</a-select-option>
        </a-select>
      </a-form-item>
      <a-form-item label="商品">
        <a-select
          v-model:value="query.productId"
          allow-clear
          show-search
          option-filter-prop="label"
          placeholder="选择商品"
          style="width: 220px"
          :options="productOptions"
          @change="handleSearch"
        />
      </a-form-item>
      <a-form-item label="用户名称">
        <a-input v-model:value="query.nickname" placeholder="请输入用户名称" allow-clear style="width: 180px" @pressEnter="handleSearch" />
      </a-form-item>
      <a-form-item>
        <a-space>
          <a-button type="primary" @click="handleSearch">搜索</a-button>
          <a-button @click="handleReset">重置</a-button>
          <a-button type="primary" ghost @click="openAdd">添加虚拟评论</a-button>
        </a-space>
      </a-form-item>
    </a-form>

    <a-table :columns="columns" :data-source="list" :loading="loading" :pagination="pagination" row-key="id" @change="handleTableChange">
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'product'">
          <span>{{ productMap.get(record.productId) || record.productName || record.productId || '-' }}</span>
        </template>
        <template v-else-if="column.key === 'score'">
          商品 {{ record.productScore }} 星 / 服务 {{ record.serviceScore }} 星
        </template>
        <template v-else-if="column.key === 'comment'">
          <div>{{ record.comment || '-' }}</div>
          <a-space v-if="parsePics(record.pics).length" style="margin-top: 6px;">
            <a-image v-for="(img, idx) in parsePics(record.pics)" :key="idx" :width="36" :height="36" :src="img" style="object-fit: cover; border-radius: 4px;" />
          </a-space>
        </template>
        <template v-else-if="column.key === 'createdAt'">
          {{ record.createdAt ? String(record.createdAt).slice(0, 19).replace('T', ' ') : '-' }}
        </template>
        <template v-else-if="column.key === 'action'">
          <a-space>
            <a-button type="link" size="small" @click="openReply(record)">回复</a-button>
            <a-popconfirm title="确定删除该评论吗？" @confirm="handleDelete(record.id)">
              <a-button type="link" size="small" danger>删除</a-button>
            </a-popconfirm>
          </a-space>
        </template>
      </template>
    </a-table>

    <a-modal v-model:open="replyOpen" title="商家回复" @ok="submitReply">
      <a-textarea v-model:value="replyForm.merchantReplyContent" :rows="4" placeholder="请输入回复内容" />
    </a-modal>

    <a-modal v-model:open="addOpen" title="添加虚拟评论" width="600px" @ok="submitAdd">
      <a-form :model="addForm" :label-col="{ span: 5 }" :wrapper-col="{ span: 18 }">
        <a-form-item label="选择商品" required>
          <a-select
            v-model:value="addForm.productId"
            show-search
            option-filter-prop="label"
            placeholder="请选择商品"
            :options="productOptions"
          />
        </a-form-item>
        <a-form-item label="用户名称" required>
          <a-input v-model:value="addForm.nickname" placeholder="请输入虚拟用户昵称" />
        </a-form-item>
        <a-form-item label="商品评分">
          <a-rate v-model:value="addForm.productScore" />
        </a-form-item>
        <a-form-item label="服务评分">
          <a-rate v-model:value="addForm.serviceScore" />
        </a-form-item>
        <a-form-item label="评价内容" required>
          <a-textarea v-model:value="addForm.comment" :rows="3" placeholder="请输入评价内容" />
        </a-form-item>
        <a-form-item label="评价图片">
          <a-upload
            v-model:file-list="picList"
            list-type="picture-card"
            accept="image/*"
            :max-count="5"
            :custom-request="handlePicUpload"
            @remove="handlePicRemove"
          >
            <div v-if="picList.length < 5">
              <LoadingOutlined v-if="uploadingPic" />
              <PlusOutlined v-else />
              <div style="margin-top: 8px">上传图片</div>
            </div>
          </a-upload>
        </a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { PlusOutlined, LoadingOutlined } from '@ant-design/icons-vue'
import { getReplyList, saveReply, commentReply, deleteReply, getProductList } from '@/api/shop/product'
import { uploadAdminImage } from '@/api/shop/content'

const list = ref([])
const productOptions = ref([])
const productMap = ref(new Map())
const loading = ref(false)
const replyOpen = ref(false)
const addOpen = ref(false)
const uploadingPic = ref(false)
const picList = ref([])

const query = reactive({ isReply: undefined, productId: undefined, nickname: '' })
const pagination = reactive({ current: 1, pageSize: 20, total: 0 })
const replyForm = reactive({ id: null, merchantReplyContent: '' })
const addForm = reactive({ productId: undefined, nickname: '', productScore: 5, serviceScore: 5, comment: '', pics: '' })

const columns = [
  { title: '商品', key: 'product', width: 180 },
  { title: '用户', dataIndex: 'nickname', key: 'nickname', width: 110 },
  { title: '评分', key: 'score', width: 170 },
  { title: '评价内容', key: 'comment' },
  { title: '商家回复', dataIndex: 'merchantReplyContent', key: 'merchantReplyContent', width: 180 },
  { title: '评价时间', key: 'createdAt', width: 165 },
  { title: '操作', key: 'action', width: 130 }
]

function parsePics(pics) {
  if (!pics) return []
  if (Array.isArray(pics)) return pics.filter(Boolean)
  try {
    const parsed = JSON.parse(pics)
    if (Array.isArray(parsed)) return parsed.filter(Boolean)
  } catch {
    return String(pics).split(',').map(s => s.trim()).filter(Boolean)
  }
  return []
}

async function loadProducts() {
  const res = await getProductList({ type: 1, page: 1, size: 200 }).catch(() => ({ items: [] }))
  const items = res?.items || []
  productOptions.value = items.map(p => ({ label: p.storeName, value: p.id }))
  productMap.value = new Map(items.map(p => [p.id, p.storeName]))
}

async function loadData() {
  loading.value = true
  try {
    const res = await getReplyList({
      isReply: query.isReply,
      productId: query.productId,
      nickname: query.nickname || undefined,
      page: pagination.current,
      size: pagination.pageSize
    })
    list.value = res?.items || []
    pagination.total = res?.total || 0
  } finally {
    loading.value = false
  }
}

const handleSearch = () => { pagination.current = 1; loadData() }
const handleReset = () => { query.isReply = undefined; query.productId = undefined; query.nickname = ''; handleSearch() }
const handleTableChange = (p) => { pagination.current = p.current; loadData() }

function openReply(r) {
  replyForm.id = r.id
  replyForm.merchantReplyContent = r.merchantReplyContent || ''
  replyOpen.value = true
}

async function submitReply() {
  await commentReply(replyForm)
  message.success('回复成功')
  replyOpen.value = false
  loadData()
}

function openAdd() {
  Object.assign(addForm, { productId: undefined, nickname: '', productScore: 5, serviceScore: 5, comment: '', pics: '' })
  picList.value = []
  addOpen.value = true
}

async function handlePicUpload({ file, onSuccess, onError }) {
  uploadingPic.value = true
  try {
    const fd = new FormData()
    fd.append('multipart', file)
    const res = await uploadAdminImage(fd)
    if (res?.url) {
      const next = [...picList.value.filter(i => i.status === 'done'), { uid: file.uid, name: file.name, status: 'done', url: res.url }]
      picList.value = next
      addForm.pics = next.map(i => i.url).join(',')
      onSuccess?.(res)
    }
  } catch (e) {
    onError?.(e)
  } finally {
    uploadingPic.value = false
  }
}

function handlePicRemove(file) {
  const next = picList.value.filter(i => i.uid !== file.uid)
  picList.value = next
  addForm.pics = next.map(i => i.url).join(',')
}

async function submitAdd() {
  if (!addForm.productId || !addForm.nickname || !addForm.comment) {
    return message.warning('请填写商品、用户名称和评价内容')
  }
  await saveReply(addForm)
  message.success('添加虚拟评论成功')
  addOpen.value = false
  loadData()
}

async function handleDelete(id) {
  await deleteReply(id)
  message.success('已删除')
  loadData()
}

onMounted(async () => {
  await loadProducts()
  await loadData()
})
</script>
