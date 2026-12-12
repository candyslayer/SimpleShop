<template>
  <div class="page-container">
    <div class="card-box">
      <h3>自提门店列表</h3>
      <a-list :data-source="list">
        <template #renderItem="{ item }">
          <a-list-item>
            <a-list-item-meta :title="item.name" :description="`${item.address || ''} · 电话: ${item.phone || '-'}`" />
          </a-list-item>
        </template>
      </a-list>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { getStoreList } from '@/api/front'

const list = ref([])

onMounted(async () => {
  const res = await getStoreList({ page: 1, size: 50 }).catch(() => ({ items: [] }))
  list.value = res?.items || res?.list || []
})
</script>
