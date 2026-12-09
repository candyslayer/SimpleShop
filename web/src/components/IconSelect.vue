<template>
  <a-select
    :value="value || undefined"
    show-search
    allow-clear
    :placeholder="placeholder"
    option-filter-prop="value"
    style="width: 100%"
    @update:value="handleChange"
  >
    <a-select-option v-for="name in iconList" :key="name" :value="name">
      <span class="icon-select-option">
        <component :is="Icons[name]" class="icon-select-icon" />
        <span class="icon-select-name">{{ name }}</span>
      </span>
    </a-select-option>
  </a-select>
</template>

<script setup>
import * as Icons from '@ant-design/icons-vue'

defineProps({
  value: {
    type: String,
    default: ''
  },
  placeholder: {
    type: String,
    default: '请选择图标'
  }
})

const emit = defineEmits(['update:value'])

const iconList = Object.keys(Icons)
  .filter(key => key.endsWith('Outlined'))
  .sort()

const handleChange = (val) => {
  emit('update:value', val || '')
}
</script>

<style scoped>
.icon-select-option {
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.icon-select-icon {
  font-size: 15px;
  color: #1677ff;
}

.icon-select-name {
  font-size: 13px;
}
</style>
