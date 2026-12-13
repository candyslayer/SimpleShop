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
          <div v-for="item in seckillList" :key="item.id" class="goods-card" @click="router.push(`/goods/${item.productId}`)">
            <img :src="item.image || '/assets/placeholder.svg'" class="goods-thumb" alt="" />
            <div class="goods-body">
              <div class="goods-title line-2">{{ item.title }}</div>
              <div class="goods-meta">
                <span class="price-text">¥{{ Number(item.price || 0).toFixed(2) }}</span>
                <span class="ot-price">¥{{ Number(item.otPrice || 0).toFixed(2) }}</span>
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
          <div v-for="item in combList" :key="item.id" class="goods-card" @click="router.push(`/goods/${item.productId}`)">
            <img :src="item.image || '/assets/placeholder.svg'" class="goods-thumb" alt="" />
            <div class="goods-body">
              <div class="goods-title line-2">
                <a-tag color="purple">{{ item.people }}人团</a-tag>{{ item.title }}
              </div>
              <div class="goods-meta">
                <span class="price-text">¥{{ Number(item.price || 0).toFixed(2) }}</span>
                <span class="ot-price">¥{{ Number(item.otPrice || 0).toFixed(2) }}</span>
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
        <div class="goods-grid" v-if="bargainList.length">
          <div v-for="item in bargainList" :key="item.id" class="goods-card">
            <img :src="item.image || '/assets/placeholder.svg'" class="goods-thumb" alt="" @click="router.push(`/goods/${item.productId}`)" />
            <div class="goods-body">
              <div class="goods-title line-2" @click="router.push(`/goods/${item.productId}`)">{{ item.title }}</div>
              <div class="goods-meta">
                <span class="price-text">最低 ¥{{ Number(item.minPrice || 0).toFixed(2) }}</span>
                <a-button type="primary" danger size="small" @click="onStartBargain(item)">发起砍价</a-button>
              </div>
            </div>
          </div>
        </div>
        <a-empty v-else description="暂无砍价活动商品">
          <a-button type="primary" danger @click="router.push('/goods')">逛逛商城热销</a-button>
        </a-empty>
      </template>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import {
  getSeckillHeader, getSeckillList,
  getCombinationList, getBargainList, startBargain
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

function onTabChange(key) {
  router.replace(`/marketing/${key}`)
  loadData()
}

async function loadSeckillList() {
  if (!activeSlotId.value) return
  const res = await getSeckillList(activeSlotId.value, { page: 1, size: 20 }).catch(() => ({ items: [] }))
  seckillList.value = res?.items || []
}

async function onStartBargain(item) {
  if (!userStore.isLoggedIn) return router.push('/login')
  const res = await startBargain({ bargainId: item.id })
  message.success(`已发起砍价，当前待砍金额 ¥${Number(res?.remainPrice ?? item.price).toFixed(2)}`)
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
