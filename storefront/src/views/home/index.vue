<template>
  <div class="page-container">
    <!-- H5 吸顶搜索 -->
    <div class="h5-only" style="margin-bottom: 10px;">
      <a-input-search placeholder="搜索品质好物" @click="router.push('/search')" readonly />
    </div>

    <!-- Banner 轮播 -->
    <a-carousel autoplay class="home-banner" v-if="banners.length">
      <div v-for="(b, idx) in banners" :key="idx" @click="goLink(b.url)">
        <img :src="b.pic || b.img || b.image || '/assets/placeholder.svg'" class="banner-img" alt="" />
      </div>
    </a-carousel>
    <div v-else class="home-banner-placeholder">
      <div class="hero-text">
        <h1>SimpleShop 品质好物</h1>
        <p>精选商品 · 限时优惠 · 极速发货</p>
        <a-button type="primary" danger size="large" @click="router.push('/goods')">立即逛逛</a-button>
      </div>
    </div>

    <!-- 商城公告条 -->
    <div class="card-box notice-bar" v-if="notices.length" @click="router.push('/news')">
      <NotificationOutlined style="color: var(--brand);" />
      <span class="notice-text">{{ notices[0]?.title || '欢迎光临 SimpleShop 商城' }}</span>
      <span style="font-size: 12px; color: #999;">更多 &gt;</span>
    </div>

    <!-- 金刚区快捷入口 -->
    <div class="card-box menu-grid" style="margin-top: 12px;">
      <div v-for="m in navMenus" :key="m.title" class="menu-item" @click="router.push(m.path)">
        <div class="menu-icon" :style="{ background: m.bg }">
          <component :is="m.icon" />
        </div>
        <span>{{ m.title }}</span>
      </div>
    </div>

    <!-- 首页优惠券横滑条 -->
    <div class="card-box" style="margin-top: 12px;" v-if="coupons.length">
      <div class="section-head" style="margin-bottom: 10px;">
        <h4 style="margin: 0;">领券中心</h4>
        <a @click="router.push('/coupon/center')">全部 &gt;</a>
      </div>
      <div class="coupon-scroll">
        <div v-for="c in coupons" :key="c.id" class="coupon-pill" @click="claimCoupon(c.id)">
          <span class="coupon-amt">¥{{ c.money }}</span>
          <span class="coupon-cond">满{{ c.minPrice }}可用</span>
          <a-tag color="red" style="margin: 0;">领取</a-tag>
        </div>
      </div>
    </div>

    <!-- 推荐商品分区 -->
    <section v-for="sec in sections" :key="sec.title" style="margin-top: 20px;">
      <div class="section-head">
        <h3>{{ sec.title }}</h3>
        <a @click="router.push(sec.morePath)">查看更多 &gt;</a>
      </div>
      <div class="goods-grid">
        <div v-for="item in sec.list" :key="item.id" class="goods-card" @click="router.push(`/goods/${item.id}`)">
          <img :src="item.image || '/assets/placeholder.svg'" class="goods-thumb" loading="lazy" alt="" />
          <div class="goods-body">
            <div class="goods-title line-2">{{ item.storeName }}</div>
            <div class="goods-meta">
              <span class="price-text">¥{{ Number(item.price || 0).toFixed(2) }}</span>
              <span style="font-size: 11px; color: #999;">已售 {{ item.sales || 0 }}</span>
            </div>
          </div>
        </div>
      </div>
    </section>

    <a-back-top />
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import {
  AppstoreOutlined, GiftOutlined, CalendarOutlined, ThunderboltOutlined,
  TeamOutlined, FileTextOutlined, ShareAltOutlined, EnvironmentOutlined, NotificationOutlined
} from '@ant-design/icons-vue'
import { getHomeIndex, getHotProducts, getGroomList, getArticleHot, getCouponCenter, receiveCoupon } from '@/api/front'
import { useUserStore } from '@/stores/user'

const router = useRouter()
const userStore = useUserStore()
const banners = ref([])
const notices = ref([])
const coupons = ref([])
const sections = ref([
  { title: '热销榜单', list: [], morePath: '/goods' },
  { title: '精品推荐', list: [], morePath: '/goods' },
  { title: '新品首发', list: [], morePath: '/goods?news=1' }
])

