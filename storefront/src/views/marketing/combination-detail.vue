<template>
  <div class="combination-detail-page" v-if="!loading && detail">
    <a-breadcrumb class="breadcrumb">
      <a-breadcrumb-item><router-link to="/">首页</router-link></a-breadcrumb-item>
      <a-breadcrumb-item><router-link to="/marketing/group">超值拼团</router-link></a-breadcrumb-item>
      <a-breadcrumb-item>{{ info.title }}</a-breadcrumb-item>
    </a-breadcrumb>

    <div class="detail-card">
      <div class="gallery-col">
        <div class="main-img-wrap">
          <img :src="activeImage || info.image || '/assets/placeholder.svg'" :alt="info.title" />
          <span class="badge-group">{{ info.people || 2 }}人团</span>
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
        <div class="group-banner">
          <span>🔥 {{ info.people || 2 }}人拼团特惠</span>
          <span>成团时效 {{ info.effectiveTime || 24 }} 小时</span>
        </div>

        <h1 class="title">{{ info.title }}</h1>
        <p class="subtitle" v-if="info.info">{{ info.info }}</p>

        <div class="price-box">
          <div class="price-row">
            <span class="label">拼团价</span>
            <span class="currency">¥</span>
            <span class="price">{{ Number(info.price || 0).toFixed(2) }}</span>
            <span class="ot-price">单买价 ¥{{ Number(info.otPrice || 0).toFixed(2) }}</span>
          </div>
          <div class="meta-row">
            <span>已拼 {{ info.sales || 0 }} 件</span>
            <span>剩余库存 {{ info.stock || 0 }} 件</span>
          </div>
        </div>

        <div class="qty-row">
          <span class="label">购买数量</span>
          <a-input-number v-model:value="cartNum" :min="1" :max="Math.max(1, info.stock || 1)" :disabled="!canBuy" />
        </div>

        <div class="actions">
          <a-button
            type="primary"
            size="large"
            class="buy-btn"
            :loading="buying"
            :disabled="!canBuy"
            @click="handleOpenGroup()"
          >
            {{ canBuy ? `一键开团 (¥${Number(info.price || 0).toFixed(2)})` : '活动已结束或售罄' }}
          </a-button>
          <a-button size="large" @click="router.push(`/goods/${info.productId}`)">
            原价单买
          </a-button>
        </div>
      </div>
    </div>

    <div class="pink-list-card" v-if="pinkList.length">
      <div class="section-header">
        <span>正在拼团（{{ pinkList.length }} 个团可直接参与）</span>
      </div>
      <div class="pink-rows">
        <div class="pink-row" v-for="p in pinkList" :key="p.id">
          <div class="leader">
            <a-avatar :src="p.avatar">{{ (p.nickname || '团').slice(0, 1) }}</a-avatar>
            <span class="nickname">{{ p.nickname || '热心团长' }}</span>
          </div>
          <div class="pink-meta">
            <span class="lack">还差 <b>{{ p.lackCount }}</b> 人成团</span>
            <span class="stop">截止 {{ formatTime(p.stopTime) }}</span>
          </div>
          <div class="pink-actions">
            <a-button size="small" @click="router.push(`/marketing/pink/${p.id}`)">查看详情</a-button>
            <a-button type="primary" size="small" :loading="buying" @click="handleOpenGroup(p.id)">去参团</a-button>
          </div>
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
  <a-empty v-else description="拼团商品不存在或已下架">
    <a-button type="primary" @click="router.push('/marketing/group')">返回拼团列表</a-button>
  </a-empty>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { getCombinationDetail, buyCombination } from '@/api/front'
import { useUserStore } from '@/stores/user'

const route = useRoute()
const router = useRouter()
const userStore = useUserStore()

const loading = ref(true)
const buying = ref(false)
const detail = ref(null)
const activeImage = ref('')
const cartNum = ref(1)

const info = computed(() => detail.value?.productInfo || {})
const pinkList = computed(() => detail.value?.pinkList || [])
const images = computed(() => {
  const sliders = detail.value?.sliderImages || []
  if (sliders.length) return sliders
  return info.value.image ? [info.value.image] : ['/assets/placeholder.svg']
})

const canBuy = computed(() => {
  const now = Date.now()
  const stop = info.value.stopTime ? new Date(info.value.stopTime).getTime() : 0
  return Boolean(info.value.isShow) && Number(info.value.stock || 0) > 0 && (!stop || now < stop)
})

function formatTime(val) {
  if (!val) return '-'
  return new Date(val).toLocaleString()
}

async function fetchDetail() {
  loading.value = true
  try {
    const res = await getCombinationDetail(route.params.id)
    detail.value = res
    activeImage.value = images.value[0] || '/assets/placeholder.svg'
  } catch (e) {
    detail.value = null
  } finally {
    loading.value = false
  }
}

async function handleOpenGroup(pinkId = null) {
  if (!userStore.token) {
    message.warning('请先登录')
    router.push({ path: '/login', query: { redirect: route.fullPath } })
    return
  }
  buying.value = true
  try {
    const cartId = await buyCombination({
      combinationId: info.value.id,
      pinkId,
      cartNum: cartNum.value,
      productAttrUnique: ''
    })
    router.push({
      path: '/order/confirm',
      query: { cartIds: cartId, pinkId: pinkId || undefined }
    })
  } finally {
    buying.value = false
  }
}

onMounted(fetchDetail)
</script>

<style scoped>
.combination-detail-page {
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
.badge-group {
  position: absolute;
  top: 12px;
  left: 12px;
  background: #fa8c16;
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
  border-color: #fa8c16;
}
.thumb-item img {
  width: 100%;
  height: 100%;
  object-fit: cover;
}
.group-banner {
  display: flex;
  justify-content: space-between;
  background: linear-gradient(90deg, #fa8c16, #ffa940);
  color: #fff;
  padding: 10px 16px;
  border-radius: 8px;
  margin-bottom: 16px;
  font-weight: 600;
}
.title {
  font-size: 22px;
  font-weight: 600;
  margin: 0 0 8px;
}
.subtitle {
  color: #666;
  margin: 0 0 16px;
}
.price-box {
  background: #fff7e6;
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
  color: #d46b08;
  font-size: 13px;
}
.price-row .currency {
  color: #fa541c;
  font-size: 16px;
  font-weight: 700;
}
.price-row .price {
  color: #fa541c;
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
.actions {
  display: flex;
  gap: 12px;
}
.buy-btn {
  min-width: 200px;
}
.pink-list-card,
.desc-card {
  margin-top: 24px;
  background: #fff;
  padding: 24px;
  border-radius: 12px;
}
.section-header,
.desc-header {
  font-size: 16px;
  font-weight: 600;
  padding-bottom: 12px;
  border-bottom: 1px solid #f0f0f0;
  margin-bottom: 16px;
}
.pink-rows {
  display: flex;
  flex-direction: column;
  gap: 12px;
}
.pink-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 12px 16px;
  background: #fafafa;
  border-radius: 8px;
}
.leader {
  display: flex;
  align-items: center;
  gap: 10px;
}
.nickname {
  font-weight: 500;
}
.pink-meta {
  display: flex;
  gap: 16px;
  font-size: 13px;
  color: #666;
}
.pink-meta .lack b {
  color: #ff4d4f;
}
.pink-actions {
  display: flex;
  gap: 8px;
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
  .pink-row {
    flex-direction: column;
    align-items: flex-start;
    gap: 10px;
  }
}
</style>
