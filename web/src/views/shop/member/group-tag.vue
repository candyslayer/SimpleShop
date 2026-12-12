<template>
  <a-card :bordered="false">
    <a-tabs v-model:activeKey="activeTab" @change="handleTabChange">
      <template #rightExtra>
        <a-button type="primary" @click="openModal(null)">
          {{ activeTab === 'group' ? '新增分组' : activeTab === 'tag' ? '新增标签' : '新增等级' }}
        </a-button>
      </template>

      <a-tab-pane key="group" tab="会员分组">
        <a-table :data-source="groups" :columns="groupCols" :loading="loading" :pagination="pagination" row-key="id" @change="handlePageChange">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openModal(record)">编辑</a-button>
                <a-popconfirm title="确定删除？" @confirm="remove('group', record.id)">
                  <a-button type="link" danger size="small">删除</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>

      <a-tab-pane key="tag" tab="会员标签">
        <a-table :data-source="tags" :columns="tagCols" :loading="loading" :pagination="pagination" row-key="id" @change="handlePageChange">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openModal(record)">编辑</a-button>
                <a-popconfirm title="确定删除？" @confirm="remove('tag', record.id)">
                  <a-button type="link" danger size="small">删除</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>

      <a-tab-pane key="level" tab="会员等级">
        <a-table :data-source="levels" :columns="levelCols" :loading="loading" :pagination="pagination" row-key="id" @change="handlePageChange">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'icon'">
              <a-image v-if="record.icon" :width="32" :height="32" :src="record.icon" style="object-fit: cover; border-radius: 4px;" />
              <span v-else>-</span>
            </template>
            <template v-else-if="column.key === 'isShow'">
              <a-switch :checked="record.isShow" checked-children="开启" un-checked-children="关闭" @change="val => toggleLevelUse(record.id, val)" />
            </template>
            <template v-else-if="column.key === 'action'">
              <a-space>
                <a-button type="link" size="small" @click="openModal(record)">编辑</a-button>
                <a-popconfirm title="确定删除？删除会导致对应用户等级数据清空" @confirm="remove('level', record.id)">
                  <a-button type="link" danger size="small">删除</a-button>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
      </a-tab-pane>
    </a-tabs>

    <a-modal v-model:open="modalOpen" :title="form.id ? '编辑' : '新增'" @ok="submitModal">
      <a-form :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="名称" required><a-input v-model:value="form.name" /></a-form-item>
        <template v-if="activeTab === 'level'">
          <a-form-item label="等级图标">
            <a-upload
              v-model:file-list="iconList"
              list-type="picture-card"
              accept="image/*"
              :max-count="1"
              :custom-request="handleIconUpload"
              @remove="handleIconRemove"
            >
              <div v-if="iconList.length < 1">
                <LoadingOutlined v-if="uploading" />
                <PlusOutlined v-else />
                <div style="margin-top: 8px">上传图标</div>
              </div>
            </a-upload>
          </a-form-item>
          <a-form-item label="等级"><a-input-number v-model:value="form.grade" :min="1" style="width: 100%" /></a-form-item>
          <a-form-item label="所需经验"><a-input-number v-model:value="form.experience" :min="0" style="width: 100%" /></a-form-item>
          <a-form-item label="折扣(%)"><a-input-number v-model:value="form.discount" :min="1" :max="100" style="width: 100%" /></a-form-item>
          <a-form-item label="状态"><a-switch v-model:checked="form.isShow" /></a-form-item>
        </template>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { PlusOutlined, LoadingOutlined } from '@ant-design/icons-vue'
import {
  getUserGroupList, saveUserGroup, updateUserGroup, deleteUserGroup,
  getUserTagList, saveUserTag, updateUserTag, deleteUserTag,
  getSystemLevelList, saveSystemLevel, deleteSystemLevel, setSystemLevelUse
} from '@/api/shop/member'
import { uploadAdminImage } from '@/api/shop/content'

