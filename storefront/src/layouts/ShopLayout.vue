<template>
  <div class="shop-shell">
    <!-- PC 顶部导航 -->
    <header class="pc-header pc-only">
      <div class="pc-header-inner">
        <div class="brand" @click="router.push('/')">
          <span class="brand-dot" />
          <span>SimpleShop</span>
        </div>
        <nav class="pc-nav">
          <a @click="router.push('/')" :class="{ active: route.path === '/' }">首页</a>
          <a @click="router.push('/category')" :class="{ active: route.path === '/category' }">全部分类</a>
          <a @click="router.push('/goods')" :class="{ active: route.path === '/goods' }">商品中心</a>
          <a @click="router.push('/marketing/seckill')" :class="{ active: route.path.startsWith('/marketing') }">活动专区</a>
          <a @click="router.push('/news')" :class="{ active: route.path.startsWith('/news') }">商城资讯</a>
        </nav>
        <div class="pc-actions">
          <a-input-search
            v-model:value="kw"
            placeholder="搜索商品"
            style="width: 220px"
            @search="onSearch"
          />
          <a-badge :count="userStore.cartCount" size="small">
            <a-button type="text" @click="router.push('/cart')">
              <ShoppingCartOutlined /> 购物车
            </a-button>
          </a-badge>
          <a-button v-if="!userStore.isLoggedIn" type="primary" danger size="small" @click="router.push('/login')">登录</a-button>
          <a-button v-else type="text" @click="router.push('/user')">
            <UserOutlined /> {{ userStore.profile?.nickname || '个人中心' }}
          </a-button>
        </div>
      </div>
    </header>

    <!-- H5 顶部导航 -->
    <header class="h5-header h5-only">
      <div class="h5-header-inner">
        <span v-if="showBack" class="h5-back" @click="router.back()"><LeftOutlined /></span>
        <span class="h5-title">{{ route.meta?.title || 'SimpleShop' }}</span>
        <span class="h5-right" @click="router.push('/search')"><SearchOutlined /></span>
      </div>
    </header>

    <main class="shop-main">
      <router-view />
    </main>

    <!-- PC 页脚 -->
    <footer class="pc-footer pc-only">
      <div>SimpleShop 商城 · H5 & PC 一体化前台</div>
    </footer>

    <!-- H5 底部 TabBar -->
    <nav class="h5-tabbar h5-only">
      <div class="tab-item" :class="{ active: route.path === '/' }" @click="router.push('/')">
        <HomeOutlined />
        <span>首页</span>
      </div>
      <div class="tab-item" :class="{ active: route.path === '/category' }" @click="router.push('/category')">
        <AppstoreOutlined />
        <span>分类</span>
      </div>
      <div class="tab-item" :class="{ active: route.path === '/cart' }" @click="router.push('/cart')">
        <a-badge :count="userStore.cartCount" size="small">
          <ShoppingCartOutlined />
        </a-badge>
        <span>购物车</span>
      </div>
      <div class="tab-item" :class="{ active: route.path.startsWith('/user') }" @click="router.push('/user')">
        <UserOutlined />
        <span>我的</span>
      </div>
    </nav>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import {
  ShoppingCartOutlined, UserOutlined, HomeOutlined,
  AppstoreOutlined, LeftOutlined, SearchOutlined
} from '@ant-design/icons-vue'
import { useUserStore } from '@/stores/user'

const route = useRoute()
const router = useRouter()
const userStore = useUserStore()
const kw = ref('')

const showBack = computed(() => !['/', '/category', '/cart', '/user'].includes(route.path))

function onSearch(val) {
  const q = (val || '').trim()
  router.push(q ? `/goods?keyword=${encodeURIComponent(q)}` : '/goods')
}

onMounted(() => {
  if (userStore.isLoggedIn) userStore.refreshUser()
})
</script>

<style scoped>
.shop-shell {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
}
.pc-header {
  background: #fff;
  border-bottom: 1px solid #f0f0f0;
  position: sticky;
  top: 0;
  z-index: 100;
}
.pc-header-inner {
  max-width: 1200px;
  margin: 0 auto;
  height: 64px;
  padding: 0 16px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 20px;
}
.brand {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 20px;
  font-weight: 700;
  color: var(--brand);
  cursor: pointer;
}
.brand-dot {
  width: 10px;
  height: 10px;
  border-radius: 50%;
  background: var(--brand);
}
.pc-nav {
  display: flex;
  gap: 24px;
}
.pc-nav a {
  color: #333;
  font-weight: 500;
  cursor: pointer;
}
.pc-nav a.active,
.pc-nav a:hover {
  color: var(--brand);
}
.pc-actions {
  display: flex;
  align-items: center;
  gap: 12px;
}
.shop-main {
  flex: 1;
}
.pc-footer {
  text-align: center;
  padding: 24px;
  color: #999;
  font-size: 13px;
  background: #fff;
  margin-top: 32px;
  border-top: 1px solid #f0f0f0;
}
.h5-header {
  background: #fff;
  border-bottom: 1px solid #f0f0f0;
  position: sticky;
  top: 0;
  z-index: 100;
}
.h5-header-inner {
  height: 48px;
  padding: 0 14px;
  display: flex;
  align-items: center;
  justify-content: space-between;
}
.h5-title {
  font-size: 16px;
  font-weight: 600;
}
.h5-back, .h5-right {
  font-size: 18px;
  width: 32px;
  cursor: pointer;
}
.h5-tabbar {
  position: fixed;
  bottom: 0;
  left: 0;
  right: 0;
  height: 56px;
  background: #fff;
  border-top: 1px solid #eee;
  display: flex !important;
  justify-content: space-around;
  align-items: center;
  z-index: 100;
}
.tab-item {
  display: flex;
  flex-direction: column;
  align-items: center;
  font-size: 11px;
  color: #666;
  gap: 2px;
  cursor: pointer;
}
.tab-item.active {
  color: var(--brand);
}
</style>
