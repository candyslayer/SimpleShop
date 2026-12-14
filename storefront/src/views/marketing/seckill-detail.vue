<template>
  <div class="seckill-detail-page" v-if="!loading && detail">
    <a-breadcrumb class="breadcrumb">
      <a-breadcrumb-item><router-link to="/">首页</router-link></a-breadcrumb-item>
      <a-breadcrumb-item><router-link to="/marketing/seckill">限时秒杀</router-link></a-breadcrumb-item>
      <a-breadcrumb-item>{{ info.title }}</a-breadcrumb-item>
    </a-breadcrumb>

    <div class="detail-card">
      <div class="gallery-col">
        <div class="main-img-wrap">
          <img :src="activeImage || info.image || '/assets/placeholder.svg'" :alt="info.title" />
          <span class="badge-seckill">限时秒杀</span>
        </div>
        <div class="thumbs" v-if="images.length > 1">
          <div
            v-for="(img, idx) in images"
            :key="idx"
            class="thumb-item"
            :class="{ active: activeImage === img }"
            @click="activeImage = img"
          >
            <img :src="img || '/assets/placeholder.svg'" />
          </div>
        </div>
      </div>

      <div class="info-col">
        <div class="countdown-banner" :class="{ ended: countdownText === '已结束' }">
          <span class="banner-label">⚡ 限时秒杀</span>
          <span class="banner-timer">{{ countdownLabel }} {{ countdownText }}</span>
        </div>

        <h1 class="title">{{ info.title }}</h1>
        <p class="subtitle" v-if="info.info">{{ info.info }}</p>

        <div class="price-box">
          <div class="price-row">
            <span class="label">秒杀价</span>
            <span class="currency">¥</span>
            <span class="price">{{ Number(info.price || 0).toFixed(2) }}</span>
            <span class="ot-price">原价 ¥{{ Number(info.otPrice || 0).toFixed(2) }}</span>
          </div>
          <div class="meta-row">
            <span>已抢 {{ info.sales || 0 }} 件</span>
            <span>剩余库存 {{ info.stock || 0 }} 件</span>
            <span v-if="info.num > 0">单次限购 {{ info.num }} 件</span>
          </div>
        </div>

        <div class="qty-row">
          <span class="label">购买数量</span>
          <a-input-number
            v-model:value="cartNum"
            :min="1"
            :max="maxBuy"
            :disabled="!canBuy"
          />
          <span class="stock-tip" v-if="info.stock <= 0">已售罄</span>
        </div>

        <div class="actions">
          <a-button
            type="primary"
            danger
            size="large"
            class="buy-btn"
            :loading="buying"
            :disabled="!canBuy"
            @click="handleBuy"
          >
            {{ buyButtonText }}
          </a-button>
          <a-button size="large" @click="router.push(`/goods/${info.productId}`)">
            查看普通商品
          </a-button>
        </div>
      </div>
    </div>

    <div class="desc-card">
      <div class="desc-header">商品详情</div>
      <div class="desc-body" v-if="detail.description" v-html="detail.description"></div>
      <a-empty v-else description="暂无图文详情" />
    </div>
  </div>

  <div class="loading-wrap" v-else-if="loading">
    <a-spin size="large" />
  </div>
  <a-empty v-else description="秒杀商品不存在或已下架">
    <a-button type="primary" @click="router.push('/marketing/seckill')">返回秒杀列表</a-button>
  </a-empty>
</template>

