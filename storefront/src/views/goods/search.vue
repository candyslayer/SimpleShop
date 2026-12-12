<template>
  <div class="page-container">
    <div class="card-box">
      <a-input-search
        v-model:value="kw"
        placeholder="搜索商品名称或关键词"
        enter-button="搜索"
        size="large"
        @search="goSearch"
      />
      <div style="margin-top: 20px;" v-if="hotList.length">
        <div style="margin-bottom: 10px; font-weight: 600;">热门搜索</div>
        <a-space wrap>
          <a-tag v-for="item in hotList" :key="item.title || item" style="cursor: pointer; padding: 4px 12px;" @click="goSearch(item.title || item)">
            {{ item.title || item }}
          </a-tag>
        </a-space>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { getHotKeywords } from '@/api/front'

const router = useRouter()
const kw = ref('')
const hotList = ref([])

function goSearch(val) {
  const q = (val || '').trim()
  router.push(q ? `/goods?keyword=${encodeURIComponent(q)}` : '/goods')
}

onMounted(async () => {
  hotList.value = (await getHotKeywords().catch(() => [])) || []
})
</script>
