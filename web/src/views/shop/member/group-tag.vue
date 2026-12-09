<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="loadCurrent">
      <template #rightExtra>
        <a-button type="primary" @click="openModal">
          {{ activeTab === 'group' ? '新增分组' : activeTab === 'tag' ? '新增标签' : '新增等级' }}
        </a-button>
      </template>
      <a-tab-pane key="group" tab="会员分组">
        <a-table :data-source="groups" :columns="[{ title: '分组名称', dataIndex: 'groupName' }, { title: '操作', key: 'action', width: 120 }]" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-popconfirm title="确定删除？" @confirm="remove('group', record.id)"><a-button type="link" danger size="small">删除</a-button></a-popconfirm>
            </template>
          </template>
        </a-table>
      </a-tab-pane>
      <a-tab-pane key="tag" tab="会员标签">
        <a-table :data-source="tags" :columns="[{ title: '标签名称', dataIndex: 'name' }, { title: '操作', key: 'action', width: 120 }]" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-popconfirm title="确定删除？" @confirm="remove('tag', record.id)"><a-button type="link" danger size="small">删除</a-button></a-popconfirm>
            </template>
          </template>
        </a-table>
      </a-tab-pane>
      <a-tab-pane key="level" tab="会员等级">
        <a-table :data-source="levels" :columns="levelCols" row-key="id" :pagination="false">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-popconfirm title="确定删除？" @confirm="remove('level', record.id)"><a-button type="link" danger size="small">删除</a-button></a-popconfirm>
            </template>
          </template>
        </a-table>
      </a-tab-pane>
    </a-tabs>

    <a-modal v-model:open="modalOpen" title="新增" @ok="submitModal">
      <a-form :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="名称" required><a-input v-model:value="form.name" /></a-form-item>
        <template v-if="activeTab === 'level'">
          <a-form-item label="等级"><a-input-number v-model:value="form.grade" :min="1" style="width: 100%" /></a-form-item>
          <a-form-item label="所需经验"><a-input-number v-model:value="form.experience" :min="0" style="width: 100%" /></a-form-item>
          <a-form-item label="折扣(%)"><a-input-number v-model:value="form.discount" :min="1" :max="100" style="width: 100%" /></a-form-item>
        </template>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import {
  getUserGroupList, saveUserGroup, deleteUserGroup,
  getUserTagList, saveUserTag, deleteUserTag,
  getSystemLevelList, saveSystemLevel, deleteSystemLevel
} from '@/api/shop/member'

const activeTab = ref('group')
const groups = ref([])
const tags = ref([])
const levels = ref([])
const modalOpen = ref(false)
const form = reactive({ name: '', grade: 1, experience: 100, discount: 95 })

const levelCols = [
  { title: '等级名称', dataIndex: 'name' },
  { title: '等级', dataIndex: 'grade' },
  { title: '所需经验', dataIndex: 'experience' },
  { title: '折扣(%)', dataIndex: 'discount' },
  { title: '操作', key: 'action', width: 120 }
]

async function loadCurrent() {
  if (activeTab.value === 'group') groups.value = (await getUserGroupList({ page: 1, size: 50 }))?.items || []
  else if (activeTab.value === 'tag') tags.value = (await getUserTagList({ page: 1, size: 50 }))?.items || []
  else levels.value = (await getSystemLevelList({ page: 1, size: 50 }))?.items || []
}
function openModal() { Object.assign(form, { name: '', grade: 1, experience: 100, discount: 95 }); modalOpen.value = true }
async function submitModal() {
  if (activeTab.value === 'group') await saveUserGroup({ groupName: form.name })
  else if (activeTab.value === 'tag') await saveUserTag({ name: form.name })
  else await saveSystemLevel({ name: form.name, grade: form.grade, experience: form.experience, discount: form.discount, isShow: true, icon: '' })
  message.success('保存成功')
  modalOpen.value = false
  loadCurrent()
}
async function remove(kind, id) {
  if (kind === 'group') await deleteUserGroup(id)
  else if (kind === 'tag') await deleteUserTag(id)
  else await deleteSystemLevel(id)
  message.success('删除成功')
  loadCurrent()
}
onMounted(loadCurrent)
</script>
