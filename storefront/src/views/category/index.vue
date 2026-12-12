<template>
  <div class="page-container">
    <div class="cate-layout">
      <aside class="cate-left">
        <div
          v-for="cat in tree"
          :key="cat.id"
          class="cate-left-item"
          :class="{ active: activeId === cat.id }"
          @click="activeId = cat.id"
        >
          {{ cat.name }}
        </div>
      </aside>
      <section class="cate-right card-box">
        <div class="cate-right-head">
          <span>{{ currentCat?.name || '全部分类' }}</span>
          <a v-if="currentCat" @click="router.push(`/goods?cid=${currentCat.id}`)">查看全部 &gt;</a>
        </div>
        <div class="cate-children" v-if="currentCat?.child?.length">
          <div v-for="sub in currentCat.child" :key="sub.id" class="cate-sub-item" @click="router.push(`/goods?cid=${sub.id}`)">
            <img :src="sub.extra || sub.url || '/assets/placeholder.svg'" alt="" />
            <span>{{ sub.name }}</span>
          </div>
        </div>
        <a-empty v-else description="暂无子分类" />
      </section>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { getCategoryTree } from '@/api/front'

const router = useRouter()
const tree = ref([])
const activeId = ref(null)

const currentCat = computed(() => tree.value.find(c => c.id === activeId.value) || tree.value[0])

onMounted(async () => {
  tree.value = (await getCategoryTree().catch(() => [])) || []
  if (tree.value.length) activeId.value = tree.value[0].id
})
</script>

<style scoped>
.cate-layout {
  display: flex;
  gap: 14px;
  min-height: 70vh;
}
.cate-left {
  width: 180px;
  background: #fff;
  border-radius: 10px;
  overflow: hidden;
  flex-shrink: 0;
}
.cate-left-item {
  padding: 14px 16px;
  cursor: pointer;
  border-left: 3px solid transparent;
}
.cate-left-item.active {
  background: #fff5f5;
  color: var(--brand);
  border-left-color: var(--brand);
  font-weight: 600;
}
.cate-right {
  flex: 1;
}
.cate-right-head {
  display: flex;
  justify-content: space-between;
  margin-bottom: 16px;
  font-weight: 600;
}
.cate-children {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: 16px;
}
.cate-sub-item {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 6px;
  cursor: pointer;
  padding: 8px;
  border-radius: 8px;
}
.cate-sub-item:hover {
  background: #fafafa;
}
.cate-sub-item img {
  width: 64px;
  height: 64px;
  object-fit: cover;
  border-radius: 8px;
}
@media (max-width: 767px) {
  .cate-left {
    width: 100px;
  }
  .cate-children {
    grid-template-columns: repeat(3, 1fr);
  }
}
</style>
