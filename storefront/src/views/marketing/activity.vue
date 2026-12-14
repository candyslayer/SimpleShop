<template>
  <div class="page-container">
    <div class="card-box">
      <a-tabs v-model:activeKey="activeKey" @change="onTabChange">
        <a-tab-pane key="seckill" tab="限时秒杀" />
        <a-tab-pane key="group" tab="拼团活动" />
        <a-tab-pane key="bargain" tab="砍价活动" />
      </a-tabs>

      <!-- 1. 秒杀 -->
      <template v-if="activeKey === 'seckill'">
        <div v-if="seckillSlots.length" style="margin-bottom: 14px;">
          <a-radio-group v-model:value="activeSlotId" button-style="solid" @change="loadSeckillList">
            <a-radio-button v-for="s in seckillSlots" :key="s.id" :value="s.id">
              {{ s.timeText }} ({{ slotStatusMap[s.status] || '已结束' }})
            </a-radio-button>
          </a-radio-group>
        </div>
        <div class="goods-grid" v-if="seckillList.length">
          <div v-for="item in seckillList" :key="item.id" class="goods-card">
            <img :src="item.image || '/assets/placeholder.svg'" class="goods-thumb" alt="" @click="router.push(`/marketing/seckill/${item.id}`)" />
            <div class="goods-body">
              <div class="goods-title line-2" @click="router.push(`/marketing/seckill/${item.id}`)">{{ item.title }}</div>
              <div class="goods-meta">
                <div>
                  <span class="price-text">¥{{ Number(item.price || 0).toFixed(2) }}</span>
                  <span class="ot-price" style="margin-left: 4px;">¥{{ Number(item.otPrice || 0).toFixed(2) }}</span>
                </div>
                <a-button type="primary" danger size="small" @click="onBuySeckill(item)">立即抢购</a-button>
              </div>
            </div>
          </div>
        </div>
        <a-empty v-else description="当前时段暂无秒杀商品">
          <a-button type="primary" danger @click="router.push('/goods')">逛逛商城热销</a-button>
        </a-empty>
      </template>

      <!-- 2. 拼团 -->
      <template v-else-if="activeKey === 'group'">
        <div class="goods-grid" v-if="combList.length">
          <div v-for="item in combList" :key="item.id" class="goods-card">
            <img :src="item.image || '/assets/placeholder.svg'" class="goods-thumb" alt="" @click="router.push(`/marketing/group/${item.id}`)" />
            <div class="goods-body">
              <div class="goods-title line-2" @click="router.push(`/marketing/group/${item.id}`)">
                <a-tag color="purple">{{ item.people }}人团</a-tag>{{ item.title }}
              </div>
              <div class="goods-meta">
                <div>
                  <span class="price-text">¥{{ Number(item.price || 0).toFixed(2) }}</span>
                  <span class="ot-price" style="margin-left: 4px;">¥{{ Number(item.otPrice || 0).toFixed(2) }}</span>
                </div>
                <a-button type="primary" danger size="small" @click="router.push(`/marketing/group/${item.id}`)">去拼团</a-button>
              </div>
            </div>
          </div>
        </div>
        <a-empty v-else description="暂无拼团活动商品">
          <a-button type="primary" danger @click="router.push('/goods')">逛逛商城热销</a-button>
        </a-empty>
      </template>

      <!-- 3. 砍价 -->
      <template v-else>
        <div style="display: flex; justify-content: flex-end; margin-bottom: 12px;">
          <a-button type="primary" ghost size="small" @click="router.push('/marketing/bargain/record')">
            我的砍价记录
          </a-button>
        </div>
        <div class="goods-grid" v-if="bargainList.length">
          <div v-for="item in bargainList" :key="item.id" class="goods-card">
            <img :src="item.image || '/assets/placeholder.svg'" class="goods-thumb" alt="" @click="router.push(`/marketing/seckill/${item.id}`)" />
            <div class="goods-body">
              <div class="goods-title line-2" @click="router.push(`/marketing/seckill/${item.id}`)">{{ item.title }}</div>
              <div class="goods-meta">
                <span class="price-text">最低 ¥{{ Number(item.minPrice || 0).toFixed(2) }}</span>
                <a-button type="primary" danger size="small" @click="openBargainModal(item)">砍价购买</a-button>
              </div>
            </div>
          </div>
        </div>
        <a-empty v-else description="暂无砍价活动商品">
          <a-button type="primary" danger @click="router.push('/goods')">逛逛商城热销</a-button>
        </a-empty>
      </template>
    </div>

    <!-- 拼团详情与参团弹窗 -->
    <a-modal v-model:open="combModal" :title="combDetail?.productInfo?.title || '拼团详情'" width="560px" :footer="null">
      <template v-if="combDetail">
        <div style="display: flex; gap: 14px; align-items: center; margin-bottom: 16px;">
          <img :src="combDetail.productInfo.image || '/assets/placeholder.svg'" style="width: 80px; height: 80px; object-fit: cover; border-radius: 8px;" alt="" />
          <div style="flex: 1;">
            <div style="font-weight: 600;">{{ combDetail.productInfo.title }}</div>
            <div style="margin-top: 6px;">
              <a-tag color="purple">{{ combDetail.productInfo.people }}人团</a-tag>
              <span class="price-text" style="font-size: 18px;">¥{{ Number(combDetail.productInfo.price).toFixed(2) }}</span>
            </div>
          </div>
          <a-button type="primary" danger @click="onBuyComb(combDetail.productInfo.id, null)">一键开团</a-button>
        </div>

        <a-divider v-if="combDetail.pinkList?.length">正在拼团（可直接参团）</a-divider>
        <a-list v-if="combDetail.pinkList?.length" :data-source="combDetail.pinkList" size="small">
          <template #renderItem="{ item }">
            <a-list-item>
              <a-list-item-meta :title="item.nickname || '团长'" :description="`还差 ${item.lackCount} 人成团`" />
              <a-button type="primary" size="small" @click="onBuyComb(combDetail.productInfo.id, item.id)">去参团</a-button>
            </a-list-item>
          </template>
        </a-list>
      </template>
    </a-modal>

    <!-- 砍价详情与助力弹窗 -->
    <a-modal v-model:open="bargainModal" :title="bargainDetail?.productInfo?.title || '砍价详情'" width="560px" :footer="null">
      <template v-if="bargainDetail">
        <div style="display: flex; gap: 14px; align-items: center; margin-bottom: 16px;">
          <img :src="bargainDetail.productInfo.image || '/assets/placeholder.svg'" style="width: 80px; height: 80px; object-fit: cover; border-radius: 8px;" alt="" />
          <div style="flex: 1;">
            <div style="font-weight: 600;">{{ bargainDetail.productInfo.title }}</div>
            <div style="margin-top: 6px; font-size: 13px; color: #666;">
              原价 ¥{{ Number(bargainDetail.productInfo.price).toFixed(2) }} · 最低 ¥{{ Number(bargainDetail.productInfo.minPrice).toFixed(2) }}
            </div>
          </div>
        </div>

        <div v-if="bargainDetail.userBargain" class="card-box" style="background: #fff5f5; margin-bottom: 14px;">
          <div style="display: flex; justify-content: space-between; align-items: center;">
            <div>
              <div>已砍 <strong class="price-text">¥{{ Number(bargainDetail.userBargain.cutPrice).toFixed(2) }}</strong></div>
              <div style="margin-top: 4px;">当前购买价：<strong class="price-text" style="font-size: 18px;">¥{{ Number(bargainDetail.userBargain.remainPrice).toFixed(2) }}</strong></div>
            </div>
            <a-space>
              <a-button v-if="bargainDetail.userBargain.status === 1" @click="onHelpBargain">帮砍一刀</a-button>
              <a-button type="primary" danger @click="onBuyBargain">立即购买</a-button>
            </a-space>
          </div>
        </div>
        <a-button v-else type="primary" danger block @click="onStartBargainInside">发起砍价</a-button>

        <a-list v-if="bargainDetail.userBargain?.helps?.length" header="砍价助力榜" :data-source="bargainDetail.userBargain.helps" size="small">
          <template #renderItem="{ item }">
            <a-list-item>
              <a-list-item-meta :title="item.nickname || '好友助力'" />
              <span class="price-text">-¥{{ Number(item.price).toFixed(2) }}</span>
            </a-list-item>
          </template>
        </a-list>
      </template>
    </a-modal>
  </div>
