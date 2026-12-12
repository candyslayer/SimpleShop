<template>
  <div class="page-container">
    <div class="card-box">
      <a-tabs v-model:activeKey="activeKey" @change="onTabChange">
        <a-tab-pane key="seckill" tab="限时秒杀" />
        <a-tab-pane key="group" tab="拼团活动" />
        <a-tab-pane key="bargain" tab="砍价活动" />
      </a-tabs>

      <a-alert
        type="info"
        show-icon
        :message="`${titleMap[activeKey]}专区`"
        description="当前后端暂未开启秒杀/拼团/砍价专项活动接口，已为您展示商城精选优惠商品。"
        style="margin-bottom: 16px;"
      />

      <div class="goods-grid" v-if="list.length">
        <div v-for="item in list" :key="item.id" class="goods-card" @click="router.push(`/goods/${item.id}`)">
          <img :src="item.image || '/assets/placeholder.svg'" class="goods-thumb" alt="" />
          <div class="goods-body">
            <div class="goods-title line-2">{{ item.storeName }}</div>
            <div class="goods-meta">
              <span class="price-text">¥{{ Number(item.price || 0).toFixed(2) }}</span>
              <a-tag color="red" style="margin: 0;">活动价</a-tag>
            </div>
          </div>
        </div>
      </div>
      <a-empty v-else description="暂无活动商品" />
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { getGroomList } from '@/api/front'

const route = useRoute()
const router = useRouter()
const activeKey = ref(route.params.type || 'seckill')
const list = ref([])

const titleMap = { seckill: '限时秒杀', group: '拼团活动', bargain: '砍价活动' }

function onTabChange(key) {
  router.replace(`/marketing/${key}`)
}

async function loadData() {
  const res = await getGroomList(2, { page: 1, size: 15 }).catch(() => ({ items: [] }))
  list.value = res?.items || res?.list || []
}

watch(() => route.params.type, (v) => { if (v) activeKey.value = v })
onMounted(loadData)
</script>