const activeTab = ref('group')
const loading = ref(false)
const groups = ref([])
const tags = ref([])
const levels = ref([])
const modalOpen = ref(false)
const uploading = ref(false)
const iconList = ref([])
const pagination = reactive({ current: 1, pageSize: 20, total: 0 })
const form = reactive({ id: null, name: '', grade: 1, experience: 100, discount: 95, icon: '', isShow: true })

const groupCols = [
  { title: '分组名称', dataIndex: 'groupName' },
  { title: '操作', key: 'action', width: 150 }
]
const tagCols = [
  { title: '标签名称', dataIndex: 'name' },
  { title: '操作', key: 'action', width: 150 }
]
const levelCols = [
  { title: '等级图标', key: 'icon', width: 90 },
  { title: '等级名称', dataIndex: 'name' },
  { title: '等级', dataIndex: 'grade', width: 80 },
  { title: '所需经验', dataIndex: 'experience', width: 110 },
  { title: '折扣(%)', dataIndex: 'discount', width: 100 },
  { title: '状态', key: 'isShow', width: 100 },
  { title: '操作', key: 'action', width: 150 }
]

async function loadCurrent() {
  loading.value = true
  try {
    const params = { page: pagination.current, size: pagination.pageSize }
    if (activeTab.value === 'group') {
      const res = await getUserGroupList(params)
      groups.value = res?.items || []
      pagination.total = res?.total || 0
    } else if (activeTab.value === 'tag') {
      const res = await getUserTagList(params)
      tags.value = res?.items || []
      pagination.total = res?.total || 0
    } else {
      const res = await getSystemLevelList(params)
      levels.value = res?.items || []
      pagination.total = res?.total || 0
    }
  } finally {
    loading.value = false
  }
}

const handleTabChange = () => { pagination.current = 1; loadCurrent() }
const handlePageChange = (p) => { pagination.current = p.current; loadCurrent() }

function openModal(record) {
  iconList.value = []
  if (record) {
    form.id = record.id
    form.name = activeTab.value === 'group' ? record.groupName : record.name
    form.grade = record.grade ?? 1
    form.experience = record.experience ?? 100
    form.discount = record.discount ?? 95
    form.icon = record.icon || ''
    form.isShow = record.isShow ?? true
    if (form.icon) iconList.value = [{ uid: '-1', name: 'icon', status: 'done', url: form.icon }]
  } else {
    Object.assign(form, { id: null, name: '', grade: 1, experience: 100, discount: 95, icon: '', isShow: true })
  }
  modalOpen.value = true
}

async function handleIconUpload({ file, onSuccess, onError }) {
  uploading.value = true
  try {
    const fd = new FormData()
    fd.append('multipart', file)
    const res = await uploadAdminImage(fd)
    if (res?.url) {
      form.icon = res.url
      iconList.value = [{ uid: file.uid, name: file.name, status: 'done', url: res.url }]
      onSuccess?.(res)
    }
  } catch (e) {
    onError?.(e)
  } finally {
    uploading.value = false
  }
}

function handleIconRemove() {
  form.icon = ''
  iconList.value = []
}

async function submitModal() {
  if (!form.name.trim()) return message.warning('请输入名称')
  if (activeTab.value === 'group') {
    if (form.id) await updateUserGroup(form.id, { groupName: form.name.trim() })
    else await saveUserGroup({ groupName: form.name.trim() })
  } else if (activeTab.value === 'tag') {
    if (form.id) await updateUserTag(form.id, { name: form.name.trim() })
    else await saveUserTag({ name: form.name.trim() })
  } else {
    await saveSystemLevel({
      id: form.id || undefined,
      name: form.name.trim(),
      grade: form.grade,
      experience: form.experience,
      discount: form.discount,
      isShow: form.isShow,
      icon: form.icon
    })
  }
  message.success('保存成功')
  modalOpen.value = false
  loadCurrent()
}

async function toggleLevelUse(id, isShow) {
  await setSystemLevelUse(id, isShow)
  message.success('状态已更新')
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
