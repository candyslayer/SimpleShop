<template>
  <div class="page-container">
    <a-carousel v-if="banners.length" autoplay style="margin-bottom: 14px; border-radius: 10px; overflow: hidden;">
      <div v-for="(b, idx) in banners" :key="idx" @click="openArticle(b.id)">
        <img :src="b.imageInput || '/assets/placeholder.svg'" style="width: 100%; height: 220px; object-fit: cover; cursor: pointer;" alt="" />
      </div>
    </a-carousel>

    <div class="card-box">
      <a-tabs v-model:activeKey="activeCat" @change="loadList">
        <a-tab-pane v-for="c in categories" :key="c.id" :tab="c.name" />
      </a-tabs>

      <a-list :data-source="list">
        <template #renderItem="{ item }">
          <a-list-item style="cursor: pointer;" @click="openArticle(item.id)">
            <a-list-item-meta :title="item.title" :description="item.synopsis" />
            <template #extra v-if="item.imageInput">
              <img :src="item.imageInput" style="width: 100px; height: 68px; object-fit: cover; border-radius: 6px;" alt="" />
            </template>
          </a-list-item>
        </template>
      </a-list>
    </div>

    <a-drawer v-model:open="drawerOpen" :title="article?.title || '资讯详情'" width="600">
      <div v-if="article" v-html="article.content" />
    </a-drawer>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { getArticleCategories, getArticleList, getArticleHot, getArticleBanners, getArticleInfo } from '@/api/front'

const categories = ref([])
const banners = ref([])
const activeCat = ref('')
const list = ref([])
const drawerOpen = ref(false)
const article = ref(null)

async function loadList() {
  if (!activeCat.value) {
    list.value = (await getArticleHot().catch(() => [])) || []
  } else {
    const res = await getArticleList(activeCat.value, { page: 1, size: 20 }).catch(() => ({ items: [] }))
    list.value = res?.items || res?.list || []
  }
}

async function openArticle(id) {
  article.value = await getArticleInfo(id)
  drawerOpen.value = true
}

onMounted(async () => {
  const [cats, bns] = await Promise.all([
    getArticleCategories().catch(() => []),
    getArticleBanners().catch(() => [])
  ])
  categories.value = cats || []
  banners.value = Array.isArray(bns) ? bns : (bns?.items || [])
  if (categories.value.length) activeCat.value = categories.value[0].id
  await loadList()
})
</script>
