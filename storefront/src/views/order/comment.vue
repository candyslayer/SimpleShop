<template>
  <div class="page-container">
    <div class="card-box" style="max-width: 600px; margin: 0 auto;">
      <h3>发表商品评价</h3>
      <a-form :model="form" layout="vertical">
        <a-form-item label="商品评分"><a-rate v-model:value="form.productScore" /></a-form-item>
        <a-form-item label="服务评分"><a-rate v-model:value="form.serviceScore" /></a-form-item>
        <a-form-item label="评价内容" required>
          <a-textarea v-model:value="form.comment" :rows="4" placeholder="分享您的购物体验" />
        </a-form-item>
        <a-form-item label="上传晒图">
          <a-upload
            v-model:file-list="picList"
            list-type="picture-card"
            accept="image/*"
            :max-count="5"
            :custom-request="handleUpload"
            @remove="handleRemove"
          >
            <div v-if="picList.length < 5">
              <LoadingOutlined v-if="uploading" />
              <PlusOutlined v-else />
              <div style="margin-top: 8px">晒图</div>
            </div>
          </a-upload>
        </a-form-item>
        <a-button type="primary" danger block @click="submit">提交评价</a-button>
      </a-form>
    </div>
  </div>
</template>

<script setup>
import { ref, reactive } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { PlusOutlined, LoadingOutlined } from '@ant-design/icons-vue'
import { commentOrder, uploadFrontImage } from '@/api/front'

const route = useRoute()
const router = useRouter()
const uploading = ref(false)
const picList = ref([])
const form = reactive({ orderNo: route.params.id, productScore: 5, serviceScore: 5, comment: '', pics: '' })

async function handleUpload({ file, onSuccess, onError }) {
  uploading.value = true
  try {
    const fd = new FormData()
    fd.append('multipart', file)
    const res = await uploadFrontImage(fd)
    if (res?.url) {
      const next = [...picList.value.filter(i => i.status === 'done'), { uid: file.uid, name: file.name, status: 'done', url: res.url }]
      picList.value = next
      form.pics = next.map(i => i.url).join(',')
      onSuccess?.(res)
    }
  } catch (e) {
    onError?.(e)
  } finally {
    uploading.value = false
  }
}

function handleRemove(file) {
  const next = picList.value.filter(i => i.uid !== file.uid)
  picList.value = next
  form.pics = next.map(i => i.url).join(',')
}

async function submit() {
  if (!form.comment.trim()) return message.warning('请输入评价内容')
  await commentOrder(form)
  message.success('评价成功')
  router.replace('/order/list?type=4')
}
</script>
