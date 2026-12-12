<template>
  <div class="page-container">
    <div class="card-box" style="margin-bottom: 14px;">
      <a-form layout="inline">
        <a-form-item>
          <a-input-search v-model:value="query.keyword" placeholder="搜索商品" style="width: 240px" allow-clear @search="handleSearch" />
        </a-form-item>
        <a-form-item>
          <a-space>
            <a-button :type="sortMode === 'default' ? 'primary' : 'default'" @click="setSort('default')">综合</a-button>
            <a-button :type="sortMode === 'sales' ? 'primary' : 'default'" @click="setSort('sales')">销量</a-button>
            <a-button :type="sortMode === 'priceAsc' ? 'primary' : 'default'" @click="setSort('priceAsc')">价格↑</a-button>
            <a-button :type="sortMode === 'priceDesc' ? 'primary' : 'default'" @click="setSort('priceDesc')">价格↓</a-button>
          </a-space>
        </a-form-item>
      </a-form>
    </div>

    <a-spin :spinning="loading">
      <div v-if="list.length" class="goods-grid">
        <div v-for="item in list" :key="item.id" class="goods-card" @click="router.push(`/goods/${item.id}`)">
          <img :src="item.image || '/assets/placeholder.svg'" class="goods-thumb" alt="" />
          <div class="goods-body">
            <div class="goods-title line-2">{{ item.storeName }}</div>
            <div class="goods-meta">
              <span class="price-text">¥{{ Number(item.price || 0).toFixed(2) }}</span>
              <span style="font-size: 12px; color: #999;">已售 {{ item.sales || 0 }}</span>
            </div>
          </div>
        </div>
      </div>
      <a-empty v-else description="暂无商品" style="margin: 40px 0;" />
    </a-spin>

    <div style="text-align: center; margin-top: 20px;" v-if="total > query.size">
      <a-pagination v-model:current="query.page" :page-size="query.size" :total="total" @change="loadData" />
    </div>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { getProducts } from '@/api/front'

const route = useRoute()
const router = useRouter()
const list = ref([])
const total = ref(0)
const loading = ref(false)
const sortMode = ref('default')
const query = reactive({ cid: undefined, keyword: '', news: undefined, priceOrder: undefined, salesOrder: undefined, page: 1, size: 20 })

function syncFromRoute() {
  query.cid = route.query.cid || undefined
  query.keyword = route.query.keyword || ''
  query.news = route.query.news === '1' ? true : undefined
  query.page = 1
}

function setSort(mode) {
  sortMode.value = mode
  query.priceOrder = mode === 'priceAsc' ? 'asc' : mode === 'priceDesc' ? 'desc' : undefined
  query.salesOrder = mode === 'sales' ? 'desc' : undefined
  handleSearch()
}

function handleSearch() {
  query.page = 1
  loadData()
}

async function loadData() {
  loading.value = true
  try {
    const res = await getProducts({
      cid: query.cid,
      keyword: query.keyword || undefined,
      news: query.news,
      priceOrder: query.priceOrder,
      salesOrder: query.salesOrder,
      page: query.page,
      size: query.size
    })
    list.value = res?.items || res?.list || []
    total.value = res?.total || 0
  } finally {
    loading.value = false
  }
}

watch(() => route.query, () => { syncFromRoute(); loadData() })
onMounted(() => { syncFromRoute(); loadData() })
</script>
