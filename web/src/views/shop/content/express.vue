<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="loadData">
      <template #rightExtra>
        <a-button v-if="activeTab === 'express'" type="primary" @click="expModal = true">新增物流公司</a-button>
        <a-button v-else type="primary" @click="tplModal = true">新增运费模板</a-button>
      </template>
      <a-tab-pane key="express" tab="物流公司">
        <a-table :data-source="expressList" :columns="expCols" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-popconfirm title="确定删除？" @confirm="removeExpress(record.id)"><a-button type="link" danger size="small">删除</a-button></a-popconfirm>
            </template>
          </template>
        </a-table>
      </a-tab-pane>
      <a-tab-pane key="template" tab="运费模板">
        <a-table :data-source="tplList" :columns="tplCols" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-popconfirm title="确定删除？" @confirm="removeTpl(record.id)"><a-button type="link" danger size="small">删除</a-button></a-popconfirm>
            </template>
          </template>
        </a-table>
      </a-tab-pane>
    </a-tabs>

    <a-modal v-model:open="expModal" title="新增物流公司" @ok="submitExpress">
      <a-form :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="公司编码" required><a-input v-model:value="expForm.code" placeholder="如: SF" /></a-form-item>
        <a-form-item label="公司名称" required><a-input v-model:value="expForm.name" placeholder="如: 顺丰速运" /></a-form-item>
      </a-form>
    </a-modal>
    <a-modal v-model:open="tplModal" title="新增运费模板" @ok="submitTpl">
      <a-form :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="模板名称" required><a-input v-model:value="tplForm.name" /></a-form-item>
        <a-form-item label="计费方式">
          <a-select v-model:value="tplForm.type">
            <a-select-option :value="1">按件数</a-select-option>
            <a-select-option :value="2">按重量</a-select-option>
            <a-select-option :value="3">按体积</a-select-option>
          </a-select>
        </a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { getExpressList, saveExpress, deleteExpress, getShippingTemplates, saveShippingTemplate, deleteShippingTemplate } from '@/api/shop/content'

const activeTab = ref('express')
const expressList = ref([])
const tplList = ref([])
const expModal = ref(false)
const tplModal = ref(false)
const expForm = reactive({ code: '', name: '', sort: 0, isShow: true })
const tplForm = reactive({ name: '', type: 1, appoint: false, sort: 0 })

const expCols = [
  { title: '编码', dataIndex: 'code' },
  { title: '名称', dataIndex: 'name' },
  { title: '操作', key: 'action', width: 100 }
]
const tplCols = [
  { title: '模板名称', dataIndex: 'name' },
  { title: '计费方式', customRender: ({ record }) => ['', '按件数', '按重量', '按体积'][record.type] || '按件数' },
  { title: '操作', key: 'action', width: 100 }
]

async function loadData() {
  if (activeTab.value === 'express') expressList.value = (await getExpressList({ page: 1, size: 50 }))?.items || []
  else tplList.value = (await getShippingTemplates({ page: 1, size: 50 }))?.items || []
}
async function submitExpress() { await saveExpress(expForm); message.success('保存成功'); expModal.value = false; loadData() }
async function removeExpress(id) { await deleteExpress(id); message.success('删除成功'); loadData() }
async function submitTpl() { await saveShippingTemplate(tplForm); message.success('保存成功'); tplModal.value = false; loadData() }
async function removeTpl(id) { await deleteShippingTemplate(id); message.success('删除成功'); loadData() }
onMounted(loadData)
</script>
