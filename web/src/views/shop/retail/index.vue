<template>
  <div>
    <!-- 搜索与操作栏 -->
    <a-card :bordered="false">
      <div style="display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; gap: 12px;">
        <a-space wrap>
          <span>时间选择：</span>
          <a-radio-group v-model:value="query.dateLimit" button-style="solid" @change="handleSearch">
            <a-radio-button value="">全部</a-radio-button>
            <a-radio-button value="today">今天</a-radio-button>
            <a-radio-button value="yesterday">昨天</a-radio-button>
            <a-radio-button value="lately7">最近7天</a-radio-button>
            <a-radio-button value="lately30">最近30天</a-radio-button>
            <a-radio-button value="month">本月</a-radio-button>
            <a-radio-button value="year">今年</a-radio-button>
          </a-radio-group>
          <a-input-search
            v-model:value="query.keywords"
            placeholder="请输入昵称/手机号/姓名"
            style="width: 240px;"
            allow-clear
            @search="handleSearch"
          />
          <a-button @click="resetQuery">重置</a-button>
        </a-space>
        <a-button type="primary" @click="openConfigDrawer">分销配置</a-button>
      </div>
    </a-card>

    <!-- 统计卡片 -->
    <a-row :gutter="16" style="margin-top: 16px;">
      <a-col :span="6">
        <a-card :bordered="false"><a-statistic title="分销员人数" :value="stats.spreadUserCount" /></a-card>
      </a-col>
      <a-col :span="6">
        <a-card :bordered="false"><a-statistic title="推广订单数" :value="stats.orderCount" /></a-card>
      </a-col>
      <a-col :span="6">
        <a-card :bordered="false"><a-statistic title="累计佣金" :value="stats.totalBrokerage" :precision="2" prefix="¥" /></a-card>
      </a-col>
      <a-col :span="6">
        <a-card :bordered="false"><a-statistic title="已提现佣金" :value="stats.extractBrokerage" :precision="2" prefix="¥" /></a-card>
      </a-col>
    </a-row>

    <!-- 分销员列表 -->
    <a-card :bordered="false" title="分销员列表" style="margin-top: 16px;">
      <a-table
        :data-source="list"
        :columns="cols"
        :loading="loading"
        row-key="id"
        :pagination="pagination"
        @change="handleTableChange"
      >
        <template #bodyCell="{ column, record }">
          <template v-if="column.key === 'user'">
            <div style="display: flex; align-items: center; gap: 10px;">
              <a-avatar :src="record.avatar" :size="36">{{ (record.nickname || record.account || '?').slice(0, 1) }}</a-avatar>
              <div>
                <div style="font-weight: 500;">{{ record.nickname || record.account }}</div>
                <div style="font-size: 12px; color: #8c8c8c;">{{ record.phone || '-' }}</div>
              </div>
            </div>
          </template>
          <template v-else-if="column.key === 'brokerage'">
            <div>可用: ¥{{ Number(record.brokeragePrice || 0).toFixed(2) }}</div>
            <div style="font-size: 12px; color: #8c8c8c;">冻结: ¥{{ Number(record.freezeBrokerage || 0).toFixed(2) }}</div>
          </template>
          <template v-else-if="column.key === 'extract'">
            <div>¥{{ Number(record.extractCountPrice || 0).toFixed(2) }}</div>
            <div style="font-size: 12px; color: #8c8c8c;">{{ record.extractCountNum || 0 }} 次</div>
          </template>
          <template v-else-if="column.key === 'superior'">
            <a-tag v-if="record.spreadNickname" color="blue">{{ record.spreadNickname }}</a-tag>
            <span v-else style="color: #8c8c8c;">无</span>
          </template>
          <template v-else-if="column.key === 'createdAt'">
            {{ formatTime(record.spreadTime || record.createdAt) }}
          </template>
          <template v-else-if="column.key === 'action'">
            <a-space size="small" wrap>
              <a @click="openSpreadDrawer(record, 'users')">推广人</a>
              <a-divider type="vertical" />
              <a @click="openSpreadDrawer(record, 'orders')">推广订单</a>
              <a-divider type="vertical" />
              <a @click="openChangeSuperior(record)">修改上级</a>
              <template v-if="record.spreadUid">
                <a-divider type="vertical" />
                <a-popconfirm title="确定清除该用户的上级推广人吗？" @confirm="handleCleanSuperior(record.id)">
                  <a style="color: #ff4d4f;">清除上级</a>
                </a-popconfirm>
              </template>
            </a-space>
          </template>
        </template>
      </a-table>
    </a-card>

    <!-- 分销配置抽屉 -->
    <a-drawer v-model:open="configVisible" title="分销配置" :width="520" :footer-style="{ textAlign: 'right' }">
      <a-form :model="cfg" layout="vertical">
        <a-form-item label="开启分销">
          <a-switch v-model:checked="cfg.brokerageFuncStatus" checked-children="开启" un-checked-children="关闭" />
        </a-form-item>
        <a-form-item label="分销模式">
          <a-radio-group v-model:value="cfg.storeBrokerageStatus">
            <a-radio :value="1">指定分销</a-radio>
            <a-radio :value="2">人人分销</a-radio>
          </a-radio-group>
        </a-form-item>
        <a-form-item v-if="cfg.storeBrokerageStatus === 2" label="满额分销最低金额 (元)" extra="消费满指定金额自动成为分销员，0 表示无门槛">
          <a-input-number v-model:value="cfg.storeBrokeragePrice" :min="0" :precision="2" style="width: 100%;" />
        </a-form-item>
        <a-form-item label="分销关系绑定">
          <a-radio-group v-model:value="cfg.brokerageBindind">
            <a-radio :value="0">所有用户</a-radio>
            <a-radio :value="1">仅新用户</a-radio>
          </a-radio-group>
        </a-form-item>
        <a-row :gutter="16">
          <a-col :span="12">
            <a-form-item label="一级返佣比例 (%)">
              <a-input-number v-model:value="cfg.storeBrokerageRatio" :min="0" :max="100" style="width: 100%;" />
            </a-form-item>
          </a-col>
          <a-col :span="12">
            <a-form-item label="二级返佣比例 (%)">
              <a-input-number v-model:value="cfg.storeBrokerageTwo" :min="0" :max="100" style="width: 100%;" />
            </a-form-item>
          </a-col>
        </a-row>
        <a-row :gutter="16">
          <a-col :span="12">
            <a-form-item label="佣金冻结天数 (天)">
              <a-input-number v-model:value="cfg.extractTime" :min="0" style="width: 100%;" />
            </a-form-item>
          </a-col>
          <a-col :span="12">
            <a-form-item label="最低提现金额 (元)">
              <a-input-number v-model:value="cfg.userExtractMinPrice" :min="0" :precision="2" style="width: 100%;" />
            </a-form-item>
          </a-col>
        </a-row>
        <a-form-item label="提现银行列表" extra="每行一个银行名称">
          <a-textarea v-model:value="cfg.userExtractBank" :rows="4" placeholder="每行输入一个支持的提现银行" />
        </a-form-item>
      </a-form>
      <template #footer>
        <a-space>
          <a-button @click="configVisible = false">取消</a-button>
          <a-button type="primary" :loading="savingConfig" @click="saveConfig">保存配置</a-button>
        </a-space>
      </template>
    </a-drawer>

    <!-- 推广人 / 推广订单抽屉 -->
    <a-drawer
      v-model:open="detailVisible"
      :title="`${currentMember?.nickname || currentMember?.account || ''} - ${detailTab === 'users' ? '推广人列表' : '推广订单'}`"
      :width="780"
    >
      <div style="display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; gap: 12px; margin-bottom: 16px;">
        <a-radio-group v-model:value="detailQuery.type" button-style="solid" @change="loadDetail(1)">
          <a-radio-button :value="0">全部</a-radio-button>
          <a-radio-button :value="1">{{ detailTab === 'users' ? '一级推广人' : '一级返佣订单' }}</a-radio-button>
          <a-radio-button :value="2">{{ detailTab === 'users' ? '二级推广人' : '二级返佣订单' }}</a-radio-button>
        </a-radio-group>
        <a-space>
          <a-select v-model:value="detailQuery.dateLimit" style="width: 120px;" @change="loadDetail(1)">
            <a-select-option value="">全部时间</a-select-option>
            <a-select-option value="today">今天</a-select-option>
            <a-select-option value="yesterday">昨天</a-select-option>
            <a-select-option value="lately7">最近7天</a-select-option>
            <a-select-option value="lately30">最近30天</a-select-option>
            <a-select-option value="month">本月</a-select-option>
            <a-select-option value="year">今年</a-select-option>
          </a-select>
          <a-input-search
            v-model:value="detailQuery.keywords"
            :placeholder="detailTab === 'users' ? '昵称/手机号' : '订单号/标题'"
            style="width: 200px;"
            allow-clear
            @search="loadDetail(1)"
          />
        </a-space>
      </div>

      <a-table
        v-if="detailTab === 'users'"
        :data-source="detailList"
        :columns="spreadUserCols"
        :loading="detailLoading"
        row-key="id"
        :pagination="detailPagination"
        @change="(p) => loadDetail(p.current, p.pageSize)"
      >
        <template #bodyCell="{ column, record }">
          <template v-if="column.key === 'user'">
            <div style="display: flex; align-items: center; gap: 8px;">
              <a-avatar :src="record.avatar" :size="28">{{ (record.nickname || record.account || '?').slice(0, 1) }}</a-avatar>
              <span>{{ record.nickname || record.account }}</span>
            </div>
          </template>
          <template v-else-if="column.key === 'isPromoter'">
            <a-tag :color="record.isPromoter ? 'green' : 'default'">{{ record.isPromoter ? '分销员' : '普通会员' }}</a-tag>
          </template>
          <template v-else-if="column.key === 'createdAt'">
            {{ formatTime(record.createdAt) }}
          </template>
        </template>
      </a-table>

      <a-table
        v-else
        :data-source="detailList"
        :columns="spreadOrderCols"
        :loading="detailLoading"
        row-key="id"
        :pagination="detailPagination"
        @change="(p) => loadDetail(p.current, p.pageSize)"
      >
        <template #bodyCell="{ column, record }">
          <template v-if="column.key === 'price'">
            <span style="color: #52c41a; font-weight: 500;">+¥{{ Number(record.price || 0).toFixed(2) }}</span>
          </template>
          <template v-else-if="column.key === 'status'">
            <a-tag :color="record.status === 2 ? 'orange' : 'green'">{{ record.status === 2 ? '冻结中' : '已到账' }}</a-tag>
          </template>
          <template v-else-if="column.key === 'createdAt'">
            {{ formatTime(record.createdAt) }}
          </template>
        </template>
      </a-table>
    </a-drawer>

    <!-- 修改上级推广人弹窗 -->
    <a-modal
      v-model:open="superiorModalVisible"
      :title="`修改上级推广人 - ${superiorTarget?.nickname || superiorTarget?.account || ''}`"
      :confirm-loading="savingSuperior"
      @ok="submitChangeSuperior"
    >
      <a-form layout="vertical">
        <a-form-item label="当前上级推广人">
          <a-input :value="superiorTarget?.spreadNickname || '无'" disabled />
        </a-form-item>
        <a-form-item label="选择新上级推广人" required>
          <a-select
            v-model:value="selectedSuperiorId"
            show-search
            placeholder="输入昵称或手机号搜索会员"
            :filter-option="false"
            :not-found-content="searchingUsers ? '搜索中...' : '暂无匹配会员'"
            style="width: 100%;"
            @search="searchMemberCandidates"
          >
            <a-select-option v-for="u in memberCandidates" :key="u.id" :value="u.id" :disabled="u.id === superiorTarget?.id">
              {{ u.nickname || u.account }} ({{ u.phone || '无手机号' }})
            </a-select-option>
          </a-select>
        </a-form-item>
      </a-form>
    </a-modal>
  </div>
