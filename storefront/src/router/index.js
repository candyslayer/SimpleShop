import { createRouter, createWebHistory } from 'vue-router'
import ShopLayout from '@/layouts/ShopLayout.vue'
import { getFrontToken } from '@/utils/request'

const routes = [
  {
    path: '/',
    component: ShopLayout,
    children: [
      { path: '', component: () => import('@/views/home/index.vue'), meta: { title: '首页' } },
      { path: 'category', component: () => import('@/views/category/index.vue'), meta: { title: '商品分类' } },
      { path: 'search', component: () => import('@/views/goods/search.vue'), meta: { title: '搜索商品' } },
      { path: 'goods', component: () => import('@/views/goods/list.vue'), meta: { title: '商品列表' } },
      { path: 'goods/:id', component: () => import('@/views/goods/detail.vue'), meta: { title: '商品详情' } },
      { path: 'cart', component: () => import('@/views/cart/index.vue'), meta: { title: '购物车', auth: true } },
      { path: 'order/confirm', component: () => import('@/views/order/confirm.vue'), meta: { title: '确认订单', auth: true } },
      { path: 'order/pay', component: () => import('@/views/order/pay.vue'), meta: { title: '订单支付', auth: true } },
      { path: 'order/list', component: () => import('@/views/order/list.vue'), meta: { title: '我的订单', auth: true } },
      { path: 'order/detail/:id', component: () => import('@/views/order/detail.vue'), meta: { title: '订单详情', auth: true } },
      { path: 'order/logistics/:id', component: () => import('@/views/order/logistics.vue'), meta: { title: '物流信息', auth: true } },
      { path: 'order/refund/:id', component: () => import('@/views/order/refund.vue'), meta: { title: '申请退货', auth: true } },
      { path: 'order/comment/:id', component: () => import('@/views/order/comment.vue'), meta: { title: '发表评价', auth: true } },
      { path: 'login', component: () => import('@/views/login/index.vue'), meta: { title: '登录' } },
      { path: 'user', component: () => import('@/views/user/index.vue'), meta: { title: '个人中心' } },
      { path: 'user/profile', component: () => import('@/views/user/profile.vue'), meta: { title: '个人资料', auth: true } },
      { path: 'user/address', component: () => import('@/views/user/address.vue'), meta: { title: '地址管理', auth: true } },
      { path: 'user/collect', component: () => import('@/views/user/collect.vue'), meta: { title: '我的收藏', auth: true } },
      { path: 'user/coupon', component: () => import('@/views/user/coupon.vue'), meta: { title: '我的优惠券', auth: true } },
      { path: 'coupon/center', component: () => import('@/views/user/coupon.vue'), meta: { title: '领券中心' } },
      { path: 'user/wallet', component: () => import('@/views/user/wallet.vue'), meta: { title: '我的账户', auth: true } },
      { path: 'user/sign', component: () => import('@/views/user/sign.vue'), meta: { title: '每日签到', auth: true } },
      { path: 'user/spread', component: () => import('@/views/user/spread.vue'), meta: { title: '分销中心', auth: true } },
      { path: 'news', component: () => import('@/views/news/index.vue'), meta: { title: '商城资讯' } },
      { path: 'stores', component: () => import('@/views/stores/index.vue'), meta: { title: '自提门店' } },
      { path: 'service', component: () => import('@/views/service/index.vue'), meta: { title: '在线客服', auth: true } },
      { path: 'marketing/seckill/:id', component: () => import('@/views/marketing/seckill-detail.vue'), meta: { title: '秒杀详情' } },
      { path: 'marketing/group/:id', component: () => import('@/views/marketing/combination-detail.vue'), meta: { title: '拼团详情' } },
      { path: 'marketing/pink/:id', component: () => import('@/views/marketing/pink.vue'), meta: { title: '拼团进度' } },
      { path: 'marketing/bargain/record', component: () => import('@/views/marketing/bargain-record.vue'), meta: { title: '我的砍价记录', auth: true } },
      { path: 'marketing/:type?', component: () => import('@/views/marketing/activity.vue'), meta: { title: '活动专区' } }
    ]
  }
]

const router = createRouter({
  history: createWebHistory(),
  routes
})

router.beforeEach((to) => {
  if (to.meta?.auth && !getFrontToken()) {
    return `/login?redirect=${encodeURIComponent(to.fullPath)}`
  }
})

export default router