</template>

<script setup>
import { ref, onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import {
  getSeckillHeader, getSeckillList, buySeckill,
  getCombinationList, getCombinationDetail, buyCombination,
  getBargainList, getBargainDetail, startBargain, helpBargain, buyBargain
} from '@/api/front'
import { useUserStore } from '@/stores/user'

const route = useRoute()
const router = useRouter()
const userStore = useUserStore()
const activeKey = ref(route.params.type || 'seckill')

const slotStatusMap = { 0: '已结束', 1: '抢购中', 2: '即将开始' }
const seckillSlots = ref([])
const activeSlotId = ref(null)
const seckillList = ref([])
const combList = ref([])
const bargainList = ref([])

const combModal = ref(false)
const combDetail = ref(null)

const bargainModal = ref(false)
const bargainDetail = ref(null)

function onTabChange(key) {
  router.replace(`/marketing/${key}`)
  loadData()
}

async function loadSeckillList() {
  if (!activeSlotId.value) return
  const res = await getSeckillList(activeSlotId.value, { page: 1, size: 20 }).catch(() => ({ items: [] }))
  seckillList.value = res?.items || []
}

async function onBuySeckill(item) {
  if (!userStore.isLoggedIn) return router.push('/login')
  const cartId = await buySeckill({ seckillId: item.id, cartNum: 1 })
  router.push(`/order/confirm?cartIds=${cartId}&isNew=true`)
}

async function openCombModal(item) {
  combDetail.value = await getCombinationDetail(item.id)
  combModal.value = true
}

async function onBuyComb(combinationId, pinkId) {
  if (!userStore.isLoggedIn) return router.push('/login')
  const cartId = await buyCombination({ combinationId, pinkId: pinkId || undefined, cartNum: 1 })
  combModal.value = false
  router.push(`/order/confirm?cartIds=${cartId}&isNew=true`)
}

async function openBargainModal(item) {
  if (!userStore.isLoggedIn) return router.push('/login')
  await startBargain({ bargainId: item.id }).catch(() => null)
  bargainDetail.value = await getBargainDetail(item.id)
  bargainModal.value = true
}

async function onStartBargainInside() {
  const id = bargainDetail.value?.productInfo?.id
  if (!id) return
  await startBargain({ bargainId: id })
  bargainDetail.value = await getBargainDetail(id)
}

async function onHelpBargain() {
  const bu = bargainDetail.value?.userBargain
  if (!bu) return
  const res = await helpBargain({ bargainId: bu.bargainId, bargainUserId: bu.id })
  message.success(`成功砍掉 ¥${Number(res?.cutPrice || 0).toFixed(2)}`)
  bargainDetail.value = await getBargainDetail(bu.bargainId)
}

async function onBuyBargain() {
  const bu = bargainDetail.value?.userBargain
  if (!bu) return
  const cartId = await buyBargain({ bargainId: bu.bargainId, bargainUserId: bu.id })
  bargainModal.value = false
  router.push(`/order/confirm?cartIds=${cartId}&isNew=true`)
}

async function loadData() {
  if (activeKey.value === 'seckill') {
    const slots = (await getSeckillHeader().catch(() => [])) || []
    seckillSlots.value = slots
    if (slots.length) {
      const current = slots.find(s => s.status === 1) || slots[0]
      activeSlotId.value = current.id
      await loadSeckillList()
    } else {
      seckillList.value = []
    }
  } else if (activeKey.value === 'group') {
    const res = await getCombinationList({ page: 1, size: 20 }).catch(() => ({ items: [] }))
    combList.value = res?.items || []
  } else {
    const res = await getBargainList({ page: 1, size: 20 }).catch(() => ({ items: [] }))
    bargainList.value = res?.items || []
  }
}

watch(() => route.params.type, (v) => {
  if (v && v !== activeKey.value) {
    activeKey.value = v
    loadData()
  }
})
onMounted(loadData)
</script>