</template>

<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import {
  getRetailList,
  getRetailStatistics,
  getRetailConfig,
  setRetailConfig,
  getRetailSpreadUsers,
  getRetailSpreadOrders,
  saveSpreadRelation,
  cleanSpreadRelation,
  getMemberList
} from '@/api/shop/member'

const loading = ref(false)
const list = ref([])
const stats = ref({ spreadUserCount: 0, orderCount: 0, totalBrokerage: 0, extractBrokerage: 0 })
const query = reactive({ keywords: '', dateLimit: '', page: 1, size: 10 })
const total = ref(0)

const pagination = computed(() => ({
  current: query.page,
  pageSize: query.size,
  total: total.value,
  showSizeChanger: true,
  showTotal: (t) => `共 ${t} 条`
}))

const cols = [
  { title: '用户信息', key: 'user', width: 200 },
  { title: '推广人数', dataIndex: 'spreadCount', width: 100 },
  { title: '推广订单数', dataIndex: 'spreadOrderCount', width: 110 },
  { title: '推广佣金总额', dataIndex: 'spreadOrderPrice', width: 120, customRender: ({ text }) => `¥${Number(text || 0).toFixed(2)}` },
  { title: '账户佣金', key: 'brokerage', width: 130 },
  { title: '已提现', key: 'extract', width: 120 },
  { title: '上级推广人', key: 'superior', width: 130 },
  { title: '加入时间', key: 'createdAt', width: 170 },
  { title: '操作', key: 'action', width: 250, fixed: 'right' }
]

