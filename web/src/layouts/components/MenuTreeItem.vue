<template>
  <a-sub-menu v-if="item.children && item.children.length > 0" :key="item.path || item.id">
    <template #icon>
      <DynamicIcon :name="item.icon" />
    </template>
    <template #title>{{ item.name }}</template>
    <MenuTreeItem v-for="child in item.children" :key="child.path || child.id" :item="child" />
  </a-sub-menu>

  <a-menu-item v-else-if="item.type !== 1" :key="item.path">
    <template #icon>
      <DynamicIcon :name="item.icon" />
    </template>
    {{ item.name }}
  </a-menu-item>
</template>

<script setup>
import DynamicIcon from '@/components/DynamicIcon.vue'

defineOptions({ name: 'MenuTreeItem' })

defineProps({
  item: {
    type: Object,
    required: true
  }
})
</script>
