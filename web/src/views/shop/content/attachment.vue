<template>
  <a-card :bordered="false" title="素材附件管理">
    <template #extra>
      <a-upload :show-upload-list="false" accept="image/*" :custom-request="handleUpload">
        <a-button type="primary">
          <template #icon><UploadOutlined /></template>
          上传图片
        </a-button>
      </a-upload>
    </template>
    <a-table :data-source="list" :columns="cols" row-key="id" :pagination="false">
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'preview'">
          <a-image :width="44" :height="44" :src="record.attDir" />
        </template>
        <template v-else-if="column.key === 'action'">
          <a-popconfirm title="确定删除？" @confirm="remove(record.id)"><a-button type="link" danger size="small">删除</a-button></a-popconfirm>
        </template>
      </template>
    </a-table>
  </a-card>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { UploadOutlined } from '@ant-design/icons-vue'
import { getAttachmentList, deleteAttachments, uploadAdminImage } from '@/api/shop/content'

const list = ref([])
const cols = [
  { title: '预览', key: 'preview', width: 80 },
  { title: '名称', dataIndex: 'name' },
  { title: '路径', dataIndex: 'attDir' },
  { title: '大小(B)', dataIndex: 'attSize', width: 100 },
  { title: '操作', key: 'action', width: 100 }
]

async function loadData() { list.value = (await getAttachmentList({ page: 1, size: 50 }))?.items || [] }
async function handleUpload({ file }) {
  const fd = new FormData()
  fd.append('multipart', file)
  await uploadAdminImage(fd)
  message.success('上传成功')
  loadData()
}
async function remove(id) { await deleteAttachments(id); message.success('已删除'); loadData() }
onMounted(loadData)
</script>
