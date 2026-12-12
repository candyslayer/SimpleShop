<template>
  <div class="page-container">
    <div class="card-box">
      <div style="display: flex; justify-content: space-between; margin-bottom: 16px;">
        <h3 style="margin: 0;">收货地址</h3>
        <a-button type="primary" danger @click="openModal(null)">新增地址</a-button>
      </div>

      <a-list :data-source="list">
        <template #renderItem="{ item }">
          <a-list-item>
            <a-list-item-meta
              :title="`${item.realName} ${item.phone}`"
              :description="`${item.province}${item.city}${item.district} ${item.detail}`"
            />
            <template #actions>
              <a-tag v-if="item.isDefault" color="red">默认</a-tag>
              <a v-else @click="setDefault(item.id)">设为默认</a>
              <a @click="openModal(item)">编辑</a>
              <a-popconfirm title="确定删除？" @confirm="remove(item.id)"><a style="color: #ff4d4f;">删除</a></a-popconfirm>
            </template>
          </a-list-item>
        </template>
      </a-list>
    </div>

    <a-modal v-model:open="open" :title="form.id ? '编辑地址' : '新增地址'" @ok="save">
      <a-form :model="form" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="收货人" required><a-input v-model:value="form.realName" /></a-form-item>
        <a-form-item label="手机号" required><a-input v-model:value="form.phone" /></a-form-item>
        <a-form-item label="所在地区" required v-if="cityTree.length">
          <a-cascader
            v-model:value="regionValue"
            :options="cityTree"
            :field-names="{ label: 'name', value: 'name', children: 'child' }"
            placeholder="请选择省 / 市 / 区"
            @change="onRegionChange"
          />
        </a-form-item>
        <template v-else>
          <a-form-item label="省份" required><a-input v-model:value="form.province" /></a-form-item>
          <a-form-item label="城市" required><a-input v-model:value="form.city" /></a-form-item>
          <a-form-item label="区县" required><a-input v-model:value="form.district" /></a-form-item>
        </template>
        <a-form-item label="详细地址" required><a-input v-model:value="form.detail" /></a-form-item>
        <a-form-item label="设为默认"><a-switch v-model:checked="form.isDefault" /></a-form-item>
      </a-form>
    </a-modal>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getAddressList, saveAddress, deleteAddress, setDefaultAddress, getCityList } from '@/api/front'

const list = ref([])
const cityTree = ref([])
const regionValue = ref([])
const open = ref(false)
const form = reactive({ id: null, realName: '', phone: '', province: '', city: '', district: '', detail: '', isDefault: false })

async function loadData() {
  const res = await getAddressList({ page: 1, size: 50 })
  list.value = res?.items || res?.list || []
}

function onRegionChange(vals) {
  form.province = vals?.[0] || ''
  form.city = vals?.[1] || ''
  form.district = vals?.[2] || ''
}

function openModal(item) {
  Object.assign(form, item ? { ...item } : { id: null, realName: '', phone: '', province: '', city: '', district: '', detail: '', isDefault: false })
  regionValue.value = item?.province ? [item.province, item.city, item.district].filter(Boolean) : []
  open.value = true
}

async function save() {
  if (!form.realName || !form.phone || !form.detail) return message.warning('请完善收货人、手机号和详细地址')
  await saveAddress(form)
  message.success('保存成功')
  open.value = false
  loadData()
}

async function setDefault(id) {
  await setDefaultAddress(id)
  message.success('已设为默认')
  loadData()
}

async function remove(id) {
  await deleteAddress(id)
  message.success('已删除')
  loadData()
}

onMounted(async () => {
  cityTree.value = (await getCityList().catch(() => [])) || []
  await loadData()
})
</script>