const navMenus = [
  { title: '全部分类', path: '/category', icon: AppstoreOutlined, bg: '#1890ff' },
  { title: '领券中心', path: '/coupon/center', icon: GiftOutlined, bg: '#e93323' },
  { title: '每日签到', path: '/user/sign', icon: CalendarOutlined, bg: '#faad14' },
  { title: '限时秒杀', path: '/marketing/seckill', icon: ThunderboltOutlined, bg: '#ff4d4f' },
  { title: '拼团活动', path: '/marketing/group', icon: TeamOutlined, bg: '#722ed1' },
  { title: '分销中心', path: '/user/spread', icon: ShareAltOutlined, bg: '#13c2c2' },
  { title: '商城资讯', path: '/news', icon: FileTextOutlined, bg: '#52c41a' },
  { title: '自提门店', path: '/stores', icon: EnvironmentOutlined, bg: '#2f54eb' }
]

function goLink(url) {
  if (!url) return
  if (url.startsWith('http')) window.open(url, '_blank')
  else router.push(url)
}

async function claimCoupon(id) {
  if (!userStore.isLoggedIn) return router.push('/login')
  await receiveCoupon(id)
  message.success('领取成功')
}

onMounted(async () => {
  const [home, hot, best, news, art, cps] = await Promise.all([
    getHomeIndex().catch(() => null),
    getHotProducts({ page: 1, size: 10 }).catch(() => ({ items: [] })),
    getGroomList(1, { page: 1, size: 10 }).catch(() => ({ items: [] })),
    getGroomList(3, { page: 1, size: 10 }).catch(() => ({ items: [] })),
    getArticleHot().catch(() => []),
    getCouponCenter({ page: 1, size: 6 }).catch(() => ({ items: [] }))
  ])
  banners.value = home?.banner || []
  sections.value[0].list = hot?.items || hot?.list || []
  sections.value[1].list = best?.items || best?.list || []
  sections.value[2].list = news?.items || news?.list || []
  notices.value = Array.isArray(art) ? art : (art?.items || [])
  coupons.value = cps?.items || cps?.list || []
})
</script>

<style scoped>
.home-banner {
  border-radius: 12px;
  overflow: hidden;
}
.banner-img {
  width: 100%;
  height: 360px;
  object-fit: cover;
  cursor: pointer;
}
.home-banner-placeholder {
  height: 240px;
  border-radius: 12px;
  background: linear-gradient(135deg, #ff5858 0%, #f09819 100%);
  display: flex;
  align-items: center;
  justify-content: center;
  color: #fff;
  text-align: center;
}
.hero-text h1 {
  color: #fff;
  margin: 0 0 8px;
}
.notice-bar {
  margin-top: 12px;
  padding: 10px 14px;
  display: flex;
  align-items: center;
  gap: 10px;
  cursor: pointer;
}
.notice-text {
  flex: 1;
  font-size: 13px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.menu-grid {
  display: grid;
  grid-template-columns: repeat(8, 1fr);
  gap: 12px;
}
.menu-item {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 6px;
  cursor: pointer;
  font-size: 13px;
}
.menu-icon {
  width: 44px;
  height: 44px;
  border-radius: 14px;
  color: #fff;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 20px;
}
.coupon-scroll {
  display: flex;
  gap: 10px;
  overflow-x: auto;
  padding-bottom: 4px;
}
.coupon-pill {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 8px 12px;
  border-radius: 8px;
  background: #fff5f5;
  border: 1px solid #ffd8d6;
  cursor: pointer;
  flex-shrink: 0;
}
.coupon-amt {
  font-weight: 700;
  color: var(--brand);
}
.coupon-cond {
  font-size: 12px;
  color: #666;
}
.section-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 12px;
}
.section-head h3 {
  margin: 0;
  font-size: 18px;
}
@media (max-width: 767px) {
  .banner-img {
    height: 180px;
  }
  .menu-grid {
    grid-template-columns: repeat(4, 1fr);
  }
}
</style>
