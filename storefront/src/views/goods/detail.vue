<template>
  <div class="page-container" v-if="product">
    <a-breadcrumb class="pc-only" style="margin-bottom: 12px;">
      <a-breadcrumb-item><a @click="router.push('/')">首页</a></a-breadcrumb-item>
      <a-breadcrumb-item><a @click="router.push('/goods')">商品中心</a></a-breadcrumb-item>
      <a-breadcrumb-item>{{ product.storeName }}</a-breadcrumb-item>
    </a-breadcrumb>

    <div class="detail-top card-box">
      <div class="detail-gallery">
        <a-image :src="activeImage" class="gallery-img" />
        <div class="thumb-strip" v-if="gallery.length > 1">
          <img
            v-for="(img, idx) in gallery"
            :key="idx"
            :src="img"
            class="thumb-item"
            :class="{ active: activeImage === img }"
            @click="activeImage = img"
            alt=""
          />
        </div>
      </div>

      <div class="detail-info">
        <div style="display: flex; justify-content: space-between; align-items: flex-start; gap: 10px;">
          <h2 style="margin: 0 0 10px;">{{ product.storeName }}</h2>
          <a-button size="small" @click="openShare"><ShareAltOutlined /> 分享</a-button>
        </div>

        <div class="price-banner">
          <span class="price-text" style="font-size: 26px;">¥{{ Number(seckillInfo?.productInfo?.price ?? activeSku?.price ?? product.price ?? 0).toFixed(2) }}</span>
          <span class="ot-price" v-if="seckillInfo?.productInfo?.otPrice ?? product.otPrice" style="margin-left: 10px;">¥{{ Number(seckillInfo?.productInfo?.otPrice ?? product.otPrice).toFixed(2) }}</span>
        </div>

        <div class="meta-row">
          <span>销量: {{ product.sales || 0 }}</span>
          <span>库存: {{ seckillInfo?.productInfo?.stock ?? activeSku?.stock ?? product.stock ?? 0 }}</span>
          <span>{{ product.isPostage ? '包邮' : `运费 ¥${product.postage || 0}` }}</span>
        </div>

        <!-- 领券入口 -->
        <div class="coupon-bar" v-if="productCoupons.length" @click="couponModal = true">
          <a-tag color="red">领券</a-tag>
          <span style="flex: 1; font-size: 13px;">{{ productCoupons.map(c => `满${c.minPrice}减${c.money}`).join(' · ') }}</span>
          <span style="font-size: 12px; color: #999;">领取 &gt;</span>
        </div>

        <!-- 规格选择 -->
        <div v-for="(attr, idx) in attrList" :key="idx" style="margin-top: 14px;">
          <div style="margin-bottom: 6px; font-weight: 500;">{{ attr.attrName }}</div>
          <a-space wrap>
            <a-checkable-tag
              v-for="val in attr.values"
              :key="val"
              :checked="selectedAttrs[idx] === val"
              @change="() => { selectedAttrs[idx] = val }"
            >
              {{ val }}
            </a-checkable-tag>
          </a-space>
        </div>

        <div style="margin-top: 16px; display: flex; align-items: center; gap: 12px;">
          <span>数量：</span>
          <a-input-number v-model:value="qty" :min="1" :max="Math.max(1, seckillInfo?.productInfo?.stock ?? activeSku?.stock ?? product.stock ?? 99)" />
        </div>

        <div class="detail-actions">
          <a-button @click="router.push('/service')"><CustomerServiceOutlined /> 客服</a-button>
          <a-button @click="toggleCollect">
            <HeartFilled v-if="isCollect" style="color: #e93323;" />
            <HeartOutlined v-else />
            {{ isCollect ? '已收藏' : '收藏' }}
          </a-button>
          <a-button type="primary" ghost size="large" @click="handleCart(false)">加入购物车</a-button>
          <a-button type="primary" danger size="large" @click="handleCart(true)">立即购买</a-button>
        </div>
      </div>
    </div>

    <!-- 评价 -->
    <div class="card-box" style="margin-top: 16px;">
      <div style="display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 8px; margin-bottom: 12px;">
        <strong>商品评价 ({{ replySummary?.sumCount || 0 }} · 好评率 {{ replySummary?.replyChance || 100 }}%)</strong>
        <a-radio-group v-model:value="replyType" size="small" @change="loadReplies">
          <a-radio-button :value="0">全部</a-radio-button>
          <a-radio-button :value="1">好评</a-radio-button>
          <a-radio-button :value="2">中评</a-radio-button>
          <a-radio-button :value="3">差评</a-radio-button>
        </a-radio-group>
      </div>
      <a-list :data-source="replies" v-if="replies.length">
        <template #renderItem="{ item }">
          <a-list-item>
            <a-list-item-meta :title="`${item.nickname || '匿名用户'} · ${item.productScore || 5}星`" :description="item.comment" />
            <a-space v-if="parsePics(item.pics).length">
              <a-image v-for="(p, idx) in parsePics(item.pics)" :key="idx" :width="48" :height="48" :src="p" style="object-fit: cover; border-radius: 4px;" />
            </a-space>
          </a-list-item>
        </template>
      </a-list>
      <a-empty v-else description="暂无评价" />
    </div>

    <!-- 商品详情 -->
    <div class="card-box" style="margin-top: 16px;">
      <h3>商品详情</h3>
      <div class="rich-content" v-html="product.description || '暂无详情'" />
    </div>

    <!-- 领券弹窗 -->
    <a-modal v-model:open="couponModal" title="领取优惠券" :footer="null">
      <a-list :data-source="productCoupons">
        <template #renderItem="{ item }">
          <a-list-item>
            <a-list-item-meta :title="`${item.name} (¥${item.money})`" :description="`满 ¥${item.minPrice} 可用`" />
            <a-button type="primary" danger size="small" @click="claimCoupon(item.id)">领取</a-button>
          </a-list-item>
        </template>
      </a-list>
    </a-modal>

    <!-- 分享二维码弹窗 -->
    <a-modal v-model:open="shareModal" title="分享商品" :footer="null" width="340px">
      <div style="text-align: center;">
        <img v-if="qrSrc" :src="qrSrc" style="width: 200px; height: 200px;" alt="" />
        <p style="margin-top: 10px; color: #666; font-size: 12px;">扫码或复制链接分享给好友</p>
        <a-button type="primary" block @click="copyLink">复制商品链接</a-button>
      </div>
    </a-modal>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { HeartOutlined, HeartFilled, ShareAltOutlined, CustomerServiceOutlined } from '@ant-design/icons-vue'
