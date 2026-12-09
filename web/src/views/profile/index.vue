<template>
  <div class="profile-page">
    <a-row :gutter="[20, 20]">
      <!-- 左侧头像与账号概览 -->
      <a-col :xs="24" :md="9" :lg="8">
        <a-card :bordered="false" class="profile-card">
          <div class="avatar-section">
            <a-avatar
              :size="104"
              :src="formState.avatar || undefined"
              class="profile-avatar"
            >
              {{ formState.nickname ? formState.nickname.charAt(0) : 'A' }}
            </a-avatar>

            <h2 class="profile-name">{{ formState.nickname || formState.username || '用户' }}</h2>
            <p class="profile-username">@{{ formState.username || userStore.username }}</p>

            <a-upload
              name="file"
              :show-upload-list="false"
              accept="image/png,image/jpeg,image/webp,image/gif"
              :before-upload="beforeAvatarUpload"
              :custom-request="handleAvatarUpload"
            >
              <a-button type="primary" :loading="uploading" ghost>
                <template #icon><UploadOutlined /></template>
                {{ uploading ? '上传中...' : '更换头像' }}
              </a-button>
            </a-upload>
            <div class="avatar-tip">支持 JPG、PNG、WebP、GIF 格式，大小不超过 2MB</div>
          </div>

          <a-divider />

          <a-descriptions :column="1" size="small" class="profile-meta">
            <a-descriptions-item label="用户名">
              {{ formState.username || '-' }}
            </a-descriptions-item>
            <a-descriptions-item label="当前租户">
              {{ tenantStore.currentTenant.name }} ({{ tenantStore.currentTenantCode }})
            </a-descriptions-item>
            <a-descriptions-item label="角色">
              <a-space wrap>
                <a-tag v-for="role in userStore.userRoles" :key="role" color="blue">
                  {{ role }}
                </a-tag>
                <span v-if="!userStore.userRoles.length">-</span>
              </a-space>
            </a-descriptions-item>
          </a-descriptions>
        </a-card>
      </a-col>

      <!-- 右侧基本资料与修改密码 -->
      <a-col :xs="24" :md="15" :lg="16">
        <a-card :bordered="false" class="profile-card">
          <a-tabs v-model:activeKey="activeTab">
            <a-tab-pane key="basic" tab="基本资料">
              <a-spin :spinning="loading">
                <a-form
                  ref="formRef"
                  :model="formState"
                  :rules="rules"
                  layout="vertical"
                  class="profile-form"
                  @finish="handleSave"
                >
                  <a-form-item label="用户名" name="username">
                    <a-input v-model:value="formState.username" disabled />
                  </a-form-item>

                  <a-form-item label="姓名 / 昵称" name="nickname">
                    <a-input
                      v-model:value="formState.nickname"
                      placeholder="请输入您的姓名或昵称"
                      :maxlength="100"
                      allow-clear
                    />
                  </a-form-item>

                  <a-form-item label="手机号" name="mobile">
                    <a-input
                      v-model:value="formState.mobile"
                      placeholder="请输入手机号"
                      :maxlength="32"
                      allow-clear
                    />
                  </a-form-item>

                  <a-form-item label="邮箱" name="email">
                    <a-input v-model:value="formState.email" placeholder="请输入邮箱地址" :maxlength="254" allow-clear />
                  </a-form-item>

                  <a-form-item label="性别" name="gender">
                    <a-radio-group v-model:value="formState.gender">
                      <a-radio :value="0">保密</a-radio>
                      <a-radio :value="1">男</a-radio>
                      <a-radio :value="2">女</a-radio>
                    </a-radio-group>
                  </a-form-item>

                  <a-form-item class="form-actions">
                    <a-space>
                      <a-button type="primary" html-type="submit" :loading="saving">
                        保存修改
                      </a-button>
                      <a-button @click="loadProfile">重置</a-button>
                    </a-space>
                  </a-form-item>
                </a-form>
              </a-spin>
            </a-tab-pane>

            <a-tab-pane key="password" tab="修改密码">
              <a-form
                ref="passwordFormRef"
                :model="passwordForm"
                :rules="passwordRules"
                layout="vertical"
                class="profile-form"
                @finish="handleChangePassword"
              >
                <a-form-item label="当前密码" name="oldPassword">
                  <a-input-password
                    v-model:value="passwordForm.oldPassword"
                    placeholder="请输入当前密码"
                    autocomplete="current-password"
                  />
                </a-form-item>

                <a-form-item label="新密码" name="newPassword">
                  <a-input-password
                    v-model:value="passwordForm.newPassword"
                    placeholder="请输入新密码（12-256 位字符）"
                    autocomplete="new-password"
                  />
                </a-form-item>

                <a-form-item label="确认新密码" name="confirmPassword">
                  <a-input-password
                    v-model:value="passwordForm.confirmPassword"
                    placeholder="请再次输入新密码"
                    autocomplete="new-password"
                  />
                </a-form-item>

                <a-form-item class="form-actions">
                  <a-space>
                    <a-button type="primary" html-type="submit" :loading="changingPassword">
                      确认修改密码
                    </a-button>
                    <a-button @click="resetPasswordForm">清空</a-button>
                  </a-space>
                </a-form-item>
              </a-form>
            </a-tab-pane>
          </a-tabs>
        </a-card>
      </a-col>
    </a-row>
  </div>
</template>

