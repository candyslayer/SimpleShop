<template>
  <div class="page-container">
    <div class="card-box" style="margin-bottom: 14px;">
      <a-row :gutter="16">
        <a-col :xs="12" :sm="6"><a-statistic title="可提现佣金" :value="summary?.commissionCount || 0" :precision="2" prefix="¥" /></a-col>
        <a-col :xs="12" :sm="6"><a-statistic title="昨日收益" :value="summary?.lastDayCount || 0" :precision="2" prefix="¥" /></a-col>
        <a-col :xs="12" :sm="6"><a-statistic title="我的周排行" :value="myRankNumber > 0 ? `第 ${myRankNumber} 名` : '暂未上榜'" /></a-col>
        <a-col :xs="12" :sm="6" style="display: flex; align-items: center;">
          <a-space wrap>
            <a-button type="primary" danger @click="openCash">申请提现</a-button>
            <a-button @click="transferOpen = true">转入余额</a-button>
            <a-button @click="openPoster">分销海报</a-button>
          </a-space>
        </a-col>
      </a-row>
    </div>

    <div class="card-box">
      <a-tabs v-model:activeKey="tab" @change="loadTab">
        <a-tab-pane key="people" tab="推广人">
          <div style="display: flex; justify-content: space-between; flex-wrap: wrap; gap: 10px; margin-bottom: 12px;">
            <a-radio-group v-model:value="grade" @change="loadTab">
              <a-radio-button :value="0">一级 ({{ totalCount.first || people.length }})</a-radio-button>
              <a-radio-button :value="1">二级</a-radio-button>
            </a-radio-group>
            <a-input-search v-model:value="peopleKeyword" placeholder="搜索昵称/手机号" style="width: 220px;" allow-clear @search="loadTab" />
          </div>
          <a-list :data-source="people">
            <template #renderItem="{ item }">
              <a-list-item>
                <a-list-item-meta :title="item.nickname || item.account" :description="`推广订单: ${item.orderCount || 0} · 消费: ¥${item.numberCount || 0}`" />
              </a-list-item>
            </template>
          </a-list>
        </a-tab-pane>
        <a-tab-pane key="orders" tab="推广订单">
          <a-list :data-source="orders">
            <template #renderItem="{ item }">
              <a-list-item>
                <a-list-item-meta :title="`订单 ${item.orderId || item.orderNo}`" :description="item.time || item.createdAt" />
                <span class="price-text">+¥{{ Number(item.number || 0).toFixed(2) }}</span>
              </a-list-item>
            </template>
          </a-list>
        </a-tab-pane>
        <a-tab-pane key="commission" tab="佣金记录">
          <a-list :data-source="commissions">
            <template #renderItem="{ item }">
              <a-list-item>
                <a-list-item-meta :title="item.title" :description="item.mark" />
                <span>{{ item.pm === 1 ? '+' : '-' }}¥{{ Number(item.number || 0).toFixed(2) }}</span>
              </a-list-item>
            </template>
          </a-list>
        </a-tab-pane>
        <a-tab-pane key="spreadRank" tab="推广人排行">
          <a-list :data-source="spreadRanks">
            <template #renderItem="{ item, index }">
              <a-list-item>
                <a-list-item-meta :title="`第 ${index + 1} 名 · ${item.nickname || '用户'}`" />
                <span class="price-text">{{ item.count || 0 }} 人</span>
              </a-list-item>
            </template>
          </a-list>
        </a-tab-pane>
        <a-tab-pane key="rank" tab="佣金排行">
          <a-list :data-source="ranks">
            <template #renderItem="{ item, index }">
              <a-list-item>
                <a-list-item-meta :title="`第 ${index + 1} 名 · ${item.nickname || '用户'}`" />
                <span class="price-text">¥{{ Number(item.brokeragePrice || 0).toFixed(2) }}</span>
              </a-list-item>
            </template>
          </a-list>
        </a-tab-pane>
      </a-tabs>
    </div>

    <!-- 申请提现 -->
    <a-modal v-model:open="cashOpen" title="申请提现" @ok="submitCash">
      <a-form :model="cashForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="提现方式">
          <a-select v-model:value="cashForm.extractType">
            <a-select-option value="bank">银行卡</a-select-option>
            <a-select-option value="alipay">支付宝</a-select-option>
            <a-select-option value="weixin">微信</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item label="姓名" required><a-input v-model:value="cashForm.realName" /></a-form-item>
        <a-form-item label="提现金额" required><a-input-number v-model:value="cashForm.money" :min="1" :precision="2" style="width: 100%" /></a-form-item>
        <template v-if="cashForm.extractType === 'bank'">
          <a-form-item label="开户行" v-if="bankList.length">
            <a-select v-model:value="cashForm.bankName" placeholder="请选择银行">
              <a-select-option v-for="b in bankList" :key="b" :value="b">{{ b }}</a-select-option>
            </a-select>
          </a-form-item>
          <a-form-item label="银行卡号"><a-input v-model:value="cashForm.cardum" /></a-form-item>
        </template>
        <a-form-item v-if="cashForm.extractType === 'alipay'" label="支付宝账号"><a-input v-model:value="cashForm.alipayCode" /></a-form-item>
        <a-form-item v-if="cashForm.extractType === 'weixin'" label="微信号"><a-input v-model:value="cashForm.wechat" /></a-form-item>
      </a-form>
    </a-modal>

    <!-- 转入余额 -->
    <a-modal v-model:open="transferOpen" title="佣金转入余额" @ok="submitTransfer">
      <a-input-number v-model:value="transferAmount" :min="1" :precision="2" style="width: 100%" placeholder="请输入转入金额" />
    </a-modal>

    <!-- 分销海报弹窗 -->
    <a-modal v-model:open="posterOpen" title="我的分销海报" :footer="null" width="380px">
      <div style="text-align: center;">
        <a-carousel v-if="posters.length" autoplay>
          <div v-for="(p, idx) in posters" :key="idx">
            <img :src="p.pic || p" style="width: 100%; max-height: 360px; object-fit: contain;" alt="" />
          </div>
        </a-carousel>
        <img v-if="qrSrc" :src="qrSrc" style="width: 150px; height: 150px; margin-top: 12px;" alt="" />
        <p style="color: #888; font-size: 12px; margin-top: 8px;">保存海报或二维码分享好友即可锁粉</p>
      </div>
    </a-modal>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import {
  getCommissionSummary, getSpreadPeople, getSpreadOrders,
  getSpreadCommission, getBrokerageRank, getBrokerageRankNumber, getSpreadRank,
  getExtractBank, applyExtractCash, transferBrokerage,
  getSpreadBanners, getQrCode
} from '@/api/front'

