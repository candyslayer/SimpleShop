<template>
  <div class="page-container">
    <div class="card-box">
      <h3>我的收藏</h3>
      <div v-if="list.length" class="goods-grid">
        <div v-for="item in list" :key="item.id" class="goods-card">
          <img :src="item.image || '/assets/placeholder.svg'" class="goods-thumb" alt="" @click="router.push(`/goods/${item.productId || item.id}`)" />
          <div class="goods-body">
            <div class="goods-title line-2" @click="router.push(`/goods/${item.productId || item.id}`)">{{ item.storeName }}</div>
            <div class="goods-meta">
              <span class="price-text">¥{{ Number(item.price || 0).toFixed(2) }}</span>
              <a-button type="link" size="small" danger @click="remove(item)">取消收藏</a-button>
            </div>
          </div>
        </div>
      </div>
      <a-empty v-else description="暂无收藏商品" />
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { getCollectList, delCollect } from '@/api/front'

const router = useRouter()
const list = ref([])

async function loadData() {
  const res = await getCollectList({ page: 1, size: 50 })
  list.value = res?.items || res?.list || []
}

async function remove(item) {
  await delCollect({ id: item.productId || item.id, category: 'product' })
  message.success('已取消收藏')
  loadData()
}

onMounted(loadData)
</script>
