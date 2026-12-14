<template>
  <div class="bargain-record-page">
    <a-breadcrumb class="breadcrumb">
      <a-breadcrumb-item><router-link to="/">首页</router-link></a-breadcrumb-item>
      <a-breadcrumb-item><router-link to="/marketing/bargain">砍价免费拿</router-link></a-breadcrumb-item>
      <a-breadcrumb-item>我的砍价记录</a-breadcrumb-item>
    </a-breadcrumb>

    <div class="page-header">
      <h2>我的砍价记录</h2>
      <a-button @click="router.push('/marketing/bargain')">返回砍价专区</a-button>
    </div>

    <a-spin :spinning="loading">
      <div v-if="records.length" class="record-list">
        <div class="record-card" v-for="item in records" :key="item.id">
          <img :src="item.image || '/assets/placeholder.svg'" class="thumb" />
          <div class="info">
            <div class="title-row">
              <span class="title">{{ item.title }}</span>
              <a-tag :color="statusMap[item.status]?.color || 'default'">
                {{ statusMap[item.status]?.text || '未知' }}
              </a-tag>
            </div>
            <div class="price-meta">
              <span>原价 ¥{{ Number(item.price || 0).toFixed(2) }}</span>
              <span>最低可砍至 <b class="min-price">¥{{ Number(item.minPrice || 0).toFixed(2) }}</b></span>
              <span>已砍掉 <b class="cut-price">¥{{ Number(item.cutPrice || 0).toFixed(2) }}</b></span>
            </div>
            <div class="time-meta">发起时间：{{ formatTime(item.createdAt) }}</div>
          </div>
          <div class="actions">
            <a-button
              v-if="item.status === 1"
              type="primary"
              :loading="buyingId === item.id"
              @click="handleBuy(item)"
            >
              立即下单 (¥{{ currentPrice(item) }})
            </a-button>
            <a-button
              v-else-if="item.status === 3"
              type="primary"
              ghost
              @click="router.push('/order/list')"
            >
              查看订单
            </a-button>
            <a-button @click="router.push('/marketing/bargain')">再去砍一单</a-button>
          </div>
        </div>
      </div>
      <a-empty v-else description="暂无砍价记录">
        <a-button type="primary" @click="router.push('/marketing/bargain')">去挑选砍价商品</a-button>
      </a-empty>

      <div class="pager" v-if="total > size">
        <a-pagination
          v-model:current="page"
          :page-size="size"
          :total="total"
          @change="fetchRecords"
        />
      </div>
    </a-spin>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { getBargainRecord, buyBargain } from '@/api/front'

const router = useRouter()

const loading = ref(false)
const buyingId = ref(null)
const records = ref([])
const page = ref(1)
const size = ref(10)
const total = ref(0)

const statusMap = {
  1: { text: '进行中', color: 'processing' },
  2: { text: '已过期/失败', color: 'default' },
  3: { text: '已成单', color: 'success' }
}

function currentPrice(item) {
  const cur = Math.max(Number(item.minPrice || 0), Number(item.price || 0) - Number(item.cutPrice || 0))
  return cur.toFixed(2)
}

function formatTime(val) {
  if (!val) return '-'
  return new Date(val).toLocaleString()
}

async function fetchRecords() {
  loading.value = true
  try {
    const res = await getBargainRecord({ page: page.value, size: size.value })
    records.value = res?.items || res?.list || []
    total.value = res?.total || 0
  } finally {
    loading.value = false
  }
}

async function handleBuy(item) {
  buyingId.value = item.id
  try {
    const cartId = await buyBargain({
      bargainId: item.bargainId,
      bargainUserId: item.id
    })
    router.push({ path: '/order/confirm', query: { cartIds: cartId } })
  } finally {
    buyingId.value = null
  }
}

onMounted(fetchRecords)
</script>

<style scoped>
.bargain-record-page {
  max-width: 1000px;
  margin: 0 auto;
  padding: 20px 16px 48px;
}
.breadcrumb {
  margin-bottom: 16px;
}
.page-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
}
.page-header h2 {
  margin: 0;
}
.record-list {
  display: flex;
  flex-direction: column;
  gap: 14px;
}
.record-card {
  display: flex;
  align-items: center;
  gap: 16px;
  background: #fff;
  padding: 16px;
  border-radius: 12px;
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.04);
}
.thumb {
  width: 96px;
  height: 96px;
  border-radius: 8px;
  object-fit: cover;
}
.info {
  flex: 1;
}
.title-row {
  display: flex;
  align-items: center;
  gap: 10px;
  margin-bottom: 8px;
}
.title {
  font-size: 16px;
  font-weight: 600;
}
.price-meta {
  display: flex;
  gap: 18px;
  color: #666;
  font-size: 13px;
  margin-bottom: 6px;
}
.min-price {
  color: #ff4d4f;
}
.cut-price {
  color: #52c41a;
}
.time-meta {
  font-size: 12px;
  color: #999;
}
.actions {
  display: flex;
  flex-direction: column;
  gap: 8px;
}
.pager {
  margin-top: 24px;
  display: flex;
  justify-content: center;
}
@media (max-width: 768px) {
  .record-card {
    flex-direction: column;
    align-items: flex-start;
  }
  .actions {
    flex-direction: row;
    width: 100%;
  }
}
</style>
