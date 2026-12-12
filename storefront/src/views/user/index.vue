<template>
  <div class="page-container">
    <!-- 用户头部 -->
    <div class="user-hero">
      <div class="user-info" @click="router.push(userStore.isLoggedIn ? '/user/profile' : '/login')">
        <a-avatar :size="60" :src="profile?.avatar">{{ (profile?.nickname || '客').slice(0, 1) }}</a-avatar>
        <div>
          <div style="font-size: 18px; font-weight: 600;">
            {{ userStore.isLoggedIn ? (profile?.nickname || profile?.account || '会员') : '点击登录 / 注册' }}
          </div>
          <div style="font-size: 12px; opacity: 0.85; margin-top: 4px;">
            {{ userStore.isLoggedIn ? (profile?.phone || '查看个人资料') : '登录后享更多会员权益' }}
          </div>
        </div>
      </div>
      <div class="user-assets">
        <div @click="router.push('/user/wallet')">
          <div class="asset-val">¥{{ Number(profile?.nowMoney || 0).toFixed(2) }}</div>
          <div class="asset-lbl">我的余额</div>
        </div>
        <div @click="router.push('/user/wallet?tab=integral')">
          <div class="asset-val">{{ profile?.integral || 0 }}</div>
          <div class="asset-lbl">我的积分</div>
        </div>
        <div @click="router.push('/user/coupon')">
          <div class="asset-val">{{ profile?.couponCount || 0 }}</div>
          <div class="asset-lbl">优惠券</div>
        </div>
      </div>
    </div>

    <!-- 我的订单 -->
    <div class="card-box" style="margin-top: 14px;">
      <div style="display: flex; justify-content: space-between; margin-bottom: 14px;">
        <strong>我的订单</strong>
        <a @click="router.push('/order/list?type=0')">全部订单 &gt;</a>
      </div>
      <div class="order-nav-grid">
        <div v-for="o in orderTabs" :key="o.type" class="order-nav-item" @click="router.push(`/order/list?type=${o.type}`)">
          <component :is="o.icon" style="font-size: 22px; color: var(--brand);" />
          <span>{{ o.label }}</span>
        </div>
      </div>
    </div>

    <!-- 我的服务 -->
    <div class="card-box" style="margin-top: 14px;">
      <strong style="display: block; margin-bottom: 14px;">我的服务</strong>
      <div class="service-grid">
        <div v-for="s in services" :key="s.path" class="service-item" @click="router.push(s.path)">
          <component :is="s.icon" style="font-size: 22px; color: #333;" />
          <span>{{ s.title }}</span>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import {
  WalletOutlined, CarOutlined, GiftOutlined, MessageOutlined,
  CustomerServiceOutlined, EnvironmentOutlined, HeartOutlined,
  CalendarOutlined, ShareAltOutlined, ShopOutlined, UserOutlined, CrownOutlined
} from '@ant-design/icons-vue'
import { useUserStore } from '@/stores/user'

const router = useRouter()
const userStore = useUserStore()
const profile = computed(() => userStore.profile)

const orderTabs = [
  { label: '待付款', type: 0, icon: WalletOutlined },
  { label: '待发货', type: 1, icon: ShopOutlined },
  { label: '待收货', type: 2, icon: CarOutlined },
  { label: '待评价', type: 3, icon: MessageOutlined },
  { label: '退货/售后', type: -3, icon: CustomerServiceOutlined }
]

const services = [
  { title: '地址管理', path: '/user/address', icon: EnvironmentOutlined },
  { title: '我的收藏', path: '/user/collect', icon: HeartOutlined },
  { title: '领券中心', path: '/coupon/center', icon: GiftOutlined },
  { title: '每日签到', path: '/user/sign', icon: CalendarOutlined },
  { title: '分销中心', path: '/user/spread', icon: ShareAltOutlined },
  { title: '会员等级', path: '/user/wallet?tab=vip', icon: CrownOutlined },
  { title: '自提门店', path: '/stores', icon: ShopOutlined },
  { title: '在线客服', path: '/service', icon: CustomerServiceOutlined },
  { title: '个人资料', path: '/user/profile', icon: UserOutlined }
]

onMounted(() => {
  if (userStore.isLoggedIn) userStore.refreshUser()
})
</script>

<style scoped>
.user-hero {
  background: linear-gradient(135deg, #e93323 0%, #ff6b4a 100%);
  color: #fff;
  border-radius: 12px;
  padding: 22px 20px;
}
.user-info {
  display: flex;
  align-items: center;
  gap: 14px;
  cursor: pointer;
}
.user-assets {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  margin-top: 20px;
  text-align: center;
  cursor: pointer;
}
.asset-val {
  font-size: 18px;
  font-weight: 700;
}
.asset-lbl {
  font-size: 12px;
  opacity: 0.85;
}
.order-nav-grid {
  display: grid;
  grid-template-columns: repeat(5, 1fr);
  text-align: center;
  gap: 8px;
}
.order-nav-item, .service-item {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 6px;
  padding: 10px 4px;
  cursor: pointer;
  font-size: 12px;
}
.service-grid {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: 10px;
}
</style>