const tab = ref('people')
const summary = ref(null)
const myRankNumber = ref(0)
const grade = ref(0)
const peopleKeyword = ref('')
const totalCount = reactive({ first: 0 })
const people = ref([])
const orders = ref([])
const commissions = ref([])
const spreadRanks = ref([])
const ranks = ref([])

const cashOpen = ref(false)
const bankList = ref([])
const cashForm = reactive({ extractType: 'weixin', realName: '', money: 10, bankName: '', cardum: '', alipayCode: '', wechat: '' })
const transferOpen = ref(false)
const transferAmount = ref(10)

const posterOpen = ref(false)
const posters = ref([])
const qrSrc = ref('')

async function loadTab() {
  if (tab.value === 'people') {
    const res = await getSpreadPeople({ grade: grade.value, keyword: peopleKeyword.value || undefined, page: 1, size: 30 }).catch(() => ({ items: [] }))
    people.value = res?.items || res?.list || []
    if (grade.value === 0) totalCount.first = res?.total || people.value.length
  } else if (tab.value === 'orders') {
    const res = await getSpreadOrders({ page: 1, size: 30 }).catch(() => ({ items: [] }))
    orders.value = res?.items || res?.list || []
  } else if (tab.value === 'commission') {
    const res = await getSpreadCommission(0, { page: 1, size: 30 }).catch(() => ({ items: [] }))
    commissions.value = res?.items || res?.list || []
  } else if (tab.value === 'spreadRank') {
    const res = await getSpreadRank({ type: 'week', page: 1, size: 20 }).catch(() => ({ items: [] }))
    spreadRanks.value = res?.items || res?.list || []
  } else {
    const res = await getBrokerageRank({ type: 'week', page: 1, size: 20 }).catch(() => ({ items: [] }))
    ranks.value = res?.items || res?.list || []
  }
}

async function openCash() {
  if (!bankList.value.length) {
    const res = await getExtractBank().catch(() => ({ extractBank: [] }))
    bankList.value = Array.isArray(res) ? res : (res?.extractBank || [])
  }
  cashOpen.value = true
}

async function submitCash() {
  if (!cashForm.realName) return message.warning('请输入姓名')
  await applyExtractCash(cashForm)
  message.success('提现申请已提交')
  cashOpen.value = false
  summary.value = await getCommissionSummary().catch(() => null)
}

async function submitTransfer() {
  await transferBrokerage(transferAmount.value)
  message.success('已转入余额')
  transferOpen.value = false
  summary.value = await getCommissionSummary().catch(() => null)
}

async function openPoster() {
  posterOpen.value = true
  const [b, q] = await Promise.all([
    getSpreadBanners().catch(() => []),
    getQrCode({ path: '/', scene: 'spread' }).catch(() => null)
  ])
  posters.value = Array.isArray(b) ? b : (b?.items || [])
  qrSrc.value = q?.code || q?.url || q || ''
}

onMounted(async () => {
  const [s, rankNum] = await Promise.all([
    getCommissionSummary().catch(() => null),
    getBrokerageRankNumber('week').catch(() => 0)
  ])
  summary.value = s
  myRankNumber.value = typeof rankNum === 'number' ? rankNum : (rankNum?.position || rankNum?.rank || 0)
  await loadTab()
})
</script>