const spreadUserCols = [
  { title: '用户信息', key: 'user', width: 180 },
  { title: '手机号', dataIndex: 'phone', width: 120 },
  { title: '身份', key: 'isPromoter', width: 90 },
  { title: '推广人数', dataIndex: 'spreadCount', width: 90 },
  { title: '订单数', dataIndex: 'payCount', width: 80 },
  { title: '注册时间', key: 'createdAt', width: 170 }
]

const spreadOrderCols = [
  { title: '订单号', dataIndex: 'linkId', width: 180 },
  { title: '标题', dataIndex: 'title' },
  { title: '返佣金额', key: 'price', width: 110 },
  { title: '状态', key: 'status', width: 90 },
  { title: '时间', key: 'createdAt', width: 170 }
]

const formatTime = (val) => {
  if (!val) return '-'
  return String(val).replace('T', ' ').slice(0, 19)
}

const loadAll = async () => {
  loading.value = true
  try {
    const params = { keywords: query.keywords || undefined, dateLimit: query.dateLimit || undefined }
    const [st, res] = await Promise.all([
      getRetailStatistics(params),
      getRetailList({ ...params, page: query.page, size: query.size })
    ])
    if (st) stats.value = st
    list.value = res?.items || []
    total.value = res?.total || 0
  } finally {
    loading.value = false
  }
}