<script setup>
import { reactive, ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { UploadOutlined } from '@ant-design/icons-vue'
import { getProfile, updateProfile, uploadAvatar, changePassword } from '@/api/auth'
import { useUserStore } from '@/stores/user'
import { useTenantStore } from '@/stores/tenant'

const router = useRouter()
const userStore = useUserStore()
const tenantStore = useTenantStore()

const activeTab = ref('basic')
const formRef = ref()
const passwordFormRef = ref()
const loading = ref(false)
const saving = ref(false)
const uploading = ref(false)
const changingPassword = ref(false)

const formState = reactive({
  username: '',
  nickname: '',
  mobile: '',
  email: '',
  avatar: '',
  gender: 0,
  version: 1
})

const rules = {
  nickname: [
    { required: true, message: '请输入姓名或昵称', trigger: 'blur' },
    { max: 100, message: '姓名或昵称长度不能超过 100 个字符', trigger: 'blur' }
  ],
  mobile: [
    {
      pattern: /^$|^[0-9+\-\s()]{5,32}$/,
      message: '请输入有效的手机号',
      trigger: 'blur'
    }
  ],
  email: [
    { type: 'email', message: '请输入有效的邮箱地址', trigger: 'blur' },
    { max: 254, message: '邮箱长度不能超过 254 个字符', trigger: 'blur' }
  ]
}

const applyProfile = (profile) => {
  if (!profile) return
  formState.username = profile.username || ''
  formState.nickname = profile.nickname || ''
  formState.mobile = profile.mobile || ''
  formState.email = profile.email || ''
  formState.avatar = profile.avatar || ''
  formState.gender = profile.gender ?? 0
  formState.version = profile.version ?? 1
  userStore.setProfileInfo(profile)
}

const loadProfile = async () => {
  loading.value = true
  try {
    const profile = await getProfile()
    applyProfile(profile)
  } finally {
    loading.value = false
  }
}

const beforeAvatarUpload = (file) => {
  const allowedTypes = ['image/jpeg', 'image/png', 'image/webp', 'image/gif']
  if (!allowedTypes.includes(file.type)) {
    message.error('仅支持 JPG、PNG、WebP、GIF 格式的图片')
    return false
  }
  if (file.size > 2 * 1024 * 1024) {
    message.error('头像文件大小不能超过 2MB')
    return false
  }
  return true
}

const handleAvatarUpload = async ({ file, onSuccess, onError }) => {
  uploading.value = true
  try {
    const res = await uploadAvatar(file)
    formState.avatar = res.avatarUrl
    formState.version = res.version
    userStore.setProfileInfo({
      avatar: res.avatarUrl,
      version: res.version
    })
    message.success('头像上传成功')
    onSuccess?.(res)
  } catch (err) {
    onError?.(err)
  } finally {
    uploading.value = false
  }
}

const handleSave = async () => {
  saving.value = true
  try {
    const updated = await updateProfile({
      nickname: formState.nickname.trim(),
      mobile: formState.mobile ? formState.mobile.trim() : null,
      email: formState.email ? formState.email.trim() : null,
      gender: formState.gender,
      version: formState.version
    })
    applyProfile(updated)
    message.success('个人资料保存成功')
  } finally {
    saving.value = false
  }
}

const passwordForm = reactive({
  oldPassword: '',
  newPassword: '',
  confirmPassword: ''
})

const validateConfirmPassword = async (_rule, value) => {
  if (!value) {
    return Promise.reject('请再次输入新密码')
  }
  if (value !== passwordForm.newPassword) {
    return Promise.reject('两次输入的新密码不一致')
  }
  return Promise.resolve()
}

const passwordRules = {
  oldPassword: [
    { required: true, message: '请输入当前密码', trigger: 'blur' }
  ],
  newPassword: [
    { required: true, message: '请输入新密码', trigger: 'blur' },
    { min: 12, max: 256, message: '新密码长度需为 12 到 256 个字符', trigger: 'blur' }
  ],
  confirmPassword: [
    { required: true, validator: validateConfirmPassword, trigger: 'blur' }
  ]
}

const resetPasswordForm = () => {
  passwordForm.oldPassword = ''
  passwordForm.newPassword = ''
  passwordForm.confirmPassword = ''
  passwordFormRef.value?.clearValidate()
}

const handleChangePassword = async () => {
  changingPassword.value = true
  try {
    await changePassword({
      oldPassword: passwordForm.oldPassword,
      newPassword: passwordForm.newPassword
    })
    message.success('密码修改成功，请重新登录')
    userStore.logout()
    router.push('/login')
  } finally {
    changingPassword.value = false
  }
}

onMounted(() => {
  loadProfile()
})
</script>

<style scoped>
.profile-page {
  padding: 4px 0;
}

.profile-card {
  border-radius: 8px;
}

.avatar-section {
  display: flex;
  flex-direction: column;
  align-items: center;
  text-align: center;
  padding: 12px 0 4px;
}

.profile-avatar {
  background-color: #1677ff;
  font-size: 36px;
  margin-bottom: 16px;
}

.profile-name {
  margin: 0 0 4px;
  font-size: 20px;
  font-weight: 600;
  color: var(--text-color, #1f2937);
}

.profile-username {
  margin: 0 0 16px;
  font-size: 13px;
  color: var(--text-secondary, #8c8c8c);
}

.avatar-tip {
  margin-top: 10px;
  font-size: 12px;
  color: var(--text-secondary, #8c8c8c);
}

.profile-form {
  max-width: 520px;
}

.form-actions {
  margin-top: 8px;
  margin-bottom: 0;
}
</style>
