<template>
  <div class="page-container">
    <div class="card-box login-card">
      <h2 style="text-align: center; margin-bottom: 18px;">SimpleShop 商城</h2>
      <a-tabs v-model:activeKey="mode" centered>
        <a-tab-pane key="account" tab="账号密码登录">
          <a-form :model="accForm" layout="vertical">
            <a-form-item label="账号 / 手机号" required>
              <a-input v-model:value="accForm.account" size="large" placeholder="请输入账号或手机号" />
            </a-form-item>
            <a-form-item label="密码" required>
              <a-input-password v-model:value="accForm.password" size="large" placeholder="请输入密码" @pressEnter="submitAccount" />
            </a-form-item>
            <a-button type="primary" danger size="large" block :loading="loading" @click="submitAccount">登录</a-button>
          </a-form>
        </a-tab-pane>

        <a-tab-pane key="mobile" tab="验证码登录">
          <a-form :model="mobForm" layout="vertical">
            <a-form-item label="手机号" required>
              <a-input v-model:value="mobForm.phone" size="large" placeholder="请输入手机号" />
            </a-form-item>
            <a-form-item label="验证码" required>
              <a-input-group compact style="display: flex;">
                <a-input v-model:value="mobForm.captcha" size="large" placeholder="请输入验证码" style="flex: 1;" />
                <a-button size="large" :disabled="countdown > 0" @click="sendCode(mobForm.phone)">
                  {{ countdown > 0 ? `${countdown}s` : '获取验证码' }}
                </a-button>
              </a-input-group>
            </a-form-item>
            <a-button type="primary" danger size="large" block :loading="loading" @click="submitMobile">登录 / 注册</a-button>
          </a-form>
        </a-tab-pane>

        <a-tab-pane key="reset" tab="重置密码">
          <a-form :model="resetForm" layout="vertical">
            <a-form-item label="手机号" required>
              <a-input v-model:value="resetForm.account" size="large" placeholder="请输入注册手机号" />
            </a-form-item>
            <a-form-item label="验证码" required>
              <a-input-group compact style="display: flex;">
                <a-input v-model:value="resetForm.captcha" size="large" placeholder="请输入验证码" style="flex: 1;" />
                <a-button size="large" :disabled="countdown > 0" @click="sendCode(resetForm.account)">
                  {{ countdown > 0 ? `${countdown}s` : '获取验证码' }}
                </a-button>
              </a-input-group>
            </a-form-item>
            <a-form-item label="新密码" required>
              <a-input-password v-model:value="resetForm.password" size="large" placeholder="请输入新密码" />
            </a-form-item>
            <a-button type="primary" danger size="large" block :loading="loading" @click="submitReset">确认重置</a-button>
          </a-form>
        </a-tab-pane>
      </a-tabs>

      <a-divider plain>其他方式</a-divider>
      <a-button block size="large" @click="handleWechatLogin">
        <WechatOutlined style="color: #07c160;" /> 微信授权登录
      </a-button>
    </div>
  </div>
</template>

<script setup>
import { ref, reactive } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { WechatOutlined } from '@ant-design/icons-vue'
import { sendSmsCode, resetPassword, getWechatAuthUrl } from '@/api/front'
import { useUserStore } from '@/stores/user'

const route = useRoute()
const router = useRouter()
const userStore = useUserStore()

const mode = ref('account')
const loading = ref(false)
const countdown = ref(0)
const accForm = reactive({ account: '', password: '' })
const mobForm = reactive({ phone: '', captcha: '' })
const resetForm = reactive({ account: '', captcha: '', password: '' })

async function sendCode(phone) {
  if (!phone) return message.warning('请输入手机号')
  await sendSmsCode(phone)
  message.success('验证码已发送')
  countdown.value = 60
  const timer = setInterval(() => {
    countdown.value -= 1
    if (countdown.value <= 0) clearInterval(timer)
  }, 1000)
}

async function submitAccount() {
  if (!accForm.account || !accForm.password) return message.warning('请输入账号和密码')
  loading.value = true
  try {
    await userStore.loginByPassword(accForm)
    message.success('登录成功')
    router.replace(route.query.redirect || '/user')
  } finally {
    loading.value = false
  }
}

async function submitMobile() {
  if (!mobForm.phone || !mobForm.captcha) return message.warning('请输入手机号和验证码')
  loading.value = true
  try {
    await userStore.loginByMobile(mobForm)
    message.success('登录成功')
    router.replace(route.query.redirect || '/user')
  } finally {
    loading.value = false
  }
}

async function submitReset() {
  if (!resetForm.account || !resetForm.captcha || !resetForm.password) {
    return message.warning('请填写完整重置信息')
  }
  loading.value = true
  try {
    await resetPassword(resetForm)
    message.success('密码重置成功，请登录')
    mode.value = 'account'
  } finally {
    loading.value = false
  }
}

async function handleWechatLogin() {
  const res = await getWechatAuthUrl(location.href).catch(() => null)
  const url = res?.url || res
  if (typeof url === 'string' && url.startsWith('http')) {
    location.href = url
  } else {
    message.info('当前环境未配置公众号网页授权，请使用账号或手机号登录')
  }
}
</script>

<style scoped>
.login-card {
  max-width: 440px;
  margin: 36px auto;
  padding: 28px 24px;
}
</style>