import {
  getProductDetail, getReplySummary, getReplyList, getCouponCenter, receiveCoupon,
  addToCart, addCollect, delCollect, getQrCode, getSeckillDetail, buySeckill
} from '@/api/front'
import { useUserStore } from '@/stores/user'

const route = useRoute()
const router = useRouter()
const userStore = useUserStore()

const detail = ref(null)
const seckillInfo = ref(null)
const product = computed(() => detail.value?.productInfo || detail.value)
const activeImage = ref('')
const isCollect = ref(false)
const qty = ref(1)
const selectedAttrs = ref([])
const replySummary = ref(null)
const replies = ref([])
const replyType = ref(0)
const productCoupons = ref([])
const couponModal = ref(false)
const shareModal = ref(false)
const qrSrc = ref('')

const gallery = computed(() => {
  const p = product.value
  if (!p) return ['/assets/placeholder.svg']
  try {
    const arr = JSON.parse(p.sliderImage || '[]')
    if (Array.isArray(arr) && arr.length) return arr
  } catch {}
  return [p.image || '/assets/placeholder.svg']
})

const attrList = computed(() => {
  const attrs = detail.value?.productAttr || product.value?.attr || []
  return attrs.map(a => ({
    attrName: a.attrName,
    values: (a.attrValues || '').split(',').map(s => s.trim()).filter(Boolean)
  }))
})

const activeSku = computed(() => {
  const values = detail.value?.productValue || product.value?.attrValue
  if (!values) return null
  const key = selectedAttrs.value.join(',')
  if (Array.isArray(values)) return values.find(v => v.suk === key) || values[0]
  return values[key] || null
})

