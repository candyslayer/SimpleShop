<template>
  <div class="page-container">
    <div class="card-box">
      <a-tabs v-model:activeKey="mode" @change="loadData">
        <a-tab-pane key="mine" tab="我的优惠券">
          <a-radio-group v-model:value="status" style="margin-bottom: 14px;" @change="loadData">
            <a-radio-button :value="0">未使用</a-radio-button>
            <a-radio-button :value="1">已使用</a-radio-button>
            <a-radio-button :value="2">已过期</a-radio-button>
          </a-radio-group>
          <div class="coupon-grid" v-if="myList.length">
            <div v-for="c in myList" :key="c.id" class="coupon-card">
              <div class="coupon-left">¥{{ c.money }}</div>
              <div class="coupon-right">
                <div style="font-weight: 600;">{{ c.name }}</div>
                <div style="font-size: 12px; color: #888;">满 ¥{{ c.minPrice }} 可用</div>
              </div>
            </div>
          </div>
          <a-empty v-else description="暂无优惠券" />
        </a-tab-pane>

        <a-tab-pane key="center" tab="领券中心">
          <div style="margin-bottom: 12px; text-align: right;" v-if="centerList.length">
            <a-button type="primary" danger size="small" @click="claimAll">一键领取全部</a-button>
          </div>
          <div class="coupon-grid" v-if="centerList.length">
            <div v-for="c in centerList" :key="c.id" class="coupon-card">
              <div class="coupon-left">¥{{ c.money }}</div>
              <div class="coupon-right" style="flex: 1;">
                <div style="font-weight: 600;">{{ c.name }}</div>
                <div style="font-size: 12px; color: #888;">满 ¥{{ c.minPrice }} 可用</div>
              </div>
              <a-button type="primary" danger size="small" @click="claim(c.id)">领取</a-button>
            </div>
          </div>
          <a-empty v-else description="暂无可领优惠券" />
        </a-tab-pane>
      </a-tabs>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { message } from 'ant-design-vue'
import { getMyCoupons, getCouponCenter, receiveCoupon, receiveCouponBatch } from '@/api/front'

const route = useRoute()
const mode = ref(route.path.includes('center') ? 'center' : 'mine')
const status = ref(0)
const myList = ref([])
const centerList = ref([])

async function loadData() {
  if (mode.value === 'mine') {
    const res = await getMyCoupons({ status: status.value, page: 1, size: 50 }).catch(() => ({ items: [] }))
    myList.value = res?.items || res?.list || []
  } else {
    const res = await getCouponCenter({ page: 1, size: 50 }).catch(() => ({ items: [] }))
    centerList.value = res?.items || res?.list || []
  }
}

async function claim(id) {
  await receiveCoupon(id)
  message.success('领取成功')
  loadData()
}

async function claimAll() {
  const ids = centerList.value.map(c => c.id)
  if (!ids.length) return
  await receiveCouponBatch(ids)
  message.success('已批量领取')
  loadData()
}

onMounted(loadData)
</script>

<style scoped>
.coupon-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
  gap: 12px;
}
.coupon-card {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 14px;
  border-radius: 8px;
  border: 1px solid #ffd8d6;
  background: #fff8f7;
}
.coupon-left {
  font-size: 22px;
  font-weight: 700;
  color: var(--brand);
  min-width: 68px;
  text-align: center;
}
</style>
