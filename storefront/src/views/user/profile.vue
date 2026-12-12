<template>
  <div class="page-container">
    <div class="card-box" style="max-width: 620px; margin: 0 auto;">
      <h3>个人资料</h3>
      <a-form :model="form" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="头像">
          <div style="display: flex; align-items: center; gap: 14px;">
            <a-avatar :size="64" :src="form.avatar">{{ (form.nickname || '客').slice(0, 1) }}</a-avatar>
            <a-upload :show-upload-list="false" accept="image/*" :custom-request="handleAvatarUpload">
              <a-button :loading="uploading">更换头像</a-button>
            </a-upload>
          </div>
        </a-form-item>
        <a-form-item label="账号">{{ userStore.profile?.account }}</a-form-item>
        <a-form-item label="昵称"><a-input v-model:value="form.nickname" /></a-form-item>
        <a-form-item label="手机号">
          <span>{{ userStore.profile?.phone || '未绑定' }}</span>
          <a-button type="link" size="small" @click="bindOpen = true">{{ userStore.profile?.phone ? '更换手机号' : '立即绑定' }}</a-button>
        </a-form-item>
        <a-form-item :wrapper-col="{ offset: 6, span: 16 }">
          <a-space>
            <a-button type="primary" danger @click="save">保存修改</a-button>
            <a-button @click="handleLogout">退出登录</a-button>
          </a-space>
        </a-form-item>
      </a-form>
    </div>

    <a-modal v-model:open="bindOpen" title="绑定 / 更换手机号" @ok="submitBind">
      <a-form :model="bindForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="新手机号" required><a-input v-model:value="bindForm.phone" /></a-form-item>
        <a-form-item label="验证码" required>
          <a-input-group compact style="display: flex;">
            <a-input v-model:value="bindForm.captcha" style="flex: 1;" />
            <a-button :disabled="countdown > 0" @click="sendCode">{{ countdown > 0 ? `${countdown}s` : '获取验证码' }}</a-button>
          </a-input-group>
        </a-form-item>
      </a-form>
    </a-modal>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { updateUserProfile, uploadFrontImage, sendSmsCode, bindPhone } from '@/api/front'
import { useUserStore } from '@/stores/user'

const router = useRouter()
const userStore = useUserStore()
const uploading = ref(false)
const form = reactive({ nickname: '', avatar: '' })

const bindOpen = ref(false)
const countdown = ref(0)
const bindForm = reactive({ phone: '', captcha: '' })

async function handleAvatarUpload({ file }) {
  uploading.value = true
  try {
    const fd = new FormData()
    fd.append('multipart', file)
    const res = await uploadFrontImage(fd)
    if (res?.url) {
      form.avatar = res.url
      message.success('头像上传成功，请点击保存')
    }
  } finally {
    uploading.value = false
  }
}

async function sendCode() {
  if (!bindForm.phone) return message.warning('请输入手机号')
  await sendSmsCode(bindForm.phone)
  message.success('验证码已发送')
  countdown.value = 60
  const timer = setInterval(() => {
    countdown.value -= 1
    if (countdown.value <= 0) clearInterval(timer)
  }, 1000)
}

async function submitBind() {
  if (!bindForm.phone || !bindForm.captcha) return message.warning('请输入手机号和验证码')
  await bindPhone(bindForm)
  message.success('手机号绑定成功')
  bindOpen.value = false
  await userStore.refreshUser()
}

async function save() {
  await updateUserProfile(form)
  message.success('保存成功')
  await userStore.refreshUser()
}

async function handleLogout() {
  await userStore.logout()
  router.replace('/login')
}

onMounted(async () => {
  await userStore.refreshUser()
  form.nickname = userStore.profile?.nickname || ''
  form.avatar = userStore.profile?.avatar || ''
})
</script>