function parsePics(pics) {
  if (!pics) return []
  try {
    const arr = JSON.parse(pics)
    if (Array.isArray(arr)) return arr.filter(Boolean)
  } catch {
    return String(pics).split(',').map(s => s.trim()).filter(Boolean)
  }
  return []
}

async function loadReplies() {
  const rep = await getReplyList(route.params.id, { type: replyType.value, page: 1, size: 10 }).catch(() => ({ items: [] }))
  replies.value = rep?.items || rep?.list || []
}

async function claimCoupon(id) {
  if (!userStore.isLoggedIn) return router.push('/login')
  await receiveCoupon(id)
  message.success('领取成功')
}

async function openShare() {
  shareModal.value = true
  const res = await getQrCode({ path: location.pathname, scene: route.params.id }).catch(() => null)
  qrSrc.value = res?.code || res?.url || res || ''
}

async function copyLink() {
  await navigator.clipboard?.writeText(location.href)
  message.success('链接已复制')
}

async function toggleCollect() {
  if (!userStore.isLoggedIn) return router.push('/login')
  if (isCollect.value) {
    await delCollect({ id: product.value.id, category: 'product' })
    isCollect.value = false
    message.success('已取消收藏')
  } else {
    await addCollect({ id: product.value.id, category: 'product' })
    isCollect.value = true
    message.success('收藏成功')
  }
}

async function handleCart(isNew) {
  if (!userStore.isLoggedIn) return router.push('/login')
  const commonParams = {
    cartNum: qty.value,
    productAttrUnique: activeSku.value?.id || activeSku.value?.unique || undefined,
    isNew
  }
  const res = route.query.seckillId
    ? await buySeckill({
        seckillId: route.query.seckillId,
        cartNum: qty.value,
        productAttrUnique: activeSku.value?.id || activeSku.value?.unique || undefined
      })
    : await addToCart({
        productId: product.value.id,
        ...commonParams
      })
  await userStore.refreshCartCount()
  if (isNew) {
    const cartId = res?.cartId || res?.id || res
    router.push(`/order/confirm?cartIds=${cartId}&isNew=true`)
  } else {
    message.success('已加入购物车')
  }
}

onMounted(async () => {
  const id = route.params.id
  const [d, sum, cps] = await Promise.all([
    getProductDetail(id),
    getReplySummary(id).catch(() => null),
    getCouponCenter({ productId: id, page: 1, size: 10 }).catch(() => ({ items: [] }))
  ])
  detail.value = d
  if (route.query.seckillId) {
    seckillInfo.value = await getSeckillDetail(route.query.seckillId).catch(() => null)
  }
  activeImage.value = gallery.value[0]
  isCollect.value = Boolean(d?.userCollect)
  selectedAttrs.value = attrList.value.map(a => a.values[0] || '')
  replySummary.value = sum
  productCoupons.value = cps?.items || cps?.list || []
  await loadReplies()
})
</script>

<style scoped>
.detail-top {
  display: grid;
  grid-template-columns: 420px 1fr;
  gap: 24px;
}
.gallery-img {
  width: 100%;
  height: 400px;
  object-fit: cover;
  border-radius: 8px;
}
.thumb-strip {
  display: flex;
  gap: 8px;
  margin-top: 8px;
  overflow-x: auto;
}
.thumb-item {
  width: 56px;
  height: 56px;
  object-fit: cover;
  border-radius: 6px;
  cursor: pointer;
  border: 2px solid transparent;
}
.thumb-item.active {
  border-color: var(--brand);
}
.price-banner {
  background: #fff5f5;
  padding: 12px 16px;
  border-radius: 8px;
}
.meta-row {
  display: flex;
  gap: 20px;
  color: #666;
  font-size: 13px;
  margin-top: 12px;
}
.coupon-bar {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-top: 12px;
  padding: 8px 12px;
  border-radius: 6px;
  background: #fff9f9;
  border: 1px dashed #ffa39e;
  cursor: pointer;
}
.detail-actions {
  display: flex;
  gap: 10px;
  flex-wrap: wrap;
  margin-top: 24px;
}
.rich-content :deep(img) {
  max-width: 100%;
}
@media (max-width: 767px) {
  .detail-top {
    grid-template-columns: 1fr;
  }
  .gallery-img {
    height: 300px;
  }
}
</style>