<script setup>
import { ref, computed, onMounted, onUnmounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { getSeckillDetail, buySeckill } from '@/api/front'
import { useUserStore } from '@/stores/user'

const route = useRoute()
const router = useRouter()
const userStore = useUserStore()

const loading = ref(true)
const buying = ref(false)
const detail = ref(null)
const activeImage = ref('')
const cartNum = ref(1)
const nowMs = ref(Date.now())
let timer = null

const info = computed(() => detail.value?.productInfo || {})
const images = computed(() => {
  const sliders = detail.value?.sliderImages || []
  if (sliders.length) return sliders
  return info.value.image ? [info.value.image] : ['/assets/placeholder.svg']
})

const startMs = computed(() => (info.value.startTime ? new Date(info.value.startTime).getTime() : 0))
const stopMs = computed(() => (info.value.stopTime ? new Date(info.value.stopTime).getTime() : 0))

const isNotStarted = computed(() => startMs.value > 0 && nowMs.value < startMs.value)
const isEnded = computed(() => stopMs.value > 0 && nowMs.value >= stopMs.value)

const countdownLabel = computed(() => {
  if (isNotStarted.value) return '距开始'
  if (isEnded.value) return '活动状态'
  return '距结束'
})

const countdownText = computed(() => {
  if (isEnded.value) return '已结束'
  const target = isNotStarted.value ? startMs.value : stopMs.value
  if (!target) return '进行中'
  const diff = Math.max(0, Math.floor((target - nowMs.value) / 1000))
  const d = Math.floor(diff / 86400)
  const h = String(Math.floor((diff % 86400) / 3600)).padStart(2, '0')
  const m = String(Math.floor((diff % 3600) / 60)).padStart(2, '0')
  const s = String(diff % 60).padStart(2, '0')
  return d > 0 ? `${d}天 ${h}:${m}:${s}` : `${h}:${m}:${s}`
})

const maxBuy = computed(() => {
  const stock = Number(info.value.stock || 0)
  const limit = Number(info.value.num || 0)
  if (stock <= 0) return 1
  return limit > 0 ? Math.min(stock, limit) : stock
})

const canBuy = computed(() => {
  return Boolean(info.value.status) && !isNotStarted.value && !isEnded.value && Number(info.value.stock || 0) > 0
})

const buyButtonText = computed(() => {
  if (!info.value.status) return '已下架'
  if (isNotStarted.value) return '即将开始'
  if (isEnded.value) return '秒杀已结束'
  if (Number(info.value.stock || 0) <= 0) return '已抢光'
  return '立即抢购'
})

async function fetchDetail() {
  loading.value = true
  try {
    const res = await getSeckillDetail(route.params.id)
    detail.value = res
    activeImage.value = images.value[0] || '/assets/placeholder.svg'
  } catch (e) {
    detail.value = null
  } finally {
    loading.value = false
  }
}

async function handleBuy() {
  if (!userStore.token) {
    message.warning('请先登录')
    router.push({ path: '/login', query: { redirect: route.fullPath } })
    return
  }
  buying.value = true
  try {
    const cartId = await buySeckill({
      seckillId: info.value.id,
      cartNum: cartNum.value,
      productAttrUnique: ''
    })
    router.push({ path: '/order/confirm', query: { cartIds: cartId } })
  } finally {
    buying.value = false
  }
}

onMounted(() => {
  fetchDetail()
  timer = setInterval(() => {
    nowMs.value = Date.now()
  }, 1000)
})

onUnmounted(() => {
  if (timer) clearInterval(timer)
})
</script>

<style scoped>
.seckill-detail-page {
  max-width: 1160px;
  margin: 0 auto;
  padding: 20px 16px 48px;
}
.breadcrumb {
  margin-bottom: 16px;
}
.detail-card {
  display: grid;
  grid-template-columns: 440px 1fr;
  gap: 28px;
  background: #fff;
  padding: 24px;
  border-radius: 12px;
  box-shadow: 0 2px 12px rgba(0, 0, 0, 0.05);
}
.main-img-wrap {
  position: relative;
  width: 100%;
  aspect-ratio: 1;
  border-radius: 10px;
  overflow: hidden;
  background: #f5f5f5;
}
.main-img-wrap img {
  width: 100%;
  height: 100%;
  object-fit: cover;
}
.badge-seckill {
  position: absolute;
  top: 12px;
  left: 12px;
  background: #ff4d4f;
  color: #fff;
  padding: 4px 10px;
  border-radius: 4px;
  font-size: 12px;
  font-weight: 600;
}
.thumbs {
  display: flex;
  gap: 8px;
  margin-top: 10px;
  flex-wrap: wrap;
}
.thumb-item {
  width: 64px;
  height: 64px;
  border-radius: 6px;
  overflow: hidden;
  border: 2px solid transparent;
  cursor: pointer;
}
.thumb-item.active {
  border-color: #ff4d4f;
}
.thumb-item img {
  width: 100%;
  height: 100%;
  object-fit: cover;
}
.countdown-banner {
  display: flex;
  justify-content: space-between;
  align-items: center;
  background: linear-gradient(90deg, #ff4d4f, #ff7a45);
  color: #fff;
  padding: 10px 16px;
  border-radius: 8px;
  margin-bottom: 16px;
  font-weight: 600;
}
.countdown-banner.ended {
  background: #8c8c8c;
}
.title {
  font-size: 22px;
  font-weight: 600;
  margin: 0 0 8px;
  color: #1f1f1f;
}
.subtitle {
  color: #666;
  margin: 0 0 16px;
}
.price-box {
  background: #fff2f0;
  padding: 16px;
  border-radius: 8px;
  margin-bottom: 20px;
}
.price-row {
  display: flex;
  align-items: baseline;
  gap: 6px;
}
.price-row .label {
  color: #cf1322;
  font-size: 13px;
}
.price-row .currency {
  color: #ff4d4f;
  font-size: 16px;
  font-weight: 700;
}
.price-row .price {
  color: #ff4d4f;
  font-size: 30px;
  font-weight: 700;
}
.price-row .ot-price {
  color: #999;
  text-decoration: line-through;
  margin-left: 10px;
}
.meta-row {
  display: flex;
  gap: 20px;
  margin-top: 8px;
  color: #666;
  font-size: 13px;
}
.qty-row {
  display: flex;
  align-items: center;
  gap: 12px;
  margin-bottom: 24px;
}
.qty-row .label {
  color: #555;
}
.stock-tip {
  color: #ff4d4f;
  font-size: 13px;
}
.actions {
  display: flex;
  gap: 12px;
}
.buy-btn {
  min-width: 180px;
}
.desc-card {
  margin-top: 24px;
  background: #fff;
  padding: 24px;
  border-radius: 12px;
}
.desc-header {
  font-size: 16px;
  font-weight: 600;
  padding-bottom: 12px;
  border-bottom: 1px solid #f0f0f0;
  margin-bottom: 16px;
}
.desc-body :deep(img) {
  max-width: 100%;
  height: auto;
}
.loading-wrap {
  display: flex;
  justify-content: center;
  padding: 80px 0;
}
@media (max-width: 768px) {
  .detail-card {
    grid-template-columns: 1fr;
  }
}
</style>
