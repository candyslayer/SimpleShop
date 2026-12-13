<template>
  <div class="page-container">
    <div class="card-box">
      <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px;">
        <h3 style="margin: 0;">购物车 ({{ list.length }})</h3>
        <a-space v-if="selectedIds.length">
          <a-button size="small" @click="collectSelected">移入收藏</a-button>
          <a-button danger size="small" @click="removeSelected">删除选中</a-button>
        </a-space>
      </div>

      <template v-if="list.length">
        <div v-for="item in list" :key="item.id" class="cart-row">
          <a-checkbox :checked="selectedIds.includes(item.id)" @change="e => toggleOne(item.id, e.target.checked)" />
          <img :src="item.image || '/assets/placeholder.svg'" class="cart-img" alt="" @click="router.push(`/goods/${item.productId}`)" />
          <div class="cart-info">
            <div class="line-2" style="font-weight: 500;">{{ item.storeName }}</div>
            <div style="font-size: 12px; color: #999;">{{ item.suk || '默认规格' }}</div>
            <div class="price-text" style="margin-top: 4px;">¥{{ Number(item.price || 0).toFixed(2) }}</div>
          </div>
          <a-input-number v-model:value="item.cartNum" :min="1" :max="99" size="small" @change="val => changeNum(item, val)" />
        </div>

        <div class="cart-footer">
          <a-checkbox :checked="allChecked" @change="e => toggleAll(e.target.checked)">全选</a-checkbox>
          <div style="display: flex; align-items: center; gap: 14px;">
            <span>合计：<strong class="price-text" style="font-size: 18px;">¥{{ totalAmount.toFixed(2) }}</strong></span>
            <a-button type="primary" danger :disabled="!selectedIds.length" @click="goCheckout">去结算 ({{ selectedIds.length }})</a-button>
          </div>
        </div>
      </template>
      <a-empty v-else description="购物车还是空的">
        <a-button type="primary" danger @click="router.push('/goods')">去逛逛</a-button>
      </a-empty>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { getCartList, updateCartNum, deleteCart, addCollectBatch } from '@/api/front'
import { useUserStore } from '@/stores/user'

const router = useRouter()
const userStore = useUserStore()
const list = ref([])
const selectedIds = ref([])

const allChecked = computed(() => list.value.length > 0 && selectedIds.value.length === list.value.length)
const totalAmount = computed(() =>
  list.value
    .filter(i => selectedIds.value.includes(i.id))
    .reduce((sum, i) => sum + Number(i.price || 0) * Number(i.cartNum || 1), 0)
)

async function loadData() {
  const res = await getCartList({ isValid: true, page: 1, size: 50 })
  list.value = res?.items || res?.list || []
  selectedIds.value = list.value.map(i => i.id)
}

function toggleOne(id, checked) {
  if (checked && !selectedIds.value.includes(id)) selectedIds.value.push(id)
  else if (!checked) selectedIds.value = selectedIds.value.filter(i => i !== id)
}

function toggleAll(checked) {
  selectedIds.value = checked ? list.value.map(i => i.id) : []
}

async function changeNum(item, num) {
  await updateCartNum(item.id, num || 1)
  await userStore.refreshCartCount()
}

async function removeSelected() {
  await deleteCart(selectedIds.value.join(','))
  message.success('已删除')
  await userStore.refreshCartCount()
  await loadData()
}

async function collectSelected() {
  const productIds = list.value.filter(i => selectedIds.value.includes(i.id)).map(i => i.productId)
  if (!productIds.length) return
  await addCollectBatch({ id: productIds, category: 'product' })
  message.success('已移入收藏')
}

function goCheckout() {
  router.push(`/order/confirm?cartIds=${selectedIds.value.join(',')}&isNew=false`)
}

onMounted(loadData)
</script>

<style scoped>
.cart-row {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 12px 0;
  border-bottom: 1px solid #f2f2f2;
}
.cart-img {
  width: 72px;
  height: 72px;
  object-fit: cover;
  border-radius: 8px;
  cursor: pointer;
}
.cart-info {
  flex: 1;
}
.cart-footer {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-top: 16px;
}
</style>
