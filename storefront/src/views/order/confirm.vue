<template>
  <div class="page-container" v-if="orderData">
    <div class="card-box" style="margin-bottom: 14px;">
      <a-radio-group v-model:value="shippingType" @change="recompute">
        <a-radio-button :value="1">快递配送</a-radio-button>
        <a-radio-button :value="2">到店自提</a-radio-button>
      </a-radio-group>

      <div v-if="shippingType === 1" style="margin-top: 14px;">
        <div v-if="selectedAddr" style="display: flex; justify-content: space-between; align-items: center;">
          <div>
            <strong>{{ selectedAddr.realName }}</strong> {{ selectedAddr.phone }}
            <div style="color: #666; margin-top: 4px;">{{ selectedAddr.province }}{{ selectedAddr.city }}{{ selectedAddr.district }} {{ selectedAddr.detail }}</div>
          </div>
          <a-button type="link" @click="addrModal = true">更换地址</a-button>
        </div>
        <a-button v-else type="dashed" block @click="router.push('/user/address')">+ 添加收货地址</a-button>
      </div>

      <div v-else style="margin-top: 14px;">
        <a-select v-model:value="storeId" placeholder="请选择自提门店" style="width: 100%; max-width: 400px;">
          <a-select-option v-for="s in stores" :key="s.id" :value="s.id">{{ s.name }} ({{ s.address }})</a-select-option>
        </a-select>
      </div>
    </div>

    <!-- 商品清单 -->
    <div class="card-box" style="margin-bottom: 14px;">
      <h4 style="margin-top: 0;">商品清单</h4>
      <div v-for="item in (orderData.cartInfo || orderData.orderInfo || [])" :key="item.id || item.cartId" class="confirm-item">
        <img :src="item.image || '/assets/placeholder.svg'" class="confirm-img" alt="" />
        <div style="flex: 1;">
          <div>{{ item.storeName || item.productName }}</div>
          <div style="font-size: 12px; color: #999;">{{ item.suk || '默认' }} × {{ item.cartNum || item.payNum }}</div>
        </div>
        <div class="price-text">¥{{ Number(item.price * (item.cartNum || item.payNum || 1)).toFixed(2) }}</div>
      </div>
    </div>

    <!-- 优惠与支付 -->
    <div class="card-box" style="margin-bottom: 14px;">
      <a-form :label-col="{ span: 4 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="优惠券">
          <a-select v-model:value="couponId" allow-clear placeholder="不使用优惠券" @change="recompute">
            <a-select-option v-for="c in coupons" :key="c.id" :value="c.id">{{ c.name }} (-¥{{ c.money }})</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item label="积分抵扣" v-if="orderData.userInfo?.integral > 0">
          <a-checkbox v-model:checked="useIntegral" @change="recompute">
            可用 {{ orderData.userInfo.integral }} 积分
          </a-checkbox>
        </a-form-item>
        <a-form-item label="支付方式">
          <a-radio-group v-model:value="payType">
            <a-radio value="yue">余额支付</a-radio>
            <a-radio value="weixin">微信支付</a-radio>
          </a-radio-group>
        </a-form-item>
        <a-form-item label="订单备注">
          <a-input v-model:value="mark" placeholder="选填，给商家留言" />
        </a-form-item>
      </a-form>
    </div>

    <div class="card-box confirm-footer">
      <div>
        <span>实付总额：</span>
        <strong class="price-text" style="font-size: 20px;">¥{{ Number(priceGroup.payPrice ?? orderData.priceGroup?.totalPrice ?? 0).toFixed(2) }}</strong>
      </div>
      <a-button type="primary" danger size="large" :loading="submitting" @click="submitOrder">提交订单</a-button>
    </div>

    <a-modal v-model:open="addrModal" title="选择收货地址" :footer="null">
      <a-list :data-source="addresses">
        <template #renderItem="{ item }">
          <a-list-item style="cursor: pointer;" @click="pickAddress(item)">
            <a-list-item-meta :title="`${item.realName} ${item.phone}`" :description="`${item.province}${item.city}${item.district} ${item.detail}`" />
          </a-list-item>
        </template>
      </a-list>
    </a-modal>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { confirmOrder, computedOrder, createOrder, getAddressList, getOrderCoupons, getStoreList } from '@/api/front'

const route = useRoute()
const router = useRouter()

const orderData = ref(null)
const priceGroup = ref({})
const addresses = ref([])
const addressId = ref(null)
const addrModal = ref(false)
const coupons = ref([])
const couponId = ref(undefined)
const stores = ref([])
const storeId = ref(undefined)

const shippingType = ref(1)
const useIntegral = ref(false)
const payType = ref('yue')
const mark = ref('')
const submitting = ref(false)

const selectedAddr = computed(() => addresses.value.find(a => a.id === addressId.value) || addresses.value[0])

async function recompute() {
  if (!orderData.value?.orderKey) return
  const res = await computedOrder(orderData.value.orderKey, {
    addressId: selectedAddr.value?.id,
    couponId: couponId.value,
    shippingType: shippingType.value,
    useIntegral: useIntegral.value
  }).catch(() => null)
  if (res) priceGroup.value = res
}

function pickAddress(item) {
  addressId.value = item.id
  addrModal.value = false
  recompute()
}

async function submitOrder() {
  if (shippingType.value === 1 && !selectedAddr.value) return message.warning('请先添加收货地址')
  if (shippingType.value === 2 && !storeId.value) return message.warning('请选择自提门店')
  submitting.value = true
  try {
    const res = await createOrder(orderData.value.orderKey, {
      addressId: selectedAddr.value?.id,
      couponId: couponId.value,
      payType: payType.value,
      shippingType: shippingType.value,
      storeId: storeId.value,
      useIntegral: useIntegral.value,
      mark: mark.value
    })
    const orderNo = res?.orderNo || res?.orderId || res
    router.replace(`/order/pay?orderNo=${orderNo}&payType=${payType.value}`)
  } finally {
    submitting.value = false
  }
}

onMounted(async () => {
  const cartIds = route.query.cartIds
  const isNew = route.query.isNew === 'true'
  if (!cartIds) return router.replace('/cart')
  const [conf, addrs, cps, sts] = await Promise.all([
    confirmOrder(cartIds, isNew),
    getAddressList({ page: 1, size: 50 }).catch(() => ({ items: [] })),
    getOrderCoupons(cartIds).catch(() => []),
    getStoreList({ page: 1, size: 20 }).catch(() => ({ items: [] }))
  ])
  orderData.value = conf
  addresses.value = addrs?.items || addrs?.list || []
  addressId.value = conf?.addressInfo?.id || addresses.value.find(a => a.isDefault)?.id || addresses.value[0]?.id
  coupons.value = Array.isArray(cps) ? cps : (cps?.items || [])
  stores.value = sts?.items || sts?.list || []
  await recompute()
})
</script>

<style scoped>
.confirm-item {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 10px 0;
  border-bottom: 1px solid #f2f2f2;
}
.confirm-img {
  width: 60px;
  height: 60px;
  object-fit: cover;
  border-radius: 6px;
}
.confirm-footer {
  display: flex;
  justify-content: space-between;
  align-items: center;
}
</style>
