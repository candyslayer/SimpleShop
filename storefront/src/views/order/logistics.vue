<template>
  <div class="page-container">
    <div class="card-box">
      <h3>物流轨迹</h3>
      <a-timeline v-if="steps.length">
        <a-timeline-item v-for="(s, idx) in steps" :key="idx">
          <div>{{ s.status || s.acceptStation || s.context }}</div>
          <div style="font-size: 12px; color: #999;">{{ s.time || s.acceptTime }}</div>
        </a-timeline-item>
      </a-timeline>
      <a-empty v-else description="暂无物流信息" />
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { getOrderExpress } from '@/api/front'

const route = useRoute()
const steps = ref([])

onMounted(async () => {
  const res = await getOrderExpress(route.params.id).catch(() => null)
  steps.value = res?.list || []
})
</script>
