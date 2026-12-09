<template>
  <div class="rich-editor-wrap">
    <Toolbar
      :editor="editorRef"
      :default-config="toolbarConfig"
      mode="default"
      style="border-bottom: 1px solid #e8e8e8;"
    />
    <Editor
      :model-value="modelValue"
      :default-config="editorConfig"
      mode="default"
      style="height: 340px; overflow-y: hidden;"
      @onCreated="handleCreated"
      @update:modelValue="val => emit('update:modelValue', val)"
    />
  </div>
</template>

<script setup>
import { shallowRef, onBeforeUnmount } from 'vue'
import '@wangeditor/editor/dist/css/style.css'
import { Editor, Toolbar } from '@wangeditor/editor-for-vue'
import { uploadAdminImage } from '@/api/shop/content'

defineProps({
  modelValue: { type: String, default: '' }
})
const emit = defineEmits(['update:modelValue'])

const editorRef = shallowRef(null)
const toolbarConfig = {}
const editorConfig = {
  placeholder: '请输入文章内容...',
  MENU_CONF: {
    uploadImage: {
      async customUpload(file, insertFn) {
        const fd = new FormData()
        fd.append('multipart', file)
        const res = await uploadAdminImage(fd)
        if (res?.url) {
          insertFn(res.url, file.name, res.url)
        }
      }
    }
  }
}

function handleCreated(editor) {
  editorRef.value = editor
}

onBeforeUnmount(() => {
  editorRef.value?.destroy()
})
</script>

<style scoped>
.rich-editor-wrap {
  border: 1px solid #d9d9d9;
  border-radius: 6px;
  overflow: hidden;
  z-index: 100;
}
</style>
