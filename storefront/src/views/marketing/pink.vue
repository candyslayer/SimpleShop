<template>
  <div class="pink-page" v-if="!loading && detail">
    <a-breadcrumb class="breadcrumb">
      <a-breadcrumb-item><router-link to="/">首页</router-link></a-breadcrumb-item>
      <a-breadcrumb-item><router-link to="/marketing/group">超值拼团</router-link></a-breadcrumb-item>
      <a-breadcrumb-item>拼团详情</a-breadcrumb-item>
    </a-breadcrumb>

    <div class="product-summary" @click="router.push(`/marketing/group/${product.id}`)">
      <img :src="product.image || '/assets/placeholder.svg'" class="prod-img" />
      <div class="prod-info">
        <div class="prod-title">{{ product.title }}</div>
        <div class="prod-price">
          <span class="tag">{{ product.people || pink.people }}人团</span>
          <span class="price">¥{{ Number(product.price || 0).toFixed(2) }}</span>
          <span class="ot-price">¥{{ Number(product.otPrice || 0).toFixed(2) }}</span>
        </div>
      </div>
      <a-button type="link">查看商品 →</a-button>
    </div>

    <div class="status-card">
      <div class="status-title">
        <a-tag :color="statusColor">{{ statusLabel }}</a-tag>
        <span v-if="pink.status === 1" class="lack-tip">
          还差 <b>{{ pink.lackCount }}</b> 人即可拼团成功
        </span>
      </div>

      <div class="countdown-text" v-if="pink.status === 1">
        距拼团结束：<b>{{ countdownText }}</b>
      </div>

      <div class="members-grid">
        <div class="member-item" v-for="(m, idx) in members" :key="m.id || idx">
          <div class="avatar-wrap">
            <a-avatar :size="56" :src="m.avatar">{{ (m.nickname || '友').slice(0, 1) }}</a-avatar>
            <span class="leader-badge" v-if="idx === 0">团长</span>
          </div>
          <div class="member-name">{{ m.nickname || '拼团成员' }}</div>
        </div>
        <div class="member-item empty-slot" v-for="n in Math.max(0, pink.lackCount || 0)" :key="'empty-' + n">
          <div class="empty-circle">?</div>
          <div class="member-name">待邀请</div>
        </div>
      </div>

      <div class="pink-actions">
        <template v-if="pink.status === 1">
          <a-button
            v-if="!isMember"
            type="primary"
            size="large"
            :loading="buying"
            @click="handleJoin"
          >
            立即参团 (¥{{ Number(product.price || 0).toFixed(2) }})
          </a-button>
          <a-button size="large" @click="copyShareLink">邀请好友参团</a-button>
          <a-popconfirm
            v-if="isLeader"
            title="确定取消该拼团吗？"
            @confirm="handleCancel"
          >
            <a-button danger size="large" :loading="cancelling">取消拼团</a-button>
          </a-popconfirm>
        </template>
        <template v-else>
          <a-button type="primary" size="large" @click="router.push(`/marketing/group/${product.id}`)">
            重新开团
          </a-button>
          <a-button size="large" @click="router.push('/order/list')">查看我的订单</a-button>
        </template>
      </div>
    </div>
  </div>

  <div class="loading-wrap" v-else-if="loading">
    <a-spin size="large" />
  </div>
  <a-empty v-else description="拼团记录不存在">
    <a-button type="primary" @click="router.push('/marketing/group')">逛逛更多拼团</a-button>
  </a-empty>
</template>

