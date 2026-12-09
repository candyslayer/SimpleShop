<template>
  <a-card :bordered="false" title="商品评论管理">
    <a-table :columns="columns" :data-source="list" :loading="loading" :pagination="pagination" row-key="id" @change="handleTableChange">
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'score'">商品 {{ record.productScore }} 星 / 服务 {{ record.serviceScore }} 星</template>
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
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getReplyList, commentReply, deleteReply } from '@/api/shop/product'

const list = ref([])
const loading = ref(false)
const replyOpen = ref(false)
const pagination = reactive({ current: 1, pageSize: 20, total: 0 })
const replyForm = reactive({ id: null, merchantReplyContent: '' })

const columns = [
  { title: '用户', dataIndex: 'nickname', key: 'nickname', width: 120 },
  { title: '评分', key: 'score', width: 180 },
  { title: '评价内容', dataIndex: 'comment', key: 'comment' },
  { title: '商家回复', dataIndex: 'merchantReplyContent', key: 'merchantReplyContent' },
  { title: '操作', key: 'action', width: 130 }
]

async function loadData() {
  loading.value = true
  try {
    const res = await getReplyList({ page: pagination.current, size: pagination.pageSize })
    list.value = res?.items || []
    pagination.total = res?.total || 0
  } finally { loading.value = false }
}
const handleTableChange = (p) => { pagination.current = p.current; loadData() }
function openReply(r) { replyForm.id = r.id; replyForm.merchantReplyContent = r.merchantReplyContent || ''; replyOpen.value = true }
async function submitReply() {
  await commentReply(replyForm)
  message.success('回复成功')
  replyOpen.value = false
  loadData()
}
async function handleDelete(id) { await deleteReply(id); message.success('已删除'); loadData() }
onMounted(loadData)
</script>
