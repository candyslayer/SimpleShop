<template>
  <div class="md-editor">
    <div class="md-toolbar">
      <a-space size="small" wrap>
        <a-button size="small" @click="wrapText('# ', '')">H1</a-button>
        <a-button size="small" @click="wrapText('## ', '')">H2</a-button>
        <a-button size="small" @click="wrapText('**', '**')">加粗</a-button>
        <a-button size="small" @click="wrapText('*', '*')">斜体</a-button>
        <a-button size="small" @click="wrapText('> ', '')">引用</a-button>
        <a-button size="small" @click="wrapText('```\n', '\n```')">代码块</a-button>
        <a-button size="small" @click="wrapText('[链接文字](', ')')">链接</a-button>
        <a-upload :show-upload-list="false" accept="image/*" :custom-request="handleInsertImage">
          <a-button size="small" :loading="uploading">插入图片</a-button>
        </a-upload>
      </a-space>
      <a-radio-group v-model:value="mode" size="small" button-style="solid">
        <a-radio-button value="edit">编辑</a-radio-button>
        <a-radio-button value="split">分栏</a-radio-button>
        <a-radio-button value="preview">预览</a-radio-button>
      </a-radio-group>
    </div>

    <div class="md-body" :class="`mode-${mode}`">
      <textarea
        v-if="mode !== 'preview'"
        ref="textareaRef"
        class="md-textarea"
        :value="modelValue"
        placeholder="请输入 Markdown 格式文章内容..."
        @input="emit('update:modelValue', $event.target.value)"
      />
      <div v-if="mode !== 'edit'" class="md-preview" v-html="renderedHtml" />
    </div>
  </div>
</template>

<script setup>
import { ref, computed } from 'vue'
import { message } from 'ant-design-vue'
import { uploadAdminImage } from '@/api/shop/content'

const props = defineProps({
  modelValue: { type: String, default: '' }
})
const emit = defineEmits(['update:modelValue'])

const mode = ref('split')
const uploading = ref(false)
const textareaRef = ref(null)

function wrapText(prefix, suffix) {
  const el = textareaRef.value
  const val = props.modelValue || ''
  if (!el) {
    emit('update:modelValue', `${val}${prefix}文本${suffix}`)
    return
  }
  const start = el.selectionStart ?? val.length
  const end = el.selectionEnd ?? val.length
  const selected = val.slice(start, end) || '文本'
  const next = val.slice(0, start) + prefix + selected + suffix + val.slice(end)
  emit('update:modelValue', next)
}

async function handleInsertImage({ file }) {
  uploading.value = true
  try {
    const fd = new FormData()
    fd.append('multipart', file)
    const res = await uploadAdminImage(fd)
    const url = res?.url || ''
    if (url) {
      const val = props.modelValue || ''
      const insert = `\n![${file.name}](${url})\n`
      emit('update:modelValue', val + insert)
      message.success('图片已插入')
    }
  } finally {
    uploading.value = false
  }
}

function escapeHtml(str) {
  return str
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
}

const renderedHtml = computed(() => {
  const src = props.modelValue || ''
  if (!src.trim()) return '<p style="color:#999;">暂无内容预览</p>'

  let html = escapeHtml(src)
  // Code blocks
  html = html.replace(/```([\s\S]*?)```/g, (_, code) => `<pre><code>${code.trim()}</code></pre>`)
  // Images
  html = html.replace(/!\[([^\]]*)\]\(([^)]+)\)/g, '<img src="$2" alt="$1" style="max-width:100%;border-radius:4px;margin:6px 0;" />')
  // Links
  html = html.replace(/\[([^\]]+)\]\(([^)]+)\)/g, '<a href="$2" target="_blank" rel="noopener">$1</a>')
  // Headings
  html = html.replace(/^### (.+)$/gm, '<h3>$1</h3>')
  html = html.replace(/^## (.+)$/gm, '<h2>$1</h2>')
  html = html.replace(/^# (.+)$/gm, '<h1>$1</h1>')
  // Blockquotes
  html = html.replace(/^&gt; (.+)$/gm, '<blockquote>$1</blockquote>')
  // Bold & Italic & Inline code
  html = html.replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>')
  html = html.replace(/\*(.+?)\*/g, '<em>$1</em>')
  html = html.replace(/`([^`]+)`/g, '<code>$1</code>')
  // Lists
  html = html.replace(/^- (.+)$/gm, '<li>$1</li>')
  // Line breaks
  html = html.replace(/\n/g, '<br />')
  return html
})
</script>

<style scoped>
.md-editor {
  border: 1px solid #d9d9d9;
  border-radius: 6px;
  overflow: hidden;
  background: #fff;
}
.md-toolbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding: 8px 10px;
  border-bottom: 1px solid #f0f0f0;
  background: #fafafa;
}
.md-body {
  display: flex;
  min-height: 280px;
  max-height: 420px;
}
.md-textarea {
  flex: 1;
  border: none;
  outline: none;
  resize: none;
  padding: 12px;
  font-family: Consolas, Monaco, monospace;
  font-size: 13px;
  line-height: 1.6;
}
.mode-split .md-textarea {
  border-right: 1px solid #f0f0f0;
}
.md-preview {
  flex: 1;
  padding: 12px;
  overflow-y: auto;
  font-size: 14px;
  line-height: 1.7;
}
.md-preview :deep(pre) {
  background: #f5f5f5;
  padding: 10px;
  border-radius: 4px;
  overflow-x: auto;
}
.md-preview :deep(blockquote) {
  margin: 6px 0;
  padding: 4px 10px;
  border-left: 3px solid #1677ff;
  background: #f5f8ff;
  color: #555;
}
</style>