<script setup>
import { ref, computed, onMounted, onUnmounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { getCombinationPink, buyCombination, removePink } from '@/api/front'
import { useUserStore } from '@/stores/user'

const route = useRoute()
const router = useRouter()
const userStore = useUserStore()

const loading = ref(true)
const buying = ref(false)
const cancelling = ref(false)
const detail = ref(null)
const nowMs = ref(Date.now())
let timer = null

const product = computed(() => detail.value?.productInfo || {})
const pink = computed(() => detail.value?.pinkInfo || {})
const members = computed(() => detail.value?.members || [])

const currentUserId = computed(() => userStore.userInfo?.id || userStore.userInfo?.uid || null)
const isMember = computed(() => {
  if (!currentUserId.value) return false
  return members.value.some((m) => String(m.uid) === String(currentUserId.value))
})
const isLeader = computed(() => {
  if (!currentUserId.value) return false
  return String(pink.value.uid) === String(currentUserId.value)
})

const statusLabel = computed(() => {
  if (pink.value.status === 2) return '拼团成功'
  if (pink.value.status === 3) return '拼团已取消/失败'
  return '拼团进行中'
})
const statusColor = computed(() => {
  if (pink.value.status === 2) return 'success'
  if (pink.value.status === 3) return 'default'
  return 'orange'
})

const countdownText = computed(() => {
  const stop = pink.value.stopTime ? new Date(pink.value.stopTime).getTime() : 0
  if (!stop || nowMs.value >= stop) return '00:00:00'
  const diff = Math.floor((stop - nowMs.value) / 1000)
  const h = String(Math.floor(diff / 3600)).padStart(2, '0')
  const m = String(Math.floor((diff % 3600) / 60)).padStart(2, '0')
  const s = String(diff % 60).padStart(2, '0')
  return `${h}:${m}:${s}`
})

async function fetchPink() {
  loading.value = true
  try {
    detail.value = await getCombinationPink(route.params.id)
  } catch (e) {
    detail.value = null
  } finally {
    loading.value = false
  }
}

async function handleJoin() {
  if (!userStore.token) {
    message.warning('请先登录')
    router.push({ path: '/login', query: { redirect: route.fullPath } })
    return
  }
  buying.value = true
  try {
    const cartId = await buyCombination({
      combinationId: product.value.id,
      pinkId: pink.value.id,
      cartNum: 1,
      productAttrUnique: ''
    })
    router.push({
      path: '/order/confirm',
      query: { cartIds: cartId, pinkId: pink.value.id }
    })
  } finally {
    buying.value = false
  }
}

async function handleCancel() {
  cancelling.value = true
  try {
    await removePink({ pinkId: pink.value.id, cid: product.value.id })
    message.success('已取消拼团')
    await fetchPink()
  } finally {
    cancelling.value = false
  }
}

async function copyShareLink() {
  const url = window.location.href
  try {
    await navigator.clipboard.writeText(url)
    message.success('拼团邀请链接已复制，快分享给好友吧')
  } catch {
    message.info(`请复制链接分享：${url}`)
  }
}

onMounted(() => {
  fetchPink()
  timer = setInterval(() => {
    nowMs.value = Date.now()
  }, 1000)
})

onUnmounted(() => {
  if (timer) clearInterval(timer)
})
</script>

<style scoped>
.pink-page {
  max-width: 900px;
  margin: 0 auto;
  padding: 20px 16px 48px;
}
.breadcrumb {
  margin-bottom: 16px;
}
.product-summary {
  display: flex;
  align-items: center;
  gap: 16px;
  background: #fff;
  padding: 16px 20px;
  border-radius: 12px;
  margin-bottom: 20px;
  cursor: pointer;
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.04);
}
.prod-img {
  width: 80px;
  height: 80px;
  border-radius: 8px;
  object-fit: cover;
}
.prod-info {
  flex: 1;
}
.prod-title {
  font-size: 16px;
  font-weight: 600;
  margin-bottom: 8px;
}
.prod-price {
  display: flex;
  align-items: baseline;
  gap: 8px;
}
.prod-price .tag {
  background: #fff7e6;
  color: #fa8c16;
  padding: 2px 8px;
  border-radius: 4px;
  font-size: 12px;
}
.prod-price .price {
  color: #ff4d4f;
  font-size: 20px;
  font-weight: 700;
}
.prod-price .ot-price {
  color: #999;
  text-decoration: line-through;
  font-size: 13px;
}
.status-card {
  background: #fff;
  padding: 32px 24px;
  border-radius: 12px;
  text-align: center;
  box-shadow: 0 2px 12px rgba(0, 0, 0, 0.05);
}
.status-title {
  font-size: 18px;
  margin-bottom: 12px;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 10px;
}
.lack-tip b {
  color: #ff4d4f;
  font-size: 22px;
}
.countdown-text {
  color: #666;
  margin-bottom: 24px;
}
.countdown-text b {
  color: #fa541c;
  font-family: monospace;
  font-size: 16px;
}
.members-grid {
  display: flex;
  justify-content: center;
  flex-wrap: wrap;
  gap: 24px;
  margin: 24px 0 32px;
}
.member-item {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 8px;
}
.avatar-wrap {
  position: relative;
}
.leader-badge {
  position: absolute;
  bottom: -4px;
  left: 50%;
  transform: translateX(-50%);
  background: #fa8c16;
  color: #fff;
  font-size: 10px;
  padding: 1px 6px;
  border-radius: 10px;
  white-space: nowrap;
}
.empty-circle {
  width: 56px;
  height: 56px;
  border-radius: 50%;
  border: 2px dashed #d9d9d9;
  display: flex;
  align-items: center;
  justify-content: center;
  color: #bfbfbf;
  font-size: 20px;
}
.member-name {
  font-size: 13px;
  color: #555;
  max-width: 80px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.pink-actions {
  display: flex;
  justify-content: center;
  gap: 12px;
  flex-wrap: wrap;
}
.loading-wrap {
  display: flex;
  justify-content: center;
  padding: 80px 0;
}
</style>
