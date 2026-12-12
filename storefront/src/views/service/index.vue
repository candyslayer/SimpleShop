<template>
  <div class="page-container">
    <div class="card-box">
      <h3>在线客服</h3>
      <div class="service-layout">
        <div class="service-list">
          <div
            v-for="s in staffList"
            :key="s.uid || s.id"
            class="staff-item"
            :class="{ active: activeUid === (s.uid || s.id) }"
            @click="selectStaff(s)"
          >
            <a-avatar :src="s.avatar">{{ (s.nickname || '客').slice(0, 1) }}</a-avatar>
            <span>{{ s.nickname || s.wxName || '在线客服' }}</span>
          </div>
          <a-empty v-if="!staffList.length" description="暂无在线客服" />
        </div>
        <div class="chat-panel">
          <div class="chat-messages">
            <div v-for="(m, idx) in records" :key="idx" class="chat-msg">
              <div class="chat-meta">{{ m.nickname || '客服' }} · {{ m.addTime || m.createdAt || '' }}</div>
              <div class="chat-bubble">{{ m.msn || m.content }}</div>
            </div>
            <a-empty v-if="!records.length" description="暂无聊天记录" />
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { getServiceList, getServiceRecord } from '@/api/front'

const staffList = ref([])
const activeUid = ref(null)
const records = ref([])

async function selectStaff(s) {
  activeUid.value = s.uid || s.id
  const res = await getServiceRecord(activeUid.value, { page: 1, size: 30 }).catch(() => ({ items: [] }))
  records.value = res?.items || res?.list || []
}

onMounted(async () => {
  const res = await getServiceList().catch(() => [])
  staffList.value = Array.isArray(res) ? res : (res?.items || [])
  if (staffList.value.length) await selectStaff(staffList.value[0])
})
</script>

<style scoped>
.service-layout {
  display: flex;
  gap: 16px;
  min-height: 420px;
}
.service-list {
  width: 200px;
  border-right: 1px solid #f0f0f0;
  padding-right: 12px;
}
.staff-item {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 10px;
  border-radius: 8px;
  cursor: pointer;
}
.staff-item.active, .staff-item:hover {
  background: #fff5f5;
}
.chat-panel {
  flex: 1;
  display: flex;
  flex-direction: column;
}
.chat-messages {
  flex: 1;
  padding: 10px;
  background: #fafafa;
  border-radius: 8px;
}
.chat-msg {
  margin-bottom: 12px;
}
.chat-meta {
  font-size: 12px;
  color: #999;
  margin-bottom: 4px;
}
.chat-bubble {
  display: inline-block;
  background: #fff;
  padding: 8px 12px;
  border-radius: 8px;
  border: 1px solid #eee;
}
@media (max-width: 767px) {
  .service-layout {
    flex-direction: column;
  }
  .service-list {
    width: 100%;
    border-right: none;
    border-bottom: 1px solid #f0f0f0;
    padding-bottom: 10px;
  }
}
</style>