const handleSearch = () => {
  query.page = 1
  loadAll()
}

const resetQuery = () => {
  query.keywords = ''
  query.dateLimit = ''
  query.page = 1
  loadAll()
}

const handleTableChange = (pag) => {
  query.page = pag.current
  query.size = pag.pageSize
  loadAll()
}

// 分销配置
const configVisible = ref(false)
const savingConfig = ref(false)
const cfg = ref({
  brokerageFuncStatus: true,
  storeBrokerageStatus: 1,
  storeBrokerageRatio: 10,
  storeBrokerageTwo: 5,
  brokerageBindind: 1,
  storeBrokeragePrice: 0,
  extractTime: 0,
  userExtractMinPrice: 10,
  userExtractBank: ''
})

const openConfigDrawer = async () => {
  configVisible.value = true
  const data = await getRetailConfig()
  if (data) cfg.value = { ...cfg.value, ...data }
}

const saveConfig = async () => {
  savingConfig.value = true
  try {
    await setRetailConfig(cfg.value)
    message.success('分销配置已保存')
    configVisible.value = false
  } finally {
    savingConfig.value = false
  }
}

// 推广人 / 推广订单抽屉
const detailVisible = ref(false)
const detailLoading = ref(false)
const detailTab = ref('users')
const currentMember = ref(null)
const detailList = ref([])
const detailTotal = ref(0)
const detailQuery = reactive({ type: 0, keywords: '', dateLimit: '', page: 1, size: 10 })

const detailPagination = computed(() => ({
  current: detailQuery.page,
  pageSize: detailQuery.size,
  total: detailTotal.value,
  showSizeChanger: true,
  showTotal: (t) => `共 ${t} 条`
}))

const openSpreadDrawer = (record, tab) => {
  currentMember.value = record
  detailTab.value = tab
  detailQuery.type = 0
  detailQuery.keywords = ''
  detailQuery.dateLimit = ''
  detailVisible.value = true
  loadDetail(1)
}

const loadDetail = async (page = 1, size = detailQuery.size) => {
  if (!currentMember.value) return
  detailQuery.page = page
  detailQuery.size = size
  detailLoading.value = true
  try {
    const payload = {
      userId: currentMember.value.id,
      type: detailQuery.type,
      keywords: detailQuery.keywords || undefined,
      dateLimit: detailQuery.dateLimit || undefined,
      page: detailQuery.page,
      size: detailQuery.size
    }
    const res = detailTab.value === 'users'
      ? await getRetailSpreadUsers(payload)
      : await getRetailSpreadOrders(payload)
    detailList.value = res?.items || []
    detailTotal.value = res?.total || 0
  } finally {
    detailLoading.value = false
  }
}

// 修改 / 清除上级推广人
const superiorModalVisible = ref(false)
const superiorTarget = ref(null)
const selectedSuperiorId = ref(undefined)
const memberCandidates = ref([])
const searchingUsers = ref(false)
const savingSuperior = ref(false)

const searchMemberCandidates = async (kw = '') => {
  searchingUsers.value = true
  try {
    const res = await getMemberList({ keywords: kw || undefined, page: 1, size: 20 })
    memberCandidates.value = res?.items || []
  } finally {
    searchingUsers.value = false
  }
}

const openChangeSuperior = (record) => {
  superiorTarget.value = record
  selectedSuperiorId.value = record.spreadUid || undefined
  superiorModalVisible.value = true
  searchMemberCandidates('')
}

const submitChangeSuperior = async () => {
  if (!selectedSuperiorId.value) {
    message.warning('请选择新的上级推广人')
    return
  }
  savingSuperior.value = true
  try {
    await saveSpreadRelation({
      uid: superiorTarget.value.id,
      spreadUid: selectedSuperiorId.value
    })
    message.success('修改上级推广人成功')
    superiorModalVisible.value = false
    loadAll()
  } finally {
    savingSuperior.value = false
  }
}

const handleCleanSuperior = async (id) => {
  await cleanSpreadRelation(id)
  message.success('已清除上级推广人')
  loadAll()
}

onMounted(loadAll)
</script>
